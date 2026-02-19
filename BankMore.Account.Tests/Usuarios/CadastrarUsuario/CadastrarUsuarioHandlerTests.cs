using BankMore.Account.Application.Usuarios.CadastrarUsuario;
using BankMore.Account.Domain.Entities;
using BankMore.Account.Domain.Repositories;
using BankMore.Account.Domain.ValueObjects;
using FluentAssertions;
using Moq;
using System.Net;
using BankMore.Account.Domain.Common;


namespace BankMore.Account.Tests.Usuarios.CadastrarUsuario;

public class CadastrarUsuarioHandlerTests
{
    private readonly Mock<IUsuarioRepository> _repositoryMock;
    private readonly Mock<IContaCorrenteRepository> _contaRepositoryMock;
    private readonly Mock<IPasswordHasher> _passwordHasherMock;
    private readonly Mock<IIdempotenciaRepository> _idempotenciaRepositoryMock;
    private readonly Mock<IIdempotencyService> _idempotencyServiceMock;
    private readonly CadastrarUsuarioHandler _handler;

    public CadastrarUsuarioHandlerTests()
    {
        _repositoryMock = new Mock<IUsuarioRepository>();
        _contaRepositoryMock = new Mock<IContaCorrenteRepository>();
        _passwordHasherMock = new Mock<IPasswordHasher>();
        _idempotenciaRepositoryMock = new Mock<IIdempotenciaRepository>();
        _idempotencyServiceMock = new Mock<IIdempotencyService>();

        _handler = new CadastrarUsuarioHandler(
            _repositoryMock.Object,
            _contaRepositoryMock.Object,
            _passwordHasherMock.Object,
            _idempotenciaRepositoryMock.Object,
            _idempotencyServiceMock.Object);
    }

    [Fact]
    public async Task Handle_DeveRetornarFalha_QuandoIdempotenciaInvalida()
    {
        // Arrange
        var request = CreateRequest();
        var resultadoIdempotencia = ApiResult<object>.Fail(HttpStatusCode.Conflict, "Já processado");

        _idempotencyServiceMock.Setup(s => s.CheckIdempotenciaAsync(request.IdIdempotencia, It.IsAny<string>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync((false, resultadoIdempotencia));

        // Act
        var result = await _handler.Handle(request, CancellationToken.None);

        // Assert
        result.Should().BeEquivalentTo(resultadoIdempotencia);
    }

    [Fact]
    public async Task Handle_DeveRetornarForbidden_QuandoUsuarioJaExistir()
    {
        // Arrange
        var request = CreateRequest();
        var cpfVo = Cpf.Criar(request.Cpf);
        var usuarioExistente = new Usuario { Nome = "Ja Existe" };

        _idempotencyServiceMock.Setup(s => s.CheckIdempotenciaAsync(It.IsAny<Guid>(), It.IsAny<string>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync((true, null));

        _repositoryMock.Setup(r => r.GetByCpfAsync(It.IsAny<string>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(usuarioExistente);

        // Act
        var result = await _handler.Handle(request, CancellationToken.None);

        // Assert
        result.Status.Should().Be(HttpStatusCode.Forbidden);
        result.Message.Should().Be("Usuário já existe");
    }

    [Fact]
    public async Task Handle_DeveCadastrarUsuarioEContaComSucesso()
    {
        // Arrange
        var request = CreateRequest();

        _idempotencyServiceMock.Setup(s => s.CheckIdempotenciaAsync(It.IsAny<Guid>(), It.IsAny<string>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync((true, null));

        _repositoryMock.Setup(r => r.GetByCpfAsync(It.IsAny<string>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync((Usuario?)null);

        _passwordHasherMock.Setup(p => p.HashPassword(request.Senha))
            .Returns(("hash123", "salt123"));

        // Act
        var result = await _handler.Handle(request, CancellationToken.None);

        // Assert
        result.Status.Should().Be(HttpStatusCode.OK);

        // Verifica se persistiu tanto o usuário quanto a conta
        _repositoryMock.Verify(r => r.CreateAsync(It.IsAny<Usuario>(), It.IsAny<CancellationToken>()), Times.Once);
        _contaRepositoryMock.Verify(r => r.CreateAsync(It.IsAny<ContaCorrente>(), It.IsAny<CancellationToken>()), Times.Once);
        _repositoryMock.Verify(r => r.SaveChangesAsync(It.IsAny<CancellationToken>()), Times.Once);
        _idempotenciaRepositoryMock.Verify(r => r.CreateAsync(It.IsAny<Idempotencia>(), It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    public async Task Handle_DeveRetornarInternalServerError_QuandoFalharAoPersistir()
    {
        // Arrange
        var request = CreateRequest();

        _idempotencyServiceMock.Setup(s => s.CheckIdempotenciaAsync(It.IsAny<Guid>(), It.IsAny<string>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync((true, null));

        _repositoryMock.Setup(r => r.GetByCpfAsync(It.IsAny<string>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync((Usuario?)null);

        _passwordHasherMock.Setup(p => p.HashPassword(It.IsAny<string>()))
            .Returns(("hash", "salt"));

        // Força a exceção no salvamento dentro do try
        _repositoryMock.Setup(r => r.SaveChangesAsync(It.IsAny<CancellationToken>()))
            .ThrowsAsync(new System.Exception("Erro de persistência"));

        // Act
        var result = await _handler.Handle(request, CancellationToken.None);

        // Assert
        result.Status.Should().Be(HttpStatusCode.InternalServerError);
        result.Message.Should().Contain("Falha ao persistir os dados");
    }

    private CadastrarUsuarioRequest CreateRequest() => new()
    {
        IdIdempotencia = Guid.NewGuid(),
        Nome = "Fulano de Tal",
        Cpf = "02922435024", // CPF Válido
        Senha = "SenhaForte123!"
    };
}