using BankMore.Account.Application.Shared;
using BankMore.Account.Domain.Common;
using BankMore.Account.Domain.Repositories;

namespace BankMore.Account.Application.Conta.Saldo;

public class ConsultaSaldoHandler : IAccountHandler<ConsultaSaldoQuery, ApiResult<object>>
{
    private readonly IContaCorrenteRepository _contaRepository;
    private readonly IMovimentoRepository _repository;
    public ConsultaSaldoHandler(IContaCorrenteRepository contaRepository, IMovimentoRepository repository)
    {
        _contaRepository = contaRepository;
        _repository = repository;
    }
    public async Task<ApiResult<object>> Handle(ConsultaSaldoQuery request, CancellationToken ct)
    {
        var conta = await _contaRepository.GetAsync(request.IdConta, ct);
        if (conta is null)
            return ApiResult<object>.Fail(System.Net.HttpStatusCode.NotFound, AccountErrors.InvalidAccount, "A conta informada não foi encontrada");
        
        if(!conta.Ativo)
            return ApiResult<object>.Fail(System.Net.HttpStatusCode.NotFound, AccountErrors.InvalidAccount, "A conta informada está desativada");

        var saldo = await _repository.GetSaldoAsync(conta.IdContaCorrente, ct);

        var result = new ConsultaSaldoResponse
        {
            NumeroConta = conta.Numero,
            NomeTitular = conta.Nome,
            Saldo = saldo
        };

        return ApiResult<object>.Ok(result);
    }
}

