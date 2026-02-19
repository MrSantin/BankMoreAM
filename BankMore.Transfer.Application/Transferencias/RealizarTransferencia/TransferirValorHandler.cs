using BankMore.Transfer.Application.Clients.Accounts.Api;
using BankMore.Transfer.Application.Shared;
using BankMore.Transfer.Domain.Common;
using BankMore.Transfer.Domain.Entities;
using BankMore.Transfer.Domain.Repositories;
using BankMore.Transfer.Domain.Services;
using System.Net;
using System.Text.Json;

namespace BankMore.Transfer.Application.Transferencias.RealizarTransferencia;

public class TransferirValorHandler : ITransferHandler<TransferirValorRequest, ApiResult<object>>
{
    private readonly ITransferenciaRepository _repository;
    private readonly IIdempotenciaRepository _idempotenciaRepository;
    private readonly IIdempotencyService _idempotenciaService;
    private readonly IAccountApiClient _accountApi;

    public TransferirValorHandler(
        ITransferenciaRepository repository,
        IIdempotenciaRepository idempotenciaRepository,
        IIdempotencyService idempotenciaService,
        IAccountApiClient accountApi)
    {
        _repository = repository;
        _idempotenciaRepository = idempotenciaRepository;
        _idempotenciaService = idempotenciaService;
        _accountApi = accountApi;
    }

    public async Task<ApiResult<object>> Handle(TransferirValorRequest request, CancellationToken ct)
    {
        var requisicaoStr = $"Transferencia|{request.ContaOrigem}|{request.ContaDestino}|{request.Valor}";

        var (valida, resultado) = await _idempotenciaService.ChecIdempotenciakAsync(request.IdIdempotencia, requisicaoStr, ct);
        if (!valida) return resultado!;

        var externalRequest = new MovimentaContaExternaRequest
        {
            Valor = request.Valor,
            ContaDestino = request.ContaDestino,
            IdIdempotencia = request.IdIdempotencia
        };
        var accountResp = await _accountApi.MovimentarContaAsync(externalRequest, ct);

        if (!accountResp.Success)
            return ApiResult<object>.Fail(accountResp.Status, accountResp.Type);

        var dadosTransferencia = JsonSerializer.Deserialize<TransferirValorResponse>(
            accountResp.Data.ToString()!,
            new JsonSerializerOptions(JsonSerializerDefaults.Web));

        var transferencia = new Transferencia
        {
            IdContaOrigem = request.ContaOrigem,
            IdContaDestino = dadosTransferencia!.IdContaDestino,
            DataMovimento = dadosTransferencia.DataMovimento,
            Valor = request.Valor
        };

        var finalResult = ApiResult<object>.NoContent();

        var idempotencia = new Idempotencia
        {
            ChaveIdempotencia = request.IdIdempotencia,
            Requisicao = requisicaoStr,
            Resultado = JsonSerializer.Serialize(finalResult)
        };

        try
        {
            await _idempotenciaRepository.CreateAsync(idempotencia, ct);
            await _repository.CreateAsync(transferencia, ct);

            await _repository.SaveChangesAsync(ct);
            return finalResult;
        }
        catch (Exception)
        {
            return ApiResult<object>.Fail(HttpStatusCode.InternalServerError, TransferErrors.InternalServerError);
        }
    }
}