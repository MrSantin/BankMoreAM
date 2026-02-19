using BankMore.JwtExtensions.Extensions;
using BankMore.Transfer.Api.Controllers.Shared;
using BankMore.Transfer.Application.Transferencias.RealizarTransferencia;
using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace BankMore.Transfer.Api.Controllers;

[Route("api/v1/[controller]")]
public class TransferenciasController : TransferControllerBase
{
    private readonly IMediator _mediator;
    public TransferenciasController(IMediator mediator)
    {
        _mediator = mediator;
    }
    [Authorize]
    [HttpPost("transferir")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    public async Task<IActionResult> TransferirValor([FromBody] TransferirValorRequest request, CancellationToken ct)
    {
        request.ContaOrigem = User.GetContaId();

        var result = await _mediator.Send(request, ct);

        return FromResult(result);
    }
}
