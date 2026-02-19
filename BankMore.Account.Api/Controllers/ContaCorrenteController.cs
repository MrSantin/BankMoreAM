using BankMore.Account.Api.Controllers.Shared;
using BankMore.Account.Application.Conta.Cadastrar;
using BankMore.Account.Application.Conta.Inativar;
using BankMore.Account.Application.Conta.Saldo;
using BankMore.JwtExtensions.Extensions;
using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace BankMore.Account.Api.Controllers;

[Route("api/v1/[controller]")]
public class ContaCorrenteController : AccountControllerBase
{
    private readonly IMediator _mediator;
    public ContaCorrenteController(IMediator mediator)
    {
        _mediator = mediator;
    }

    [Authorize]
    [HttpPost("cadastrar")]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    public async Task<IActionResult> Cadastrar([FromBody] CadastrarContaRequest request, CancellationToken ct)
    {
        var result = await _mediator.Send(request, ct);
        return FromResult(result);
    }

    [Authorize]
    [HttpPost("inativar")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    public async Task<IActionResult> Inativar([FromBody] InativarContaRequest request, CancellationToken ct)
    {
        request.IdConta = User.GetContaId();

        var result = await _mediator.Send(request, ct);
        return FromResult(result);
    }

    [Authorize]
    [HttpGet("saldo")]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    public async Task<IActionResult> Saldo(CancellationToken ct)
    {
        var request = new ConsultaSaldoQuery
        {
            IdConta = User.GetContaId()
        };
        var result = await _mediator.Send(request, ct);
        return FromResult(result);
    }
}

