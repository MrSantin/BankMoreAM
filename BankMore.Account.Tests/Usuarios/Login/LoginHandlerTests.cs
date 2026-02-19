using BankMore.Account.Application.Usuarios.Login;
using BankMore.Account.Domain.Entities;
using BankMore.Account.Domain.Repositories;
using BankMore.JwtExtensions.Security;
using BankMore.JwtExtensions.Security.Models;
using Microsoft.Extensions.Options;
using FluentAssertions;
using Moq;
using System.Net;
using BankMore.Account.Domain.Common;

namespace BankMore.Account.Tests.Usuarios.Login;

public class LoginHandlerTests
{
    private readonly Mock<ITokenService> _tokenServiceMock;
    private readonly Mock<IRefreshTokenStore> _refreshTokenStoreMock;
    private readonly Mock<IPasswordHasher> _passwordHasherMock;
    private readonly Mock<IUsuarioRepository> _userRepositoryMock;
    private readonly Mock<IContaCorrenteRepository> _contaRepositoryMock;
    private readonly Mock<IIdempotenciaRepository> _idempotenciaRepositoryMock;
    private readonly Mock<IIdempotencyService> _idempotencyServiceMock;
    private readonly Mock<IOptions<JwtSettings>> _jwtOptionsMock;
    private readonly LoginHandler _handler;

    public LoginHandlerTests()
    {
        _tokenServiceMock = new Mock<ITokenService>();
        _refreshTokenStoreMock = new Mock<IRefreshTokenStore>();
        _passwordHasherMock = new Mock<IPasswordHasher>();
        _userRepositoryMock = new Mock<IUsuarioRepository>();
        _contaRepositoryMock = new Mock<IContaCorrenteRepository>();
        _idempotenciaRepositoryMock = new Mock<IIdempotenciaRepository>();
        _idempotencyServiceMock = new Mock<IIdempotencyService>();
        _jwtOptionsMock = new Mock<IOptions<JwtSettings>>();

        _jwtOptionsMock.Setup(x => x.Value).Returns(new JwtSettings { RefreshTokenDays = 7 });

        _handler = new LoginHandler(
            _tokenServiceMock.Object,
            _refreshTokenStoreMock.Object,
            _passwordHasherMock.Object,
            _userRepositoryMock.Object,
            _contaRepositoryMock.Object,
            _jwtOptionsMock.Object,
            _idempotenciaRepositoryMock.Object,
            _idempotencyServiceMock.Object);
    }

    [Fact]
    public async Task Handle_DeveRetornarUnauthorized_QuandoUsuarioNaoEncontradoPorCpf()
    {
        // Arrange
        var request = new LoginRequest { Usuario = "02922435024", Senha = "123", IdIdempotencia = Guid.NewGuid() };
        SetupIdempotenciaValida();

        _userRepositoryMock.Setup(r => r.GetByCpfAsync(It.IsAny<string>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync((Usuario?)null);

        // Act
        var result = await _handler.Handle(request, CancellationToken.None);

        // Assert
        result.Status.Should().Be(HttpStatusCode.Unauthorized);
    }

    [Fact]
    public async Task Handle_DeveRetornarUnauthorized_QuandoSenhaIncorreta()
    {
        // Arrange
        var request = new LoginRequest { Usuario = "02922435024", Senha = "wrong_password", IdIdempotencia = Guid.NewGuid() };
        var usuarioMock = new Usuario { Salt = "s", Senha = "h" };

        SetupIdempotenciaValida();
        _userRepositoryMock.Setup(r => r.GetByCpfAsync(It.IsAny<string>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(usuarioMock);

        _passwordHasherMock.Setup(p => p.VerificarSenha(request.Senha, usuarioMock.Salt, usuarioMock.Senha))
            .Returns(false);

        // Act
        var result = await _handler.Handle(request, CancellationToken.None);

        // Assert
        result.Status.Should().Be(HttpStatusCode.Unauthorized);
    }

    [Fact]
    public async Task Handle_DeveRealizarLoginComSucesso_QuandoDadosValidos()
    {
        // Arrange
        var request = new LoginRequest { Usuario = "02922435024", Senha = "123", IdIdempotencia = Guid.NewGuid() };

        var contaMock = new ContaCorrente { IdContaCorrente = Guid.NewGuid() };
        var usuarioMock = new Usuario
        {
            IdUsuario = Guid.NewGuid(),
            ContaCorrente = contaMock,
            Salt = "s",
            Senha = "h"
        };

        var tokenFake = new TokenResult
        {
            AccessToken = "token-abc",
            RefreshToken = "refresh-123",
            AccessTokenExpiresAt = DateTime.Now.AddMinutes(15)
        };

        _idempotencyServiceMock.Setup(s => s.CheckIdempotenciaAsync(It.IsAny<Guid>(), It.IsAny<string>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync((true, null));

        _userRepositoryMock.Setup(r => r.GetByCpfAsync(It.IsAny<string>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(usuarioMock);

        _passwordHasherMock.Setup(p => p.VerificarSenha(It.IsAny<string>(), It.IsAny<string>(), It.IsAny<string>()))
            .Returns(true);

        _tokenServiceMock.Setup(t => t.GenerateToken(It.IsAny<Guid>()))
            .Returns(tokenFake);

        // Act
        var result = await _handler.Handle(request, CancellationToken.None);

        // Assert
        result.Status.Should().Be(HttpStatusCode.OK);
        _refreshTokenStoreMock.Verify(s => s.SaveAsync(It.IsAny<RefreshToken>(), It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    public async Task Handle_DeveRetornarInternalServerError_QuandoOcorrerExcecaoNoSalvamento()
    {
        // Arrange
        var request = new LoginRequest { Usuario = "02922435024", Senha = "123", IdIdempotencia = Guid.NewGuid() };
        var usuarioMock = new Usuario
        {
            Salt = "salt",
            Senha = "password",
            ContaCorrente = new ContaCorrente { IdContaCorrente = Guid.NewGuid() }
        };

        SetupIdempotenciaValida();

        _userRepositoryMock.Setup(r => r.GetByCpfAsync(It.IsAny<string>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(usuarioMock);

        _passwordHasherMock.Setup(p => p.VerificarSenha(It.IsAny<string>(), It.IsAny<string>(), It.IsAny<string>()))
            .Returns(true);

        _tokenServiceMock.Setup(t => t.GenerateToken(It.IsAny<Guid>()))
            .Returns(new TokenResult { RefreshToken = "ref-123" });

        _refreshTokenStoreMock.Setup(s => s.SaveAsync(It.IsAny<RefreshToken>(), It.IsAny<CancellationToken>()))
            .ThrowsAsync(new Exception("Erro de banco de dados"));

        // Act
        var result = await _handler.Handle(request, CancellationToken.None);

        // Assert
        result.Status.Should().Be(HttpStatusCode.InternalServerError);
        result.Message.Should().Contain("Falha ao processar login");
    }

    private void SetupIdempotenciaValida()
    {
        _idempotencyServiceMock.Setup(s => s.CheckIdempotenciaAsync(It.IsAny<Guid>(), It.IsAny<string>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync((true, null));
    }
}