using System.Security.Cryptography;
using System.Text;

namespace SmartBus.Application.Features.Ticketing;

public static class TicketSecurityHelper
{
    public const string ConfigKey = "Ticketing:HmacSecret";

    // HMAC signing secret, supplied once at startup from configuration (Ticketing:HmacSecret).
    private static byte[]? _secret;

    /// <summary>
    /// Sets the HMAC secret used to sign QR payloads. Call once at application startup.
    /// </summary>
    public static void Configure(string? hmacSecret)
    {
        if (string.IsNullOrWhiteSpace(hmacSecret))
        {
            throw new InvalidOperationException($"Configuration value '{ConfigKey}' is missing.");
        }

        _secret = Encoding.UTF8.GetBytes(hmacSecret);
    }

    /// <summary>
    /// Generates a unique serial number for a digital transit ticket: e.g. TKT-20261102-A8C3F1
    /// </summary>
    public static string GenerateTicketNumber()
    {
        var datePart = DateTime.UtcNow.ToString("yyyyMMdd");
        var randomBytes = new byte[3];
        RandomNumberGenerator.Fill(randomBytes);
        var hexPart = Convert.ToHexString(randomBytes).ToUpperInvariant();
        return $"TKT-{datePart}-{hexPart}";
    }

    /// <summary>
    /// Generates a signed, tamper-evident QR payload string.
    /// Format: SMARTBUS:TKT:{ticketNumber}:{passengerId}:{routeId}:{fare}:{expiresUnix}:{signature}
    /// </summary>
    public static string GenerateQrPayload(
        string ticketNumber,
        int passengerId,
        string routeId,
        decimal fare,
        DateTime expiresAt)
    {
        var expiresUnix = new DateTimeOffset(expiresAt).ToUnixTimeSeconds();
        var rawData = $"{ticketNumber}|{passengerId}|{routeId}|{fare:F2}|{expiresUnix}";
        var signature = ComputeHash(rawData);
        return $"SMARTBUS:TKT:{ticketNumber}:{passengerId}:{routeId}:{fare:F2}:{expiresUnix}:{signature}";
    }

    /// <summary>
    /// Generates a commuter digital pass QR payload for contactless tap-to-pay.
    /// Format: SMARTBUS:PASS:{passengerId}:{signature}
    /// </summary>
    public static string GenerateCommuterPassQr(int passengerId)
    {
        var rawData = $"PASS|{passengerId}";
        var signature = ComputeHash(rawData);
        return $"SMARTBUS:PASS:{passengerId}:{signature}";
    }

    /// <summary>
    /// Parses an incoming QR scan payload string and determines whether it is a Ticket or a Commuter Pass.
    /// </summary>
    public static (string Type, string Identifier, int? PassengerId) ParseQrScan(string scanPayload)
    {
        if (string.IsNullOrWhiteSpace(scanPayload))
        {
            return ("INVALID", string.Empty, null);
        }

        var payload = scanPayload.Trim();

        // 1. Check formatted digital ticket payload: SMARTBUS:TKT:{ticketNumber}:...
        if (payload.StartsWith("SMARTBUS:TKT:", StringComparison.OrdinalIgnoreCase))
        {
            var parts = payload.Split(':');
            if (parts.Length >= 3)
            {
                var ticketNum = parts[2];
                int? passId = parts.Length >= 4 && int.TryParse(parts[3], out var p) ? p : null;
                return ("TICKET", ticketNum, passId);
            }
        }

        // 2. Direct Ticket Number string (e.g. TKT-20261102-XXXX)
        if (payload.StartsWith("TKT-", StringComparison.OrdinalIgnoreCase))
        {
            return ("TICKET", payload, null);
        }

        // 3. Commuter Pass Tap: SMARTBUS:PASS:{passengerId}:...
        if (payload.StartsWith("SMARTBUS:PASS:", StringComparison.OrdinalIgnoreCase))
        {
            var parts = payload.Split(':');
            if (parts.Length >= 3 && int.TryParse(parts[2], out var passId))
            {
                return ("PASS", $"PASS-{passId}", passId);
            }
        }

        // 4. Legacy / Physical card format: SL-PASS-750-{passengerId} or SL-PASS-{passengerId}
        if (payload.Contains("PASS", StringComparison.OrdinalIgnoreCase))
        {
            var lastSegment = payload.Split('-').LastOrDefault();
            if (int.TryParse(lastSegment, out var passId))
            {
                return ("PASS", $"PASS-{passId}", passId);
            }
        }

        return ("UNKNOWN", payload, null);
    }

    private static string ComputeHash(string input)
    {
        var secret = _secret ?? throw new InvalidOperationException(
            $"TicketSecurityHelper is not configured. Set '{ConfigKey}' and call Configure at startup.");

        using var hmac = new HMACSHA256(secret);
        var hash = hmac.ComputeHash(Encoding.UTF8.GetBytes(input));
        return Convert.ToHexString(hash)[..8]; // First 8 characters of signature
    }
}

