using BankMore.Transfer.Application.Transferencias.RealizarTransferencia;
using BankMore.Transfer.Application.Clients.Accounts.Api;
using BankMore.Transfer.Domain.Entities;
using BankMore.Transfer.Domain.Repositories;
using BankMore.Transfer.Domain.Services;
using BankMore.Transfer.Domain.Common;
using FluentAssertions;
using Moq;
using System.Net;
using System.Text.Json;

namespace BankMore.Transfer.Tests.Transferencias.RealizarTransferencia;

public class TransferirValorHandlerTests
{
    private readonly Mock<ITransferenciaRepository> _repositoryMock;
    private readonly Mock<IIdempotenciaRepository> _idempotenciaRepositoryMock;
    private readonly Mock<IIdempotencyService> _idempotenciaServiceMock;
    private readonly Mock<IAccountApiClient> _accountApiMock;
    private readonly TransferirValorHandler _handler;

    public TransferirValorHandlerTests()
    {
        _repositoryMock = new Mock<ITransferenciaRepository>();
        _idempotenciaRepositoryMock = new Mock<IIdempotenciaRepository>();
        _idempotenciaServiceMock = new Mock<IIdempotencyService>();
        _accountApiMock = new Mock<IAccountApiClient>();

        _handler = new TransferirValorHandler(
            _repositoryMock.Object,
            _idempotenciaRepositoryMock.Object,
            _idempotenciaServiceMock.Object,
            _accountApiMock.Object);
    }

    [Fact]
    public async Task Handle_DeveRetornarFalha_QuandoIdempotenciaInvalida()
    {
        // Arrange
        var request = CreateRequest();
        var resultadoIdempotencia = ApiResult<object>.Fail(HttpStatusCode.Conflict, "Operação duplicada");

        _idempotenciaServiceMock.Setup(s => s.ChecIdempotenciakAsync(request.IdIdempotencia, It.IsAny<string>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync((false, resultadoIdempotencia));

        // Act
        var result = await _handler.Handle(request, CancellationToken.None);

        // Assert
        result.Should().BeEquivalentTo(resultadoIdempotencia);
    }

    [Fact]
    public async Task Handle_DeveRetornarErro_QuandoApiExternaFalhar()
    {
        // Arrange
        var request = CreateRequest();
        var apiFalha = ApiResult<object>.Fail(HttpStatusCode.BadRequest, "Saldo insuficiente");

        SetupIdempotenciaValida();
        _accountApiMock.Setup(a => a.MovimentarContaAsync(It.IsAny<MovimentaContaExternaRequest>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(apiFalha);

        // Act
        var result = await _handler.Handle(request, CancellationToken.None);

        // Assert
        result.Success.Should().BeFalse();
        result.Status.Should().Be(HttpStatusCode.BadRequest);
    }
    [Fact]
    public async Task Handle_DeveRealizarTransferenciaComSucesso_QuandoDadosForemValidos()
    {
        // Arrange
        var request = CreateRequest();
        var idDestino = Guid.NewGuid();
        var dataMov = DateTime.Now;

        var responseData = new { IdContaDestino = idDestino, DataMovimento = dataMov };

        var jsonResponse = JsonSerializer.Serialize(responseData);
        var apiSucesso = ApiResult<object>.Ok(jsonResponse);

        SetupIdempotenciaValida();
        _accountApiMock.Setup(a => a.MovimentarContaAsync(It.IsAny<MovimentaContaExternaRequest>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(apiSucesso);

        // Act
        var result = await _handler.Handle(request, CancellationToken.None);

        // Assert
        result.Status.Should().Be(HttpStatusCode.NoContent);

        _repositoryMock.Verify(r => r.CreateAsync(It.Is<Transferencia>(t =>
            t.IdContaDestino == idDestino &&
            t.Valor == request.Valor), It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    public async Task Handle_DeveRetornarInternalServerError_QuandoExcecaoNoSalvamento()
    {
        // Arrange
        var request = CreateRequest();

        var responseData = new { IdContaDestino = Guid.NewGuid(), DataMovimento = DateTime.Now };
        var jsonResponse = JsonSerializer.Serialize(responseData);

        SetupIdempotenciaValida();
        _accountApiMock.Setup(a => a.MovimentarContaAsync(It.IsAny<MovimentaContaExternaRequest>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(ApiResult<object>.Ok(jsonResponse));

        // Força erro dentro do try/catch (depois da desserialização)
        _repositoryMock.Setup(r => r.CreateAsync(It.IsAny<Transferencia>(), It.IsAny<CancellationToken>()))
            .ThrowsAsync(new Exception("Erro de conexão"));

        // Act
        var result = await _handler.Handle(request, CancellationToken.None);

        // Assert
        result.Status.Should().Be(HttpStatusCode.InternalServerError);
    }

    private TransferirValorRequest CreateRequest() => new()
    {
        IdIdempotencia = Guid.NewGuid(),
        ContaOrigem = Guid.NewGuid(),
        ContaDestino = 123456,
        Valor = 250.00m
    };

    private void SetupIdempotenciaValida()
    {
        _idempotenciaServiceMock.Setup(s => s.ChecIdempotenciakAsync(It.IsAny<Guid>(), It.IsAny<string>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync((true, null));
    }
}