using System.Globalization;
using System.Text;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;

namespace WideLogs;

public static class LoggingMiddleware
{
    public static Microsoft.AspNetCore.Http.RequestDelegate Log(Microsoft.AspNetCore.Http.RequestDelegate @delegate)
    {
        return async context =>
        {
            var wideRequest = context.RequestServices.GetRequiredService<WideRequest>();
            var logFactory = context.RequestServices.GetRequiredService<ILoggerFactory>();

            try
            {
                await @delegate(context);
            }
            catch (Exception exception)
            {
                wideRequest.Set(LogLevel.Error);
                wideRequest.Set("Method", context.Request.Method);
                wideRequest.Set("Path", context.Request.Path);
                wideRequest.Set(exception);
                throw;
            }
            finally
            {
                if (wideRequest.Scope is not null)
                {
                    var logger = logFactory.CreateLogger(wideRequest.Scope);
                    const string message = "{Fields} - {Message}";
                    if (wideRequest.Exception is null)
                    {
                        logger.Log(wideRequest.Level, message, wideRequest.Fields(), wideRequest.Events());
                    }
                    else
                    {
                        logger.Log(wideRequest.Level, wideRequest.Exception, message, wideRequest.Fields(), wideRequest.Events());
                    }
                }
            }
        };
    }

    private static string FormatMessage(WideRequest.Event entry)
    {
        var format = new StringBuilder();
        var valueIndex = 0;

        for (var index = 0; index < entry.Message.Length; index++)
        {
            var current = entry.Message[index];
            if (current == '{' && index + 1 < entry.Message.Length && entry.Message[index + 1] == '{')
            {
                format.Append("{{");
                index++;
                continue;
            }

            if (current == '}' && index + 1 < entry.Message.Length && entry.Message[index + 1] == '}')
            {
                format.Append("}}");
                index++;
                continue;
            }

            if (current != '{')
            {
                format.Append(current);
                continue;
            }

            var closingBrace = entry.Message.IndexOf('}', index + 1);
            if (closingBrace < 0)
            {
                format.Append(current);
                continue;
            }

            var separator = -1;
            for (var tokenIndex = index + 1; tokenIndex < closingBrace; tokenIndex++)
            {
                if (entry.Message[tokenIndex] is ',' or ':')
                {
                    separator = tokenIndex;
                    break;
                }
            }

            format.Append('{').Append(valueIndex++);
            if (separator >= 0)
            {
                format.Append(entry.Message.AsSpan(separator, closingBrace - separator));
            }
            format.Append('}');
            index = closingBrace;
        }

        return string.Format(CultureInfo.InvariantCulture, format.ToString(), entry.Values);
    }
}