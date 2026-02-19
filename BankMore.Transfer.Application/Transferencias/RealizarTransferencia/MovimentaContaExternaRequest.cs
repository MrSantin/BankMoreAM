using Refit;
using System;
using System.Collections.Generic;
using System.Text;

namespace BankMore.Transfer.Application.Transferencias.RealizarTransferencia;

public class MovimentaContaExternaRequest
{
    public decimal Valor { get; set; } = default!;
    public string TipoMovimento { get; private set; } = "C";
    public int? ContaDestino { get; set; } = default!;
    public Guid IdIdempotencia { get; set; } = default!;
}