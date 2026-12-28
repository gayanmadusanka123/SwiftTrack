using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using PaymentService.Contracts;

namespace PaymentService.Services;

public sealed class IdentityClient(
    IHttpClientFactory httpClientFactory,
    ILogger<IdentityClient> logger) : IIdentityClient
{
    public async Task<(Guid UserId, IReadOnlyList<string> Roles)> GetUserAsync(
        string authorizationHeader,
        CancellationToken cancellationToken)
    {
        if (!AuthenticationHeaderValue.TryParse(authorizationHeader, out var authorization) ||
            !string.Equals(authorization.Scheme, "Bearer", StringComparison.OrdinalIgnoreCase) ||
            string.IsNullOrWhiteSpace(authorization.Parameter))
        {
            throw new PaymentServiceException(
                StatusCodes.Status401Unauthorized,
                "Please sign in to continue.");
        }

        using var request = new HttpRequestMessage(HttpMethod.Get, "api/auth/me");
        request.Headers.Authorization = authorization;
        HttpResponseMessage response;
        try
        {
            response = await httpClientFactory.CreateClient("AuthService")
                .SendAsync(request, cancellationToken);
        }
        catch (HttpRequestException exception)
        {
            logger.LogError(exception, "Could not reach AuthService to validate a payment request.");
            throw new PaymentServiceException(
                StatusCodes.Status503ServiceUnavailable,
                "Authentication is temporarily unavailable. Please try again.");
        }

        using (response)
        {
            if (response.StatusCode is HttpStatusCode.Unauthorized or HttpStatusCode.Forbidden)
            {
                throw new PaymentServiceException(
                    StatusCodes.Status401Unauthorized,
                    "Your session has expired. Please sign in again.");
            }

            if (!response.IsSuccessStatusCode)
            {
                logger.LogError(
                    "AuthService returned HTTP {StatusCode} while validating a payment request.",
                    (int)response.StatusCode);
                throw new PaymentServiceException(
                    StatusCodes.Status503ServiceUnavailable,
                    "Authentication is temporarily unavailable. Please try again.");
            }

            var identity = await response.Content.ReadFromJsonAsync<AuthUserSnapshot>(
                cancellationToken: cancellationToken);
            if (identity == null || !Guid.TryParse(identity.UserId, out var userId))
            {
                logger.LogError("AuthService returned an invalid identity for a payment request.");
                throw new PaymentServiceException(
                    StatusCodes.Status502BadGateway,
                    "Could not verify your account. Please try again.");
            }

            return (userId, identity.Roles);
        }
    }
}
