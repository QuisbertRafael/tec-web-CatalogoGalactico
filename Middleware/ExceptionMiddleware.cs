using Microsoft.AspNetCore.Mvc;

namespace CatalogoGalactico.Middleware;

public class ExceptionMiddleware(
    RequestDelegate next,
    ILogger<ExceptionMiddleware> logger)
{
    public async Task InvokeAsync(HttpContext context)
    {
        try
        {
            await next(context);
        }
        catch (OperationCanceledException)
            when (context.RequestAborted.IsCancellationRequested)
        {
            throw;
        }
        catch (Exception ex)
        {
            logger.LogError(
                ex,
                "Error no controlado. CorrelationId={CorrelationId}",
                context.TraceIdentifier);

            if (context.Response.HasStarted)
                throw;

            context.Response.Clear();

            await Results.Problem(
                statusCode: 500,
                title: "Error interno del servidor",
                detail: "Ocurrió un error inesperado.",
                extensions: new Dictionary<string, object?>
                {
                    ["correlationId"] = context.TraceIdentifier
                }
            ).ExecuteAsync(context);
        }
    }
}