using System.Diagnostics;
using Mediator;
using Microsoft.Extensions.Logging;

namespace ProductCatalog.Application.Common.Behaviors;

public sealed class LoggingBehavior<TMessage, TResponse>(
    ILogger<LoggingBehavior<TMessage, TResponse>> logger)
    : IPipelineBehavior<TMessage, TResponse>
    where TMessage : IMessage
{
    public async ValueTask<TResponse> Handle(
        TMessage message,
        MessageHandlerDelegate<TMessage, TResponse> next,
        CancellationToken cancellationToken)
    {
        var messageName = typeof(TMessage).Name;
        var startedAt = Stopwatch.GetTimestamp();

        logger.LogInformation("Handling {MessageName}", messageName);

        try
        {
            var response = await next(message, cancellationToken);
            var elapsedMs = Stopwatch.GetElapsedTime(startedAt).TotalMilliseconds;

            logger.LogInformation(
                "Handled {MessageName} in {ElapsedMs:F2} ms",
                messageName,
                elapsedMs);

            return response;
        }
        catch (Exception ex)
        {
            var elapsedMs = Stopwatch.GetElapsedTime(startedAt).TotalMilliseconds;

            logger.LogError(
                ex,
                "Error handling {MessageName} after {ElapsedMs:F2} ms",
                messageName,
                elapsedMs);

            throw;
        }
    }
}
