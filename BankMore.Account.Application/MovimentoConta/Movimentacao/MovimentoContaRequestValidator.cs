using FluentValidation;

namespace BankMore.Account.Application.MovimentoConta.Movimentacao;

public class MovimentoContaRequestValidator : AbstractValidator<MovimentoContaRequest>
{
    public MovimentoContaRequestValidator()
    {
        RuleLevelCascadeMode = CascadeMode.Stop;

        RuleFor(x => x.Valor)
            .GreaterThan(0).WithMessage("O valor deve ser positivo");

        RuleFor(x => x.TipoMovimento)
            .NotEmpty()
            .Must(x => x == "C" || x == "D")
            .WithMessage("Tipo de movimento inválido (use 'C' ou 'D')");

        RuleFor(x => x.IdIdempotencia)
            .NotEmpty().WithMessage("ID de idempotência é obrigatório");

    }
}
