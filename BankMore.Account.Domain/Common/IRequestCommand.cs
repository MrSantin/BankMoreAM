using MediatR;

namespace BankMore.Account.Domain.Common;

public interface IRequestCommand : IRequest<ApiResult<object>>
{
}
