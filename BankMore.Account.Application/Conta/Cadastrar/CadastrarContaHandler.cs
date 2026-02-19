using BankMore.Account.Application.Shared;
using BankMore.Account.Domain.Common;
using BankMore.Account.Domain.Entities;
using BankMore.Account.Domain.Repositories;
using BankMore.Account.Domain.ValueObjects;
using MediatR;
using System.Net;
using System.Text.Json;

namespace BankMore.Account.Application.Conta.Cadastrar;

public class CadastrarContaHandler : IRequestHandler<CadastrarContaRequest, ApiResult<object>>
{
    private readonly IContaCorrenteRepository _repository;
    private readonly IUsuarioRepository _usuarioRepository;
    private readonly IPasswordHasher _passwordHasher;
    private readonly IIdempotenciaRepository _idempotenciaRepository;
    private readonly IIdempotencyService _idempotencyService;

    public CadastrarContaHandler(
        IContaCorrenteRepository repository,
        IUsuarioRepository usuarioRepository,
        IPasswordHasher passwordHasher,
        IIdempotenciaRepository idempotenciaRepository,
        IIdempotencyService idempotencyService)
    {
        _repository = repository;
        _usuarioRepository = usuarioRepository;
        _passwordHasher = passwordHasher;
        _idempotenciaRepository = idempotenciaRepository;
        _idempotencyService = idempotencyService;
    }

    public async Task<ApiResult<object>> Handle(CadastrarContaRequest request, CancellationToken ct)
    {
        //Como a conta é incluída no registro do usuário como inativa, aqui apenas o status para ativo, o salt e a senha da conta
        //Assumi que essa seria a melhor forma, uma vez que é necessário retornar as informações da conta no momento do login
        var requisicao = $"CadastroConta|{request.Cpf}";

        (bool idempotenciaValida, ApiResult<object>? resultadoIdempotencia) =
            await _idempotencyService.CheckIdempotenciaAsync(request.IdIdempotencia, requisicao, ct);

        if (!idempotenciaValida) return resultadoIdempotencia!;

        var cpfVo = Cpf.Criar(request.Cpf);
        if (cpfVo is null)
            return ApiResult<object>.Fail(HttpStatusCode.BadRequest, AccountErrors.InvalidDocument);

        var usuario = await _usuarioRepository.GetByCpfAsync(cpfVo, ct);

        if (usuario is null)
            return ApiResult<object>.Fail(HttpStatusCode.BadRequest, AccountErrors.InvalidValue);

        var conta = await _repository.GetAsync(usuario.ContaCorrente.IdContaCorrente, ct);
        if (conta is null)
            return ApiResult<object>.Fail(HttpStatusCode.NotFound, AccountErrors.InvalidAccount, "Conta não encontrada");

        var hashResult = _passwordHasher.HashPassword(request.Senha);
        conta.Salt = hashResult.Salt;
        conta.Senha = hashResult.Hash;
        conta.Ativo = true;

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
            await _repository.UpdateAsync(conta, ct);

            await _repository.SaveChangesAsync(ct);

            return result;
        }
        catch (Exception ex)
        {
            return ApiResult<object>.Fail(
                HttpStatusCode.InternalServerError,
                AccountErrors.InternalServerError,
                "Não foi possível cadastrar a conta.");
        }
    }
}