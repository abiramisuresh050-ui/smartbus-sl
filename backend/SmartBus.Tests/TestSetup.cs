using System.Runtime.CompilerServices;
using SmartBus.Application.Features.Ticketing;

namespace SmartBus.Tests;

/// <summary>
/// One-time setup for the test assembly. The API normally calls this from Program.cs
/// using the Ticketing:HmacSecret configuration value.
/// </summary>
internal static class TestSetup
{
    public const string TicketHmacSecret = "test-ticket-hmac-secret";

    [ModuleInitializer]
    internal static void Initialize()
    {
        TicketSecurityHelper.Configure(TicketHmacSecret);
    }
}
