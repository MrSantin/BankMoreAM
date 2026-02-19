namespace BankMore.Account.Domain.Common;

public interface IIdempotencyService : IApplicationService
{
    Task<(bool IsValid, ApiResult<object>? Result)> CheckIdempotenciaAsync(Guid chaveIdempotencia, string requisicao, CancellationToken ct);
}
