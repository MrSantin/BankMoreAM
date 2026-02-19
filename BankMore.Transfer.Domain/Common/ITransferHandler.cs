using MediatR;

namespace BankMore.Transfer.Domain.Common;

public interface ITransferHandler<in TCommand, TResponse> : IRequestHandler<TCommand, TResponse>
where TCommand : IRequest<TResponse>
{
}
