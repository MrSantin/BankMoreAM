using BankMore.Account.Application.Shared;
using BankMore.Account.Domain.Common;
using BankMore.Account.Domain.Entities;
using BankMore.Account.Domain.Repositories;
using BankMore.Account.Domain.ValueObjects;
using MediatR;
using System.Net;
using System.Text.Json;

namespace BankMore.Account.Application.Usuarios.CadastrarUsuario;

public class CadastrarUsuarioHandler : IRequestHandler<CadastrarUsuarioRequest, ApiResult<object>>
{
    private readonly IUsuarioRepository _repository;
    private readonly IPasswordHasher _passwordHasher;
    private readonly IContaCorrenteRepository _contaRepository;
    private readonly IIdempotenciaRepository _idempotenciaRepository;
    private readonly IIdempotencyService _idempotencyService;

    public CadastrarUsuarioHandler(
        IUsuarioRepository repository,
        IContaCorrenteRepository contaRepository,
        IPasswordHasher passwordHasher,
        IIdempotenciaRepository idempotenciaRepository,
        IIdempotencyService idempotencyService)
    {
        _repository = repository;
        _contaRepository = contaRepository;
        _passwordHasher = passwordHasher;
        _idempotenciaRepository = idempotenciaRepository;
        _idempotencyService = idempotencyService;
    }

    public async Task<ApiResult<object>> Handle(CadastrarUsuarioRequest request, CancellationToken ct)
    {
        var requisicao = $"CadastroUsuario|{request.Nome}|{request.Cpf}";

        (bool idempotenciaValida, ApiResult<object>? resultadoIdempotencia) =
            await _idempotencyService.CheckIdempotenciaAsync(request.IdIdempotencia, requisicao, ct);

        if (!idempotenciaValida) return resultadoIdempotencia!;

        var cpfVo = Cpf.Criar(request.Cpf);

        var userExists = await _repository.GetByCpfAsync(cpfVo!, ct);
        if (userExists != null)
            return ApiResult<object>.Fail(HttpStatusCode.Forbidden, AccountErrors.Forbidden, "Usuário já existe");

        var password = _passwordHasher.HashPassword(request.Senha);

        var usuario = new Usuario
        {
            IdUsuario = Guid.NewGuid(),
            Nome = request.Nome,
            Cpf = cpfVo!,
            Senha = password.Hash,
            Salt = password.Salt,
            UltimoLogin = DateTime.MinValue
        };

        var passConta = _passwordHasher.HashPassword(request.Senha);
        var conta = new ContaCorrente
        {
            IdUsuario = usuario.IdUsuario,
            Nome = usuario.Nome,
            Senha = passConta.Hash,
            Salt = passConta.Salt,
            Ativo = false
        };

        var result = ApiResult<object>.Ok();

        var idempotencia = new Idempotencia
        {
            ChaveIdempotencia = request.IdIdempotencia,
            Requisicao = requisicao,
            Resultado = JsonSerializer.Serialize(result)
        };

        try
        {
            await _idempotenciaRepository.CreateAsync(idempotencia, ct);
            await _repository.CreateAsync(usuario, ct);
            await _contaRepository.CreateAsync(conta, ct);

            await _repository.SaveChangesAsync(ct);

            return result;
        }
        catch (Exception ex)
        {
            return ApiResult<object>.Fail(
                HttpStatusCode.InternalServerError,
                AccountErrors.InternalServerError,
                "Falha ao persistir os dados do usuário e conta.");
        }
    }
}