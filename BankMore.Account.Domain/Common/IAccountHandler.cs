using MediatR;

namespace BankMore.Account.Domain.Common;

public interface IAccountHandler<in TCommand, TResponse> : IRequestHandler<TCommand, TResponse>
where TCommand : IRequest<TResponse>
{
}
