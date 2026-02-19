using FluentValidation;

namespace BankMore.Account.Application.Conta.Inativar;

public class InativarContaRequestValidator : AbstractValidator<InativarContaRequest>
{
    public InativarContaRequestValidator()
    {
        // Interrompe na primeira falha para evitar processamento desnecessário
        RuleLevelCascadeMode = CascadeMode.Stop;

        RuleFor(x => x.IdIdempotencia)
            .NotEmpty()
            .WithMessage("O ID de idempotência é obrigatório.");

        RuleFor(x => x.IdConta)
            .NotEmpty()
            .WithMessage("O identificador da conta é obrigatório e deve ser um GUID válido.");

        RuleFor(x => x.Senha)
            .NotEmpty()
            .WithMessage("A senha é obrigatória para realizar a inativação da conta.");
    }
}
