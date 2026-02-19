using BankMore.Account.Api.Controllers.Shared;
using BankMore.Account.Application.MovimentoConta.Movimentacao;
using BankMore.JwtExtensions.Extensions;
using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace BankMore.Account.Api.Controllers;

[Route("api/v1/[controller]")]
public class MovimentosContaController : AccountControllerBase
{
    private readonly IMediator _mediator;
    public MovimentosContaController(IMediator mediator)
    {
        _mediator = mediator;
    }

    [Authorize]
    [HttpPost("movimentar")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    public async Task<IActionResult> Movimentar([FromBody] MovimentoContaRequest request, CancellationToken ct)
    {
        request.ContaOrigem = User.GetContaId();
        var result = await _mediator.Send(request, ct);
        return FromResult(result);
    }




}

