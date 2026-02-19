
using BankMore.Account.Domain.ValueObjects;
using FluentValidation;

namespace BankMore.Account.Application.Usuarios.CadastrarUsuario;

public class CadastrarUsuarioRequestValidator : AbstractValidator<CadastrarUsuarioRequest>
{
    public CadastrarUsuarioRequestValidator()
    {
        RuleLevelCascadeMode = CascadeMode.Stop;

        RuleFor(x => x.IdIdempotencia)
            .NotEmpty().WithMessage("O ID de idempotência é obrigatório.");

        RuleFor(x => x.Nome)
            .NotEmpty().WithMessage("O nome é obrigatório.")
            .MaximumLength(150).WithMessage("O nome é muito longo.");

        RuleFor(x => x.Cpf)
            .NotEmpty().WithMessage("O CPF é obrigatório.")
            .Must(Cpf.Validar).WithMessage("O CPF informado é inválido.");

        RuleFor(x => x.Senha)
            .NotEmpty().WithMessage("A senha é obrigatória.")
            .MinimumLength(8).WithMessage("A senha deve ter pelo menos 8 caracteres.");
    }
}
