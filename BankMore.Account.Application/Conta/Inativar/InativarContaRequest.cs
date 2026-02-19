using BankMore.Account.Domain.Common;
using System;
using System.Collections.Generic;
using System.Text;
using System.Text.Json.Serialization;

namespace BankMore.Account.Application.Conta.Inativar;

public class InativarContaRequest : IRequestCommand
{
    public Guid IdIdempotencia { get; set; } = default!;
    public string Senha { get; set; } = default!;
    [JsonIgnore]
    public Guid IdConta { get; set; } = default!;
}

