using FluentValidation;

namespace BankMore.Transfer.Application.Transferencias.RealizarTransferencia;

public class TransferirValorRequestValidator : AbstractValidator<TransferirValorRequest>
{
    public TransferirValorRequestValidator()
    {
        RuleLevelCascadeMode = CascadeMode.Stop;

        RuleFor(x => x.Valor)
            .GreaterThan(0).WithMessage("O valor deve ser positivo.");

        RuleFor(x => x.ContaDestino)
            .GreaterThan(0).WithMessage("Conta de destino inválida.");

        RuleFor(x => x.IdIdempotencia)
            .NotEmpty().WithMessage("Chave de idempotência obrigatória.");
    }
}