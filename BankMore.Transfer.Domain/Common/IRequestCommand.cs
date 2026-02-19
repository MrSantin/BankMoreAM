using MediatR;

namespace BankMore.Transfer.Domain.Common;

public interface IRequestCommand : IRequest<ApiResult<object>>
{
}
