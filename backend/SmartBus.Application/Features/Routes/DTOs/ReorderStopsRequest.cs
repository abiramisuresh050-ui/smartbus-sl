namespace SmartBus.Application.Features.Routes.DTOs;

public class ReorderStopsRequest
{
    public List<string> StopIds { get; set; } = new();
}

