using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace WideLogs;

public static class LoggingMiddleware
{
    public static Microsoft.AspNetCore.Http.RequestDelegate Log(Microsoft.AspNetCore.Http.RequestDelegate @delegate)
    {
        return async context =>
        {
            var wideRequest = context.RequestServices.GetRequiredService<WideRequest>();
            var logFactory = context.RequestServices.GetRequiredService<ILoggerFactory>();
            var settings = context.RequestServices.GetRequiredService<IOptions<WideLogsSettings>>();

            try
            {
                await @delegate(context);
            }
            catch (Exception exception)
            {
                wideRequest.Set(LogLevel.Error);
                wideRequest.Set(exception);
                wideRequest.LogError("Unhandled exception processing");
                wideRequest.Scope ??= "UnhandledException";
                throw;
            }
            finally
            {
                if (wideRequest.Scope is not null)
                {
                    wideRequest.Set("Method", context.Request.Method);
                    wideRequest.Set("Path", context.Request.Path);
                    wideRequest.Set("StatusCode", context.Response.StatusCode);
                    var logger = logFactory.CreateLogger(wideRequest.Scope);
                    wideRequest.WriteTo(logger, settings.Value);
                }
            }
        };
    }
}
