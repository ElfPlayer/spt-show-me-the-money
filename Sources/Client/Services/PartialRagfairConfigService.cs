using System;
using System.Collections.Generic;
using System.Text.Json;
using System.Threading;
using System.Threading.Tasks;
using EFT;
using SPTushonka.Common.Http;
using SwiftXP.SPT.Common.Loggers.Interfaces;
using SwiftXP.SPT.ShowMeTheMoney.Client.Data;
using SwiftXP.SPT.ShowMeTheMoney.Client.Data.Holders;

namespace SwiftXP.SPT.ShowMeTheMoney.Client.Services;

public class PartialRagfairConfigService(ISimpleSptLogger simpleSptLogger)
{
    public async Task GetPartialRagfairConfigAsync(CancellationToken cancellationToken)
    {
        try
        {
            string jsonResult = await RequestHandler.GetJsonAsync(Constants.RemotePathToGetPartialRagfairConfig);

            if (cancellationToken.IsCancellationRequested)
                return;

            PartialRagfairConfig? partialRagfairConfig = await Task.Run(() => Parse(jsonResult));

            if (cancellationToken.IsCancellationRequested)
                return;

            if (partialRagfairConfig != null)
                PartialRagfairConfigHolder.UpdateData(partialRagfairConfig);
        }
        catch (OperationCanceledException)
        {

        }
        catch (Exception ex)
        {
            simpleSptLogger.LogException(ex);
        }
    }

    private static PartialRagfairConfig Parse(string json)
    {
        using JsonDocument document = JsonDocument.Parse(json);
        PartialRagfairConfig config = new();

        foreach (JsonProperty property in document.RootElement.EnumerateObject())
        {
            switch (property.Name.ToLowerInvariant())
            {
                case "base":
                    config.Base = property.Value.GetInt32();
                    break;
                case "itempricemultiplier":
                    if (property.Value.ValueKind == JsonValueKind.Object)
                        config.ItemPriceMultiplier = ToMultiplierDictionary(property.Value);
                    break;
                case "maxsellchancepercent":
                    config.MaxSellChancePercent = property.Value.GetInt32();
                    break;
                case "sellmultiplier":
                    config.SellMultiplier = property.Value.GetDouble();
                    break;
            }
        }

        return config;
    }

    private static Dictionary<MongoID, double> ToMultiplierDictionary(JsonElement element)
    {
        Dictionary<MongoID, double> result = new();

        foreach (JsonProperty property in element.EnumerateObject())
        {
            if (property.Value.ValueKind == JsonValueKind.Number && property.Value.TryGetDouble(out double value))
                result[new MongoID(property.Name)] = value;
        }

        return result;
    }
}
