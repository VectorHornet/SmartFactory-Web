using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.SignalR;
using SmartFactory.Application.Abstractions;

namespace SmartFactory.Api.Realtime;

[Authorize]
public sealed class FactoryHub : Hub;

public sealed class SignalRChangePublisher(IHubContext<FactoryHub> hub, ILogger<SignalRChangePublisher> logger) : IChangePublisher
{
    public async Task PublishAsync(string module, CancellationToken cancellationToken)
    {
        try { await hub.Clients.All.SendAsync("changed", new { module, at = DateTimeOffset.UtcNow }, cancellationToken); }
        catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested) { }
        catch (Exception exception) { logger.LogWarning("Change notification failed: {ExceptionType}", exception.GetType().Name); }
    }
}
