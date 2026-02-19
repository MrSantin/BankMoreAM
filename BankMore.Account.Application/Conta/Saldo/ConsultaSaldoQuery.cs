using BankMore.Account.Domain.Common;
using System;
using System.Collections.Generic;
using System.Text;

namespace BankMore.Account.Application.Conta.Saldo;

public class ConsultaSaldoQuery : IRequestCommand
{
    public Guid IdIdempotencia { get; set; } = default!;
    public Guid IdConta { get; set; } = default!;
}

