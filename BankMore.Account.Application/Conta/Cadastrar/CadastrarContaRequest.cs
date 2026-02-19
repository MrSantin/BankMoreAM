using BankMore.Account.Domain.Common;
using BankMore.Account.Domain.Entities;

namespace BankMore.Account.Application.Conta.Cadastrar;

public class CadastrarContaRequest : IRequestCommand
{
    public Guid IdIdempotencia { get; set; } = default!;
    public string Cpf { get; set; } = default!;
    public string Senha { get; set; } = default!;

}
