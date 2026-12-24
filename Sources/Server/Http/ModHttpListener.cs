using System;
using System.Collections.Generic;
using System.Text.Json;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Http;
using SPTarkov.Common.Models.Logging;
using SPTarkov.DI.Annotations;
using SPTarkov.Server.Core.DI;
using SPTarkov.Server.Core.Models.Common;
using SPTarkov.Server.Core.Servers.Http;
using SwiftXP.SPT.ShowMeTheMoney.Server.Services;

namespace SwiftXP.SPT.ShowMeTheMoney.Server.Http;

[Injectable(InjectionType = InjectionType.Singleton, TypePriority = OnLoadOrder.Routers + 1)]
public class ModHttpListener(
    ISptLogger<ModHttpListener> sptLogger,
    FleaPricesService fleaPricesService,
    RagfairConfigService ragfairConfigService,
    SptHttpListener sptHttpListener) : IHttpListener
{
    private static readonly PathString s_pathGetFleaPrices = new($"{Constants.RoutePrefix}{Constants.RouteGetFleaPrices}");
    private static readonly PathString s_pathGetPartialRagfairConfig = new($"{Constants.RoutePrefix}{Constants.RouteGetPartialRagfairConfig}");

    public bool CanHandle(HttpContext context)
    {
        return context.Request.Path.StartsWithSegments(Constants.RoutePrefix, StringComparison.OrdinalIgnoreCase);
    }

    public async Task HandleAsync(MongoId sessionId, HttpContext context, CancellationToken cancellationToken = default)
    {
        try
        {
            PathString path = context.Request.Path;

            if (path.Equals(s_pathGetFleaPrices, StringComparison.OrdinalIgnoreCase))
            {
                await HandleGetFleaPricesAsync(sessionId, context, cancellationToken);
            }
            else if (path.Equals(s_pathGetPartialRagfairConfig, StringComparison.OrdinalIgnoreCase))
            {
                await HandleGetPartialRagfairConfigAsync(sessionId, context, cancellationToken);
            }
            else
            {
                await HandleUnknownRouteAsync(context, path.Value ?? string.Empty);
            }
        }
        catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
        {
            throw;
        }
        catch (Exception ex)
        {
            sptLogger.Error($"{Constants.LoggerPrefix}[ERROR] Error handling request: {ex.Message}");

            context.Response.StatusCode = 500;
        }
    }

    private async Task HandleGetFleaPricesAsync(MongoId sessionId, HttpContext context, CancellationToken cancellationToken)
    {
        IReadOnlyDictionary<string, double> result = fleaPricesService.Get();
        string json = JsonSerializer.Serialize(result);

        await sptHttpListener.SendZlibJsonAsync(context.Request, context.Response, json, sessionId, cancellationToken);
    }

    private async Task HandleGetPartialRagfairConfigAsync(MongoId sessionId, HttpContext context, CancellationToken cancellationToken)
    {
        Data.PartialRagfairConfig result = ragfairConfigService.Get();
        string json = JsonSerializer.Serialize(result);

        await sptHttpListener.SendZlibJsonAsync(context.Request, context.Response, json, sessionId, cancellationToken);
    }

    private Task HandleUnknownRouteAsync(HttpContext context, string requestPath)
    {
        sptLogger.Warning($"{Constants.LoggerPrefix}[WARNING] Unknown route: {requestPath}");

        context.Response.StatusCode = 404;

        return Task.CompletedTask;
    }
}
