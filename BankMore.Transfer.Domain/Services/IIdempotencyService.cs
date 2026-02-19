

using BankMore.Transfer.Domain.Common;

namespace BankMore.Transfer.Domain.Services;


public interface IIdempotencyService : ITransferService
{
    Task<(bool IsValid, ApiResult<object>? Result)> ChecIdempotenciakAsync(Guid chaveIdempotencia, string requisicao, CancellationToken ct);
}

