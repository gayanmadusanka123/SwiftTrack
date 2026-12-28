using PaymentService.Contracts;

namespace PaymentService.Services;

public interface IIdentityClient
{
    Task<(Guid UserId, IReadOnlyList<string> Roles)> GetUserAsync(
        string authorizationHeader,
        CancellationToken cancellationToken);
}
