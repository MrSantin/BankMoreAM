using BankMore.Account.Domain.ValueObjects;
using FluentValidation;
using System;
using System.Collections.Generic;
using System.Text;

namespace BankMore.Account.Application.Usuarios.Login;

public class LoginRequestValidator : AbstractValidator<LoginRequest>
{
    public LoginRequestValidator()
    {
        RuleLevelCascadeMode = CascadeMode.Stop;

        RuleFor(x => x.IdIdempotencia)
            .NotEmpty().WithMessage("O ID de idempotência é obrigatório.");

        RuleFor(x => x.Usuario)
            .NotEmpty().WithMessage("Informe o CPF ou o número da conta.")
            .Must(SerUmLoginValido)
            .WithMessage("O login informado deve ser um CPF válido ou um número de conta numérico.");

        RuleFor(x => x.Senha)
            .NotEmpty().WithMessage("A senha é obrigatória.");
    }

    private bool SerUmLoginValido(string login)
    {
        if (string.IsNullOrWhiteSpace(login)) return false;

        var apenasDigitos = new string(login.Where(char.IsDigit).ToArray());

        if (apenasDigitos.Length == 11)
        {
            return Cpf.Validar(login);
        }

        return apenasDigitos.Length > 0 && apenasDigitos.Length <= 10;
    }
}