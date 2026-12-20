using Buklat.Services;
using Microsoft.AspNetCore.Mvc;

namespace Buklat.Controllers;

[ApiController]
[Route("api/events")]
public class EventsController : ControllerBase
{
    private readonly RealtimeEventBus _eventBus;

    public EventsController(RealtimeEventBus eventBus)
    {
        _eventBus = eventBus;
    }

    [HttpGet]
    public async Task Stream(CancellationToken cancellationToken)
    {
        Response.Headers.CacheControl = "no-cache";
        Response.Headers.Connection = "keep-alive";
        Response.ContentType = "text/event-stream";

        var (subscriptionId, reader) = _eventBus.Subscribe();

        try
        {
            await Response.WriteAsync("event: connected\ndata: {\"status\":\"ready\"}\n\n", cancellationToken);
            await Response.Body.FlushAsync(cancellationToken);

            await foreach (var message in reader.ReadAllAsync(cancellationToken))
            {
                await Response.WriteAsync($"event: change\ndata: {message}\n\n", cancellationToken);
                await Response.Body.FlushAsync(cancellationToken);
            }
        }
        catch (OperationCanceledException)
        {
            // Client disconnected cleanly.
        }
        finally
        {
            _eventBus.Unsubscribe(subscriptionId);
        }
    }
}
