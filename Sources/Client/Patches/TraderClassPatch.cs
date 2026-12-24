using System;
using System.Reflection;
using System.Linq;
using EFT.Trading;
using HarmonyLib;
using SPTushonka.Reflection.Patching;
using SwiftXP.SPT.ShowMeTheMoney.Client.Extensions;

namespace SwiftXP.SPT.ShowMeTheMoney.Client.Patches;

public class TraderClassPatch : ModulePatch
{
    protected override MethodBase GetTargetMethod()
    {
        ConstructorInfo[] constructors = typeof(Trader).GetConstructors(
            BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance);

        ConstructorInfo? target = constructors.FirstOrDefault(x =>
            !x.IsStatic &&
            x.GetParameters().Length == 2 &&
            x.GetParameters()[0].ParameterType.Name.Contains("TradingSession"));

        target ??= constructors.FirstOrDefault(x =>
            !x.IsStatic &&
            x.GetParameters().Length == 2 &&
            x.GetParameters()[0].ParameterType != typeof(IntPtr));

        if (target is null)
        {
            throw new MissingMethodException(
                "Unable to find EFT.Trading.Trader(ITradingSession, TraderInfo) constructor.");
        }

        return target;
    }

    [PatchPostfix]
#pragma warning disable CA1707 // Identifiers should not contain underscores

    public static void PatchPostfix(Trader __instance)
#pragma warning restore CA1707 // Identifiers should not contain underscores

    {
        if (__instance is null)
        {
            return;
        }

        __instance.UpdateSupplyData();
    }
}
