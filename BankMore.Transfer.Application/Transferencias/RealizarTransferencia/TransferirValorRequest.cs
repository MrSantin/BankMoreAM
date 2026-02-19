using BankMore.Transfer.Domain.Common;
using MediatR;
using System.Text.Json.Serialization;

namespace BankMore.Transfer.Application.Transferencias.RealizarTransferencia;

public class TransferirValorRequest : IRequest<ApiResult<object>>
{
    public decimal Valor { get; set; }
    public int ContaDestino { get; set; }
    public Guid IdIdempotencia { get; set; }
    [JsonIgnore]
    public Guid ContaOrigem { get; set; }
}