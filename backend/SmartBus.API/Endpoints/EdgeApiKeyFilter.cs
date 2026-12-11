using System.Security.Cryptography;
using System.Text;

namespace SmartBus.API.Endpoints;

/// <summary>
/// Endpoint filter that only lets trusted edge devices (camera / GPS units) call telemetry endpoints.
/// The device must send the shared secret from configuration (EdgeDevices:ApiKey) in the X-API-KEY header.
/// When <c>allowStaffUsers</c> is true, a signed-in Admin or Driver is also accepted (used by the
/// dashboard "reset occupancy" buttons, which authenticate with their JWT instead of the device key).
/// </summary>
public class EdgeApiKeyFilter : IEndpointFilter
{
    public const string HeaderName = "X-API-KEY";
    public const string ConfigKey = "EdgeDevices:ApiKey";

    private readonly IConfiguration _configuration;
    private readonly bool _allowStaffUsers;

    public EdgeApiKeyFilter(IConfiguration configuration, bool allowStaffUsers = false)
    {
        _configuration = configuration;
        _allowStaffUsers = allowStaffUsers;
    }

    public async ValueTask<object?> InvokeAsync(EndpointFilterInvocationContext context, EndpointFilterDelegate next)
    {
        var httpContext = context.HttpContext;

        if (_allowStaffUsers && (httpContext.User.IsInRole("Admin") || httpContext.User.IsInRole("Driver")))
        {
            return await next(context);
        }

        var providedKey = httpContext.Request.Headers[HeaderName].ToString();
        if (!IsValidKey(providedKey, _configuration[ConfigKey]))
        {
            return Results.Json(
                new { message = "A valid X-API-KEY header is required for edge device telemetry." },
                statusCode: StatusCodes.Status401Unauthorized);
        }

        return await next(context);
    }

    /// <summary>
    /// Constant-time comparison. Both values are hashed first so the comparison does not
    /// leak the key length either. An empty or unconfigured key never matches.
    /// </summary>
    public static bool IsValidKey(string? providedKey, string? expectedKey)
    {
        if (string.IsNullOrEmpty(providedKey) || string.IsNullOrEmpty(expectedKey))
        {
            return false;
        }

        var providedHash = SHA256.HashData(Encoding.UTF8.GetBytes(providedKey));
        var expectedHash = SHA256.HashData(Encoding.UTF8.GetBytes(expectedKey));
        return CryptographicOperations.FixedTimeEquals(providedHash, expectedHash);
    }
}
