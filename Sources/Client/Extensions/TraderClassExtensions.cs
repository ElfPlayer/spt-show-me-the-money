using System;
using System.Reflection;
using Comfort.Common;
using EFT;
using EFT.Trading;
using SwiftXP.SPT.Common.Sessions;
using SwiftXP.SPT.ShowMeTheMoney.Client.Contexts.Holders;

namespace SwiftXP.SPT.ShowMeTheMoney.Client.Extensions;

public static class TraderClassExtensions
{
    private static readonly PropertyInfo? s_supplyDataProperty = ResolveSupplyDataProperty();
    private static readonly FieldInfo? s_supplyDataField = ResolveSupplyDataField();

    private static PropertyInfo? ResolveSupplyDataProperty()
    {
        const BindingFlags flags = BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance;

        foreach (string propertyName in new[] { "_supplyData", "SupplyData_0", "SupplyData" })
        {
            PropertyInfo? propertyInfo = typeof(Trader).GetProperty(propertyName, flags);
            if (propertyInfo is not null)
                return propertyInfo;
        }

        return null;
    }

    private static FieldInfo? ResolveSupplyDataField()
    {
        const BindingFlags flags = BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance;

        foreach (string fieldName in new[] { "SupplyData_0", "SupplyData", "_supplyData" })
        {
            FieldInfo? fieldInfo = typeof(Trader).GetField(fieldName, flags);
            if (fieldInfo is not null)
                return fieldInfo;
        }

        return null;
    }

    private static SupplyData? GetSupplyDataValue(Trader trader) =>
        (s_supplyDataProperty?.GetValue(trader) ?? s_supplyDataField?.GetValue(trader)) as SupplyData;

    private static void SetSupplyDataValue(Trader trader, SupplyData value)
    {
        if (s_supplyDataProperty is not null)
            s_supplyDataProperty.SetValue(trader, value);
        else
            s_supplyDataField?.SetValue(trader, value);
    }

    public static SupplyData? GetSupplyData(this Trader trader) =>
        GetSupplyDataValue(trader);

    public static async void UpdateSupplyData(this Trader trader)
    {
        try
        {
            if (GetSupplyDataValue(trader) is null)
            {
                Result<SupplyData> result = await SptSession.Session.GetSupplyData(trader.Id);
                if (result.Failed)
                {
                    PluginContextHolder.Current.SptLogger?
                        .LogError("Unable to update supply data for trader(s)! Plug-in will not work properly without that data");

                    return;
                }

                SetSupplyDataValue(trader, result.Value);
            }
        }
        catch (Exception exception)
        {
            PluginContextHolder.Current.SptLogger?
                .LogException(exception);
        }
    }
}
