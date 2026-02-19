using BankMore.Account.Application.Conta.Cadastrar;
using BankMore.Account.Domain.Common;
using BankMore.Account.Domain.Entities;
using BankMore.Account.Domain.Repositories;
using BankMore.Account.Domain.ValueObjects;
using FluentAssertions;
using Moq;
using System.Net;

namespace BankMore.Account.Tests.Conta.CadastrarConta;

public class CadastrarContaHandlerTests
{
    private readonly Mock<IIdempotencyService> _idempotencyServiceMock;
    private readonly Mock<IUsuarioRepository> _usuarioRepositoryMock;
    private readonly Mock<IContaCorrenteRepository> _repositoryMock;
    private readonly Mock<IIdempotenciaRepository> _idempotencyRepositoryMock;
    private readonly Mock<IPasswordHasher> _passwordHasherMock;
    private readonly CadastrarContaHandler _handler;

    public CadastrarContaHandlerTests()
    {
        _idempotencyServiceMock = new Mock<IIdempotencyService>();
        _usuarioRepositoryMock = new Mock<IUsuarioRepository>();
        _repositoryMock = new Mock<IContaCorrenteRepository>();
        _idempotencyRepositoryMock = new Mock<IIdempotenciaRepository>();
        _passwordHasherMock = new Mock<IPasswordHasher>();

        _handler = new CadastrarContaHandler(
            _repositoryMock.Object,
            _usuarioRepositoryMock.Object,
            _passwordHasherMock.Object,
            _idempotencyRepositoryMock.Object,
            _idempotencyServiceMock.Object);
    }

    [Fact]
    public async Task Handle_DeveRetornarFalha_QuandoIdempotenciaInvalida()
    {
        // Arrange
        var request = CreateRequest();
        var resultadoFalha = ApiResult<object>.Fail(HttpStatusCode.Conflict, "Já processado");

        _idempotencyServiceMock.Setup(s => s.CheckIdempotenciaAsync(request.IdIdempotencia, It.IsAny<string>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync((false, resultadoFalha));

        // Act
        var result = await _handler.Handle(request, CancellationToken.None);

        // Assert
        result.Should().BeEquivalentTo(resultadoFalha);
    }

    [Fact]
    public async Task Handle_DeveRetornarBadRequest_QuandoCpfInvalido()
    {
        // Arrange
        var request = new CadastrarContaRequest { Cpf = "123", IdIdempotencia = Guid.NewGuid() };
        _idempotencyServiceMock.Setup(s => s.CheckIdempotenciaAsync(It.IsAny<Guid>(), It.IsAny<string>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync((true, null));

        // Act
        var result = await _handler.Handle(request, CancellationToken.None);

        // Assert
        result.Status.Should().Be(HttpStatusCode.BadRequest);
    }

    [Fact]
    public async Task Handle_DeveAtivarContaESalvar_QuandoDadosForemValidos()
    {
        // Arrange
        var request = CreateRequest();
        var cpfVo = Cpf.Criar(request.Cpf);
        var contaMock = new ContaCorrente { IdContaCorrente = Guid.NewGuid() };
        var usuarioMock = new Usuario { ContaCorrente = contaMock };

        _idempotencyServiceMock.Setup(s => s.CheckIdempotenciaAsync(It.IsAny<Guid>(), It.IsAny<string>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync((true, null));

        _usuarioRepositoryMock.Setup(r => r.GetByCpfAsync(It.IsAny<string>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(usuarioMock);

        _repositoryMock.Setup(r => r.GetAsync(contaMock.IdContaCorrente, It.IsAny<CancellationToken>()))
            .ReturnsAsync(contaMock);

        _passwordHasherMock.Setup(p => p.HashPassword(request.Senha))
            .Returns(("hash123", "salt123"));

        // Act
        var result = await _handler.Handle(request, CancellationToken.None);

        // Assert
        result.Success.Should().BeTrue();
        contaMock.Ativo.Should().BeTrue();
        contaMock.Salt.Should().Be("salt123");

        _repositoryMock.Verify(r => r.UpdateAsync(contaMock, It.IsAny<CancellationToken>()), Times.Once);
        _repositoryMock.Verify(r => r.SaveChangesAsync(It.IsAny<CancellationToken>()), Times.Once);
        _idempotencyRepositoryMock.Verify(r => r.CreateAsync(It.IsAny<Idempotencia>(), It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    public async Task Handle_DeveRetornarInternalServerError_QuandoOcorrerExcecaoNoSalvamento()
    {
        var request = CreateRequest();

        _idempotencyServiceMock.Setup(s => s.CheckIdempotenciaAsync(It.IsAny<Guid>(), It.IsAny<string>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync((true, null));

        _usuarioRepositoryMock.Setup(r => r.GetByCpfAsync(It.IsAny<string>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(new Usuario { ContaCorrente = new ContaCorrente() });

        _repositoryMock.Setup(r => r.GetAsync(It.IsAny<Guid>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(new ContaCorrente());

        _passwordHasherMock.Setup(p => p.HashPassword(It.IsAny<string>()))
            .Returns(("hash", "salt"));

        _idempotencyRepositoryMock.Setup(r => r.CreateAsync(It.IsAny<Idempotencia>(), It.IsAny<CancellationToken>()))
            .ThrowsAsync(new Exception("Database crash"));

        // Act
        var result = await _handler.Handle(request, CancellationToken.None);

        // Assert
        result.Should().NotBeNull();
        result.Status.Should().Be(HttpStatusCode.InternalServerError);
        result.Message.Should().Contain("Não foi possível cadastrar a conta");
    }

    private CadastrarContaRequest CreateRequest() => new()
    {
        Cpf = "02922435024", //CPF válido
        Senha = "Password123!",
        IdIdempotencia = Guid.NewGuid()
    };
}