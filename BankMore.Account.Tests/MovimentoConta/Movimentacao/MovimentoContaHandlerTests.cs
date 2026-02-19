using BankMore.Account.Application.MovimentoConta.Movimentacao;
using BankMore.Account.Domain.Common;
using BankMore.Account.Domain.Entities;
using BankMore.Account.Domain.Repositories;
using BankMore.Account.Domain.Repositories.Shared;
using FluentAssertions;
using Moq;
using System.Net;

namespace BankMore.Account.Tests.MovimentoConta.Movimentacao;

public class MovimentoContaHandlerTests
{
    private readonly Mock<IContaCorrenteRepository> _contaCorrenteRepositoryMock;
    private readonly Mock<IBankMoreAccountRepository<Movimento>> _repositoryMock;
    private readonly Mock<IIdempotenciaRepository> _idempotenciaRepositoryMock;
    private readonly Mock<IIdempotencyService> _idempotencyServiceMock;
    private readonly MovimentoContaHandler _handler;

    public MovimentoContaHandlerTests()
    {
        _contaCorrenteRepositoryMock = new Mock<IContaCorrenteRepository>();
        _repositoryMock = new Mock<IBankMoreAccountRepository<Movimento>>();
        _idempotenciaRepositoryMock = new Mock<IIdempotenciaRepository>();
        _idempotencyServiceMock = new Mock<IIdempotencyService>();

        _handler = new MovimentoContaHandler(
            _contaCorrenteRepositoryMock.Object,
            _repositoryMock.Object,
            _idempotenciaRepositoryMock.Object,
            _idempotencyServiceMock.Object);
    }

    [Fact]
    public async Task Handle_DeveRetornarFalha_QuandoIdempotenciaInvalida()
    {
        // Arrange
        var request = CreateRequest();
        var resultadoIdempotencia = ApiResult<object>.Fail(HttpStatusCode.Conflict, "Operação já realizada");

        _idempotencyServiceMock.Setup(s => s.CheckIdempotenciaAsync(request.IdIdempotencia, It.IsAny<string>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync((false, resultadoIdempotencia));

        // Act
        var result = await _handler.Handle(request, CancellationToken.None);

        // Assert
        result.Should().BeEquivalentTo(resultadoIdempotencia);
    }

    [Fact]
    public async Task Handle_DeveRetornarBadRequest_QuandoContaDestinoNaoEncontrada()
    {
        // Arrange
        var request = CreateRequest(contaDestinoNumero: 99999);
        _idempotencyServiceMock.Setup(s => s.CheckIdempotenciaAsync(It.IsAny<Guid>(), It.IsAny<string>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync((true, null));

        _contaCorrenteRepositoryMock.Setup(r => r.GetByNumeroContaAsync(It.IsAny<int>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync((ContaCorrente?)null);

        // Act
        var result = await _handler.Handle(request, CancellationToken.None);

        // Assert
        result.Status.Should().Be(HttpStatusCode.BadRequest);
        result.Message.Should().Contain("Conta não encontrada");
    }

    [Fact]
    public async Task Handle_DeveRetornarBadRequest_QuandoDebitoComTitularidadeDivergente()
    {
        // Arrange
        var request = CreateRequest(tipo: "D");
        var idDiferente = Guid.NewGuid(); // Força a transferência (Origem != Destino)
        request.ContaOrigem = Guid.NewGuid();

        var contaDestinoMock = new ContaCorrente { IdContaCorrente = idDiferente, Ativo = true };

        _idempotencyServiceMock.Setup(s => s.CheckIdempotenciaAsync(It.IsAny<Guid>(), It.IsAny<string>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync((true, null));

        _contaCorrenteRepositoryMock.Setup(r => r.GetAsync(It.IsAny<Guid>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(contaDestinoMock);

        // Act
        var result = await _handler.Handle(request, CancellationToken.None);

        // Assert
        result.Status.Should().Be(HttpStatusCode.BadRequest);
        result.Message.Should().Contain("Titularidade divergente");
    }

    [Fact]
    public async Task Handle_DeveProcessarTransferenciaComSucesso_CriandoDoisMovimentos()
    {
        // Arrange
        var idOrigem = Guid.NewGuid();
        var idDestino = Guid.NewGuid();
        var request = CreateRequest(contaOrigem: idOrigem, contaDestinoNumero: 12345);

        var contaDestinoMock = new ContaCorrente { IdContaCorrente = idDestino, Ativo = true };

        _idempotencyServiceMock.Setup(s => s.CheckIdempotenciaAsync(It.IsAny<Guid>(), It.IsAny<string>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync((true, null));

        _contaCorrenteRepositoryMock.Setup(r => r.GetByNumeroContaAsync(12345, It.IsAny<CancellationToken>()))
            .ReturnsAsync(contaDestinoMock);

        // Act
        var result = await _handler.Handle(request, CancellationToken.None);

        // Assert
        result.Status.Should().Be(HttpStatusCode.OK);
        result.Data.Should().BeOfType<MovimentoContaResponse>();

        // Verifica se CreateAsync foi chamado duas vezes (um débito na origem, um crédito no destino)
        _repositoryMock.Verify(r => r.CreateAsync(It.IsAny<Movimento>(), It.IsAny<CancellationToken>()), Times.Exactly(2));
        _repositoryMock.Verify(r => r.SaveChangesAsync(It.IsAny<CancellationToken>()), Times.Once);
        _idempotenciaRepositoryMock.Verify(r => r.CreateAsync(It.IsAny<Idempotencia>(), It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    public async Task Handle_DeveRetornarInternalServerError_QuandoFalharNoSalvamento()
    {
        // Arrange
        var request = CreateRequest();
        var contaMock = new ContaCorrente { IdContaCorrente = request.ContaOrigem, Ativo = true };

        _idempotencyServiceMock.Setup(s => s.CheckIdempotenciaAsync(It.IsAny<Guid>(), It.IsAny<string>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync((true, null));
        _contaCorrenteRepositoryMock.Setup(r => r.GetAsync(request.ContaOrigem, It.IsAny<CancellationToken>()))
            .ReturnsAsync(contaMock);

        // Força erro dentro do try
        _repositoryMock.Setup(r => r.CreateAsync(It.IsAny<Movimento>(), It.IsAny<CancellationToken>()))
            .ThrowsAsync(new Exception("Database connection failed"));

        // Act
        var result = await _handler.Handle(request, CancellationToken.None);

        // Assert
        result.Status.Should().Be(HttpStatusCode.InternalServerError);
        result.Message.Should().Contain("Falha ao processar a movimentação");
    }

    private MovimentoContaRequest CreateRequest(
        Guid? contaOrigem = null,
        int? contaDestinoNumero = null,
        string tipo = "C") => new()
        {
            IdIdempotencia = Guid.NewGuid(),
            ContaOrigem = contaOrigem ?? Guid.NewGuid(),
            ContaDestino = contaDestinoNumero,
            TipoMovimento = tipo,
            Valor = 100.00m
        };
}