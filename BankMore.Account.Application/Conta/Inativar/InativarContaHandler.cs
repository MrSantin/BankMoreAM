using BankMore.Account.Application.Shared;
using BankMore.Account.Domain.Entities;
using BankMore.Account.Domain.Repositories;
using System.Net;
using System.Text.Json;
using MediatR;
using BankMore.Account.Domain.Common;

namespace BankMore.Account.Application.Conta.Inativar;

public class InativarContaHandler : IRequestHandler<InativarContaRequest, ApiResult<object>>
{
    private readonly IContaCorrenteRepository _repository;
    private readonly IPasswordHasher _passwordHasher;
    private readonly IIdempotenciaRepository _idempotenciaRepository;
    private readonly IIdempotencyService _idempotencyService;

    public InativarContaHandler(
        IContaCorrenteRepository repository,
        IPasswordHasher passwordHasher,
        IIdempotenciaRepository idempotenciaRepository,
        IIdempotencyService idempotencyService)
    {
        _repository = repository;
        _passwordHasher = passwordHasher;
        _idempotenciaRepository = idempotenciaRepository;
        _idempotencyService = idempotencyService;
    }

    public async Task<ApiResult<object>> Handle(InativarContaRequest request, CancellationToken ct)
    {
        var conta = await _repository.GetAsync(request.IdConta, ct);

        if (conta is null)
            return ApiResult<object>.Fail(HttpStatusCode.NotFound, AccountErrors.InvalidAccount, "Conta não encontrada");

        var senhaCorreta = _passwordHasher.VerificarSenha(request.Senha, conta.Salt, conta.Senha);
        if (!senhaCorreta)
            return ApiResult<object>.Fail(HttpStatusCode.Unauthorized, AccountErrors.UserUnauthorized);

        if (!conta.Ativo)
            return ApiResult<object>.Fail(HttpStatusCode.BadRequest, AccountErrors.InvalidAccount, "A conta já está inativada");

        var requisicao = $"{request.IdConta}|InativarConta";
        (bool idempotenciaValida, ApiResult<object>? resultadoIdempotencia) =
            await _idempotencyService.CheckIdempotenciaAsync(request.IdIdempotencia, requisicao, ct);

        if (!idempotenciaValida)
            return resultadoIdempotencia!;

        var result = ApiResult<object>.NoContent();

        var idempotencia = new Idempotencia
        {
            ChaveIdempotencia = request.IdIdempotencia,
            Requisicao = requisicao,
            Resultado = JsonSerializer.Serialize(result)
        };

        conta.Ativo = false;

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
                "Falha ao processar a inativação da conta.");
        }
    }
}