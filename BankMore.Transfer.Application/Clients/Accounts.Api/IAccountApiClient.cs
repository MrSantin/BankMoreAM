using BankMore.Transfer.Application.Transferencias.RealizarTransferencia;
using BankMore.Transfer.Domain.Common;
using Refit;

namespace BankMore.Transfer.Application.Clients.Accounts.Api;

public interface IAccountApiClient
{
    [Post("/api/v1/MovimentoConta/movimentar")]
    Task<ApiResult<object>> MovimentarContaAsync([Body] MovimentaContaExternaRequest command, CancellationToken ct);
}