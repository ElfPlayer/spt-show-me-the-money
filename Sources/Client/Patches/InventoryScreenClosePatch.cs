using EFT.UI;
using SPTushonka.Reflection.Patching;
using System.Reflection;
using HarmonyLib;
using SwiftXP.SPT.ShowMeTheMoney.Client.Contexts.Holders;

namespace SwiftXP.SPT.ShowMeTheMoney.Client.Patches;

public class InventoryScreenClosePatch : ModulePatch
{
    protected override MethodBase GetTargetMethod() =>
        AccessTools.FirstMethod(typeof(InventoryScreen), x => x.Name == nameof(InventoryScreen.Close));

    [PatchPrefix]
    public static void PatchPrefix()
    {
        PluginContextHolder.SetHoveredItem(null);
        SimpleTooltipShowPatch.OnClose();
    }
}