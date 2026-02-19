using BankMore.Account.Domain.ValueObjects;
using FluentValidation;

namespace BankMore.Account.Application.Conta.Cadastrar;
public class CadastrarContaRequestValidator : AbstractValidator<CadastrarContaRequest>
{
    public CadastrarContaRequestValidator()
    {
        RuleLevelCascadeMode = CascadeMode.Stop;
        RuleFor(x => x.IdIdempotencia)
            .NotEmpty().WithMessage("O ID de idempotência é obrigatório.");

        RuleFor(x => x.Cpf)
            .NotEmpty().WithMessage("O CPF é obrigatório.")
            .Must(Cpf.Validar).WithMessage("O CPF fornecido é inválido.");

        RuleFor(x => x.Senha)
            .NotEmpty().WithMessage("A senha é obrigatória.")
            .MinimumLength(8).WithMessage("A senha deve ter no mínimo 8 caracteres.");
    }
}