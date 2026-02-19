using System.Text.RegularExpressions;

namespace BankMore.Account.Domain.ValueObjects;

public record Cpf
{
    public string Valor { get; init; }
    private Cpf(string valor)
    {
        Valor = valor;
    }

    public static Cpf? Criar(string? valor)
    {
        if (string.IsNullOrWhiteSpace(valor)) return null;

        var cpfLimpo = new string(valor.Where(char.IsDigit).ToArray());

        if (!Validar(cpfLimpo)) return null;

        return new Cpf(cpfLimpo);
    }
    public static bool Validar(string cpf)
    {
        if (string.IsNullOrWhiteSpace(cpf)) return false;

        var cpfLimpo = new string(cpf.Where(char.IsDigit).ToArray());
        if (cpfLimpo.Length != 11) return false;
        if (cpfLimpo.All(c => c == cpfLimpo[0])) return false;

        return HasValidDigits(cpfLimpo);
    }

    private static bool HasValidDigits(string cpf)
    {
        ReadOnlySpan<char> span = cpf.AsSpan();
        int sum1 = 0;
        for (int i = 0; i < 9; i++) sum1 += (span[i] - '0') * (10 - i);
        int remainder1 = sum1 % 11;
        int digit1 = remainder1 < 2 ? 0 : 11 - remainder1;
        if (span[9] - '0' != digit1) return false;

        int sum2 = 0;
        for (int i = 0; i < 10; i++) sum2 += (span[i] - '0') * (11 - i);
        int remainder2 = sum2 % 11;
        int digit2 = remainder2 < 2 ? 0 : 11 - remainder2;
        return (span[10] - '0') == digit2;
    }

    public override string ToString() => Valor;

    public static implicit operator string(Cpf cpf) => cpf.Valor;
}