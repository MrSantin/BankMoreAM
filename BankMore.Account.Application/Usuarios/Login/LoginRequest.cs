using BankMore.Account.Domain.Common;
using BankMore.Account.Domain.Entities;
using System;
using System.Collections.Generic;
using System.Text;

namespace BankMore.Account.Application.Usuarios.Login;

public class LoginRequest : IRequestCommand
{
    public Guid IdIdempotencia { get; set; } = default!;
    public string Usuario { get; set; } = default!;
    public string Senha { get; set; } = default!;
}

