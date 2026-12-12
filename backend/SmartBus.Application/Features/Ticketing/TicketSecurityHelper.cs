using System.Security.Cryptography;
using System.Text;

namespace SmartBus.Application.Features.Ticketing;

/// <summary>Result of checking the signature in a scanned QR payload.</summary>
public enum QrSignatureStatus
{
    /// <summary>A SmartBus ticket or pass QR whose signature matches.</summary>
    Valid,
    /// <summary>A SmartBus ticket or pass QR whose signature is wrong, missing or malformed (altered or forged).</summary>
    Invalid,
    /// <summary>Not a signed SmartBus payload, e.g. a bare ticket number typed in by hand.</summary>
    NotSigned
}

public static class TicketSecurityHelper
{
    // Ticket signatures stay 8 hex characters so tickets issued before verification existed still scan;
    // a ticket must also exist in the database and can be used once. Passes are protected by the signature alone,
    // so they use 16 characters (64 bits).
    private const int TicketSignatureLength = 8;
    private const int PassSignatureLength = 16;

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
        var signature = ComputeHash(rawData, TicketSignatureLength);
        return $"SMARTBUS:TKT:{ticketNumber}:{passengerId}:{routeId}:{fare:F2}:{expiresUnix}:{signature}";
    }

    /// <summary>
    /// Generates a commuter digital pass QR payload for contactless tap-to-pay.
    /// Format: SMARTBUS:PASS:{passengerId}:{signature}
    /// </summary>
    public static string GenerateCommuterPassQr(int passengerId)
    {
        var rawData = $"PASS|{passengerId}";
        var signature = ComputeHash(rawData, PassSignatureLength);
        return $"SMARTBUS:PASS:{passengerId}:{signature}";
    }

    /// <summary>
    /// Checks the HMAC signature of a scanned SMARTBUS:TKT or SMARTBUS:PASS payload.
    /// Anything that does not start with those prefixes is reported as <see cref="QrSignatureStatus.NotSigned"/>.
    /// </summary>
    public static QrSignatureStatus VerifyQr(string? scanPayload)
    {
        var payload = scanPayload?.Trim() ?? string.Empty;
        var parts = payload.Split(':');

        if (payload.StartsWith("SMARTBUS:TKT:", StringComparison.OrdinalIgnoreCase))
        {
            // SMARTBUS:TKT:{ticketNumber}:{passengerId}:{routeId}:{fare}:{expiresUnix}:{signature}
            if (parts.Length != 8) return QrSignatureStatus.Invalid;
            var rawData = $"{parts[2]}|{parts[3]}|{parts[4]}|{parts[5]}|{parts[6]}";
            return SignatureMatches(rawData, parts[7], TicketSignatureLength) ? QrSignatureStatus.Valid : QrSignatureStatus.Invalid;
        }

        if (payload.StartsWith("SMARTBUS:PASS:", StringComparison.OrdinalIgnoreCase))
        {
            // SMARTBUS:PASS:{passengerId}:{signature}
            if (parts.Length != 4) return QrSignatureStatus.Invalid;
            return SignatureMatches($"PASS|{parts[2]}", parts[3], PassSignatureLength) ? QrSignatureStatus.Valid : QrSignatureStatus.Invalid;
        }

        return QrSignatureStatus.NotSigned;
    }

    private static bool SignatureMatches(string rawData, string provided, int length)
    {
        var expected = Encoding.ASCII.GetBytes(ComputeHash(rawData, length));
        var actual = Encoding.ASCII.GetBytes(provided.Trim().ToUpperInvariant());
        return CryptographicOperations.FixedTimeEquals(expected, actual); // false when the lengths differ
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

    private static string ComputeHash(string input, int length)
    {
        var secret = _secret ?? throw new InvalidOperationException(
            $"TicketSecurityHelper is not configured. Set '{ConfigKey}' and call Configure at startup.");

        using var hmac = new HMACSHA256(secret);
        var hash = hmac.ComputeHash(Encoding.UTF8.GetBytes(input));
        return Convert.ToHexString(hash)[..length]; // first characters of the signature
    }
}

