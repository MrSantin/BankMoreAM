using BankMore.Account.Application.Conta.Inativar;
using BankMore.Account.Domain.Common;
using BankMore.Account.Domain.Entities;
using BankMore.Account.Domain.Repositories;
using FluentAssertions;
using Moq;
using System.Net;

namespace BankMore.Account.Tests.Conta.InativarConta;

public class InativarContaHandlerTests
{
    private readonly Mock<IContaCorrenteRepository> _repositoryMock;
    private readonly Mock<IPasswordHasher> _passwordHasherMock;
    private readonly Mock<IIdempotenciaRepository> _idempotencyRepositoryMock;
    private readonly Mock<IIdempotencyService> _idempotencyServiceMock;
    private readonly InativarContaHandler _handler;

    public InativarContaHandlerTests()
    {
        _repositoryMock = new Mock<IContaCorrenteRepository>();
        _passwordHasherMock = new Mock<IPasswordHasher>();
        _idempotencyRepositoryMock = new Mock<IIdempotenciaRepository>();
        _idempotencyServiceMock = new Mock<IIdempotencyService>();

        _handler = new InativarContaHandler(
            _repositoryMock.Object,
            _passwordHasherMock.Object,
            _idempotencyRepositoryMock.Object,
            _idempotencyServiceMock.Object);
    }

    [Fact]
    public async Task Handle_DeveRetornarNotFound_QuandoContaNaoExistir()
    {
        // Arrange
        var request = CreateRequest();
        _repositoryMock.Setup(r => r.GetAsync(request.IdConta, It.IsAny<CancellationToken>()))
            .ReturnsAsync((ContaCorrente?)null);

        // Act
        var result = await _handler.Handle(request, CancellationToken.None);

        // Assert
        result.Status.Should().Be(HttpStatusCode.NotFound);
        result.Message.Should().Contain("Conta não encontrada");
    }

    [Fact]
    public async Task Handle_DeveRetornarUnauthorized_QuandoSenhaIncorreta()
    {
        // Arrange
        var request = CreateRequest();
        var conta = new ContaCorrente { Ativo = true, Senha = "hash", Salt = "salt" };

        _repositoryMock.Setup(r => r.GetAsync(request.IdConta, It.IsAny<CancellationToken>()))
            .ReturnsAsync(conta);

        _passwordHasherMock.Setup(p => p.VerificarSenha(request.Senha, conta.Salt, conta.Senha))
            .Returns(false);

        // Act
        var result = await _handler.Handle(request, CancellationToken.None);

        // Assert
        result.Status.Should().Be(HttpStatusCode.Unauthorized);
    }

    [Fact]
    public async Task Handle_DeveRetornarBadRequest_QuandoContaJaEstiverInativa()
    {
        // Arrange
        var request = CreateRequest();
        var conta = new ContaCorrente { Ativo = false };

        _repositoryMock.Setup(r => r.GetAsync(request.IdConta, It.IsAny<CancellationToken>()))
            .ReturnsAsync(conta);

        _passwordHasherMock.Setup(p => p.VerificarSenha(It.IsAny<string>(), It.IsAny<string>(), It.IsAny<string>()))
            .Returns(true);

        // Act
        var result = await _handler.Handle(request, CancellationToken.None);

        // Assert
        result.Status.Should().Be(HttpStatusCode.BadRequest);
        result.Message.Should().Be("A conta já está inativada");
    }

    [Fact]
    public async Task Handle_DeveRetornarFalha_QuandoIdempotenciaInvalida()
    {
        // Arrange
        var request = CreateRequest();
        var conta = new ContaCorrente { Ativo = true };
        var resultadoIdempotencia = ApiResult<object>.Fail(HttpStatusCode.Conflict, "Operação já processada");

        _repositoryMock.Setup(r => r.GetAsync(request.IdConta, It.IsAny<CancellationToken>()))
            .ReturnsAsync(conta);

        _passwordHasherMock.Setup(p => p.VerificarSenha(It.IsAny<string>(), It.IsAny<string>(), It.IsAny<string>()))
            .Returns(true);

        _idempotencyServiceMock.Setup(s => s.CheckIdempotenciaAsync(request.IdIdempotencia, It.IsAny<string>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync((false, resultadoIdempotencia));

        // Act
        var result = await _handler.Handle(request, CancellationToken.None);

        // Assert
        result.Should().BeEquivalentTo(resultadoIdempotencia);
    }

    [Fact]
    public async Task Handle_DeveInativarContaComSucesso_QuandoDadosValidos()
    {
        // Arrange
        var request = CreateRequest();
        var conta = new ContaCorrente { IdContaCorrente = request.IdConta, Ativo = true };

        _repositoryMock.Setup(r => r.GetAsync(request.IdConta, It.IsAny<CancellationToken>()))
            .ReturnsAsync(conta);

        _passwordHasherMock.Setup(p => p.VerificarSenha(It.IsAny<string>(), It.IsAny<string>(), It.IsAny<string>()))
            .Returns(true);

        _idempotencyServiceMock.Setup(s => s.CheckIdempotenciaAsync(request.IdIdempotencia, It.IsAny<string>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync((true, null));

        // Act
        var result = await _handler.Handle(request, CancellationToken.None);

        // Assert
        result.Status.Should().Be(HttpStatusCode.NoContent);
        conta.Ativo.Should().BeFalse();

        _repositoryMock.Verify(r => r.UpdateAsync(conta, It.IsAny<CancellationToken>()), Times.Once);
        _repositoryMock.Verify(r => r.SaveChangesAsync(It.IsAny<CancellationToken>()), Times.Once);
        _idempotencyRepositoryMock.Verify(r => r.CreateAsync(It.IsAny<Idempotencia>(), It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    public async Task Handle_DeveRetornarInternalServerError_QuandoOcorrerExcecaoNoSalvamento()
    {
        // Arrange
        var request = CreateRequest();
        var conta = new ContaCorrente { Ativo = true };

        _repositoryMock.Setup(r => r.GetAsync(request.IdConta, It.IsAny<CancellationToken>()))
            .ReturnsAsync(conta);

        _passwordHasherMock.Setup(p => p.VerificarSenha(It.IsAny<string>(), It.IsAny<string>(), It.IsAny<string>()))
            .Returns(true);

        _idempotencyServiceMock.Setup(s => s.CheckIdempotenciaAsync(It.IsAny<Guid>(), It.IsAny<string>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync((true, null));

        // Força a exceção dentro do bloco try
        _repositoryMock.Setup(r => r.UpdateAsync(It.IsAny<ContaCorrente>(), It.IsAny<CancellationToken>()))
            .ThrowsAsync(new Exception("Erro de banco"));

        // Act
        var result = await _handler.Handle(request, CancellationToken.None);

        // Assert
        result.Status.Should().Be(HttpStatusCode.InternalServerError);
        result.Message.Should().Contain("Falha ao processar a inativação");
    }

    private InativarContaRequest CreateRequest() => new()
    {
        IdConta = Guid.CreateVersion7(),
        Senha = "StrongPassword123!",
        IdIdempotencia = Guid.CreateVersion7()
    };
}