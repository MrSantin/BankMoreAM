using BankMore.Account.Domain.Common;
using BankMore.Account.Domain.Entities;

namespace BankMore.Account.Application.Usuarios.CadastrarUsuario;

public class CadastrarUsuarioRequest : IRequestCommand
{
    public Guid IdIdempotencia { get; set; } = default!;
    public string Nome { get; set; } = default!;
    public string Cpf { get; set; } = default!;
    public string Senha { get; set; } = default!;

}

