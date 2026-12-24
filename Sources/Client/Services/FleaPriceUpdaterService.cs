using System;
using System.Collections.Generic;
using System.IO;
using System.Net.Http;
using System.Text.Json;
using System.Threading;
using System.Threading.Tasks;
using SPTushonka.Common.Http;
using SwiftXP.SPT.Common.ConfigurationManager;
using SwiftXP.SPT.Common.EFT;
using SwiftXP.SPT.Common.Loggers.Interfaces;
using SwiftXP.SPT.ShowMeTheMoney.Client.Contexts.Holders;
using SwiftXP.SPT.ShowMeTheMoney.Client.Data.Holders;

namespace SwiftXP.SPT.ShowMeTheMoney.Client.Services;

public class FleaPriceUpdaterService(ISimpleSptLogger simpleSptLogger)
{
    public async Task ContinuouslyUpdateFleaPricesAsync(CancellationToken cancellationToken)
    {
        TimeSpan interval = TimeSpan.FromSeconds(30);

        while (!cancellationToken.IsCancellationRequested)
        {
            try
            {
                if (_forceUpdate ||
                    ((!EFTHelper.IsInRaid || PluginContextHolder.Current!.Configuration!.UpdateDuringRaid.IsEnabled())
                        && (FleaPriceDataHolder.Current == null
                            || (DateTimeOffset.UtcNow - FleaPriceDataHolder.Current.Timestamp).TotalMinutes >= PluginContextHolder.Current!.Configuration!.UpdateInterval.GetValue())))
                {
                    _forceUpdate = false;

                    using HttpRequestMessage requestMessage =
                        RequestHandler.HttpClient.CreateNewHttpRequest(HttpMethod.Get, Constants.RemotePathToGetFleaPrices);

                    using HttpResponseMessage response = await RequestHandler.HttpClient.HttpClient.SendAsync(requestMessage, cancellationToken);
                    response.EnsureSuccessStatusCode();

                    if (cancellationToken.IsCancellationRequested)
                        break;

                    using Stream contentStream = await response.Content.ReadAsStreamAsync(cancellationToken);

                    Dictionary<string, double>? fleaPrices = await JsonSerializer.DeserializeAsync<Dictionary<string, double>>(
                        contentStream, cancellationToken: cancellationToken);

                    if (cancellationToken.IsCancellationRequested)
                        break;

                    if (fleaPrices != null)
                        FleaPriceDataHolder.UpdateData(fleaPrices);
                }

                if (cancellationToken.IsCancellationRequested)
                    break;
            }
            catch (OperationCanceledException)
            {
                break;
            }
            catch (Exception ex)
            {
                simpleSptLogger.LogException(ex);
            }
            finally
            {
                await Task.Delay(interval, cancellationToken);
            }
        }
    }

    public void ForceUpdate()
    {
        _forceUpdate = true;
    }

    private volatile bool _forceUpdate;
}