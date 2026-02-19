using BankMore.Account.Application.Shared;
using BankMore.Account.Domain.Entities;
using BankMore.Account.Domain.Repositories;
using BankMore.Account.Domain.ValueObjects;
using BankMore.JwtExtensions.Security;
using BankMore.JwtExtensions.Security.Models;
using Microsoft.Extensions.Options;
using System.Net;
using System.Text.Json;
using MediatR;
using BankMore.Account.Domain.Common;

namespace BankMore.Account.Application.Usuarios.Login;

public class LoginHandler : IRequestHandler<LoginRequest, ApiResult<object>>
{
    private readonly ITokenService _tokenService;
    private readonly IRefreshTokenStore _refreshTokenStore;
    private readonly IPasswordHasher _passwordHasher;
    private readonly IUsuarioRepository _userRepository;
    private readonly IContaCorrenteRepository _contaRepository;
    private readonly JwtSettings _jwtSettings;
    private readonly IIdempotenciaRepository _idempotenciaRepository;
    private readonly IIdempotencyService _idempotencyService;

    public LoginHandler(
        ITokenService tokenService,
        IRefreshTokenStore refreshTokenStore,
        IPasswordHasher passwordHasher,
        IUsuarioRepository userRepository,
        IContaCorrenteRepository contaRepository,
        IOptions<JwtSettings> jwtOptions,
        IIdempotenciaRepository idempotenciaRepository,
        IIdempotencyService idempotencyService)
    {
        _tokenService = tokenService;
        _refreshTokenStore = refreshTokenStore;
        _passwordHasher = passwordHasher;
        _userRepository = userRepository;
        _contaRepository = contaRepository;
        _jwtSettings = jwtOptions.Value;
        _idempotenciaRepository = idempotenciaRepository;
        _idempotencyService = idempotencyService;
    }

    public async Task<ApiResult<object>> Handle(LoginRequest request, CancellationToken ct)
    {
        var requisicao = $"Login|{request.Usuario}";

        (bool idempotenciaValida, ApiResult<object>? resultadoIdempotencia) =
            await _idempotencyService.CheckIdempotenciaAsync(request.IdIdempotencia, requisicao, ct);

        if (!idempotenciaValida)
            return resultadoIdempotencia!;

        var usuario = await ResolveUsuarioAsync(request.Usuario, ct);

        if (usuario is null)
            return ApiResult<object>.Fail(HttpStatusCode.Unauthorized, AccountErrors.UserUnauthorized);

        var senhaCorreta = _passwordHasher.VerificarSenha(request.Senha, usuario.Salt, usuario.Senha);

        if (!senhaCorreta)
            return ApiResult<object>.Fail(HttpStatusCode.Unauthorized, AccountErrors.UserUnauthorized);

        usuario.UltimoLogin = DateTime.Now;

        var tokenResult = _tokenService.GenerateToken(usuario.ContaCorrente.IdContaCorrente);
        var result = ApiResult<object>.Ok(tokenResult);

        var idempotencia = new Idempotencia
        {
            ChaveIdempotencia = request.IdIdempotencia,
            Requisicao = requisicao,
            Resultado = JsonSerializer.Serialize(result)
        };

        var refreshToken = new RefreshToken
        {
            Token = tokenResult.RefreshToken,
            UserId = usuario.IdUsuario,
            ExpiresAt = DateTime.Now.AddDays(_jwtSettings.RefreshTokenDays),
            Revoked = false
        };

        try
        {
            await _idempotenciaRepository.CreateAsync(idempotencia, ct);
            await _userRepository.UpdateAsync(usuario, ct);

            await _refreshTokenStore.SaveAsync(refreshToken, ct);

            await _userRepository.SaveChangesAsync(ct);

            return result;
        }
        catch (Exception ex)
        {
            return ApiResult<object>.Fail(
                HttpStatusCode.InternalServerError,
                AccountErrors.InternalServerError,
                "Falha ao processar login.");
        }
    }

    private async Task<Usuario?> ResolveUsuarioAsync(string login, CancellationToken ct)
    {
        login = (login ?? string.Empty).Trim();

        if (string.IsNullOrWhiteSpace(login))
            return null;

        if (Cpf.Validar(login))
        {
            var cpfVo = Cpf.Criar(login);
            return await _userRepository.GetByCpfAsync(cpfVo!, ct);
        }

        if (!int.TryParse(new string(login.Where(char.IsDigit).ToArray()), out var numeroConta))
            return null;

        var conta = await _contaRepository.GetByNumeroContaAsync(numeroConta, ct);
        if (conta is null)
            return null;

        return await _userRepository.GetByCpfAsync(conta.Usuario.Cpf, ct);
    }
}