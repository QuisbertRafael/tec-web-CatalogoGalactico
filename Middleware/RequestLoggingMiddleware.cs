using System.Diagnostics;
using System.Security.Cryptography;
using System.Text;
using Serilog.Context;

namespace CatalogoGalactico.Middleware;

public class RequestLoggingMiddleware(
    RequestDelegate next,
    ILogger<RequestLoggingMiddleware> logger)
{
    public async Task InvokeAsync(HttpContext context)
    {
        var correlationId = Guid.NewGuid().ToString("N");

        context.TraceIdentifier = correlationId;

        context.Response.OnStarting(() =>
        {
            context.Response.Headers["X-Correlation-Id"] =
                correlationId;

            return Task.CompletedTask;
        });

        using var scope = LogContext.PushProperty(
            "CorrelationId", correlationId);

        var reloj = Stopwatch.StartNew();

        var ip = context.Connection.RemoteIpAddress
            ?.ToString() ?? "desconocida";

        var userAgent = context.Request.Headers
            .UserAgent.ToString();

        var datosCliente = $"{ip}|{userAgent}";

        var huella = Convert.ToHexString(
            SHA256.HashData(
                Encoding.UTF8.GetBytes(datosCliente)));

        var metodo = context.Request.Method;
        var ruta = context.Request.Path.ToString();

        logger.LogInformation(
            "Inicio {Metodo} {Ruta} Huella={Huella}",
            metodo, ruta, huella);

        var estado = 500;

        try
        {
            await next(context);
            estado = context.Response.StatusCode;
        }
        catch (OperationCanceledException)
            when (context.RequestAborted.IsCancellationRequested)
        {
            estado = 499;
            throw;
        }
        finally
        {
            reloj.Stop();

            if (estado == 403)
            {
                logger.LogWarning(
                    "Acceso denegado al recurso {Ruta}",
                    ruta);
            }

            var nivel = estado >= 500
                ? LogLevel.Error
                : estado >= 400
                    ? LogLevel.Warning
                    : LogLevel.Information;

            logger.Log(
                nivel,
                "Fin {Metodo} {Ruta} Estado={Estado} " +
                "Duracion={Duracion}ms Huella={Huella}",
                metodo,
                ruta,
                estado,
                reloj.ElapsedMilliseconds,
                huella);
        }
    }
}