using BankMore.Account.Application.Shared;
using BankMore.Account.Domain.Common;
using BankMore.Account.Domain.Entities;
using BankMore.Account.Domain.Repositories;
using BankMore.Account.Domain.Repositories.Shared;
using MediatR;
using System.Net;
using System.Text.Json;

namespace BankMore.Account.Application.MovimentoConta.Movimentacao;

public class MovimentoContaHandler : IRequestHandler<MovimentoContaRequest, ApiResult<object>>
{
    private readonly IContaCorrenteRepository _contaCorrenteRepository;
    private readonly IBankMoreAccountRepository<Movimento> _repository;
    private readonly IIdempotenciaRepository _idempotenciaRepository;
    private readonly IIdempotencyService _idempotencyService;

    public MovimentoContaHandler(
        IContaCorrenteRepository contaCorrenteRepository,
        IBankMoreAccountRepository<Movimento> repository,
        IIdempotenciaRepository idempotenciaRepository,
        IIdempotencyService idempotencyService)
    {
        _contaCorrenteRepository = contaCorrenteRepository;
        _repository = repository;
        _idempotenciaRepository = idempotenciaRepository;
        _idempotencyService = idempotencyService;
    }

    public async Task<ApiResult<object>> Handle(MovimentoContaRequest request, CancellationToken ct)
    {
        var dataMovimento = DateTime.Now;
        var requisicaoStr = $"Movimento|{request.ContaOrigem}|{request.ContaDestino}|{request.TipoMovimento}|{request.Valor}";

        var (idempotenciaValida, resultadoIdempotencia) =
            await _idempotencyService.CheckIdempotenciaAsync(request.IdIdempotencia, requisicaoStr, ct);

        if (!idempotenciaValida) return resultadoIdempotencia!;

        var contaDestino = request.ContaDestino.HasValue
            ? await _contaCorrenteRepository.GetByNumeroContaAsync(request.ContaDestino.Value, ct)
            : await _contaCorrenteRepository.GetAsync(request.ContaOrigem, ct);

        if (contaDestino is null)
            return ApiResult<object>.Fail(HttpStatusCode.BadRequest, AccountErrors.InvalidAccount, "Conta não encontrada");

        if (!contaDestino.Ativo)
            return ApiResult<object>.Fail(HttpStatusCode.BadRequest, AccountErrors.InvalidAccount, "Conta inativa");

        var tipoMovimento = MapTipoMovimento(request.TipoMovimento);
        var ehTransferencia = request.ContaOrigem != contaDestino.IdContaCorrente;

        if (ehTransferencia && tipoMovimento == TipoMovimento.Debito)
            return ApiResult<object>.Fail(HttpStatusCode.BadRequest, AccountErrors.InvalidType, "Titularidade divergente para débito");

        var movimentos = PrepararMovimentos(request, contaDestino.IdContaCorrente, tipoMovimento!.Value, dataMovimento);

        var apiResult = ehTransferencia
            ? ApiResult<object>.Ok(new MovimentoContaResponse { IdContaDestino = contaDestino.IdContaCorrente, DataMovimento = dataMovimento })
            : ApiResult<object>.NoContent();

        try
        {
            foreach (var mov in movimentos)
                await _repository.CreateAsync(mov, ct);

            await _idempotenciaRepository.CreateAsync(new Idempotencia
            {
                ChaveIdempotencia = request.IdIdempotencia,
                Requisicao = requisicaoStr,
                Resultado = JsonSerializer.Serialize(apiResult)
            }, ct);

            await _repository.SaveChangesAsync(ct);

            return apiResult;
        }
        catch (Exception ex)
        {
            return ApiResult<object>.Fail(
                HttpStatusCode.InternalServerError,
                AccountErrors.InternalServerError,
                "Falha ao processar a movimentação.");
        }
    }

    private TipoMovimento? MapTipoMovimento(string? tipo) =>
        tipo?.Trim().ToUpperInvariant() switch
        {
            "C" => TipoMovimento.Credito,
            "D" => TipoMovimento.Debito,
            _ => null
        };

    private List<Movimento> PrepararMovimentos(MovimentoContaRequest req, Guid idDestino, TipoMovimento tipo, DateTime data)
    {
        var lista = new List<Movimento>();
        var ehTransferencia = req.ContaOrigem != idDestino;

        if (ehTransferencia)
        {
            lista.Add(new Movimento
            {
                IdContaCorrente = req.ContaOrigem,
                TipoMovimento = TipoMovimento.Debito,
                Valor = req.Valor,
                DataMovimento = data
            });

            lista.Add(new Movimento
            {
                IdContaCorrente = idDestino,
                TipoMovimento = TipoMovimento.Credito,
                Valor = req.Valor,
                DataMovimento = data
            });

            return lista;
        }

        lista.Add(new Movimento
        {
            IdContaCorrente = idDestino,
            TipoMovimento = tipo,
            Valor = req.Valor,
            DataMovimento = data
        });

        return lista;
    }
}