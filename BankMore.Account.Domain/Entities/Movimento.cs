using BankMore.Account.Domain.Entities.Shared;

namespace BankMore.Account.Domain.Entities;

public class Movimento : IEntity
{
    //Optei por utilizar Guid, pois possui menos de 37 caracteres e é melhor e mais performático de utilizar que string
    //GUID v7 é mais performático por ser sortable pois utiliza timestamp
    public Guid IdMovimento { get; set; } = Guid.CreateVersion7(); 
    public Guid IdContaCorrente { get; set; } = default!;
    public DateTime DataMovimento { get; set; }
    public TipoMovimento TipoMovimento { get; set; }
    public decimal Valor { get; set; }
    public ContaCorrente ContaCorrente { get; set; } = default!;
}
public enum TipoMovimento
{
    Credito = 'C',
    Debito = 'D'
}

