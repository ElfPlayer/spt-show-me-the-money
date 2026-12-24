using BepInEx;
using BepInEx.Unity.IL2CPP;
using SPTushonka.Reflection.Patching;
using SwiftXP.SPT.Common.ConfigurationManager;
using SwiftXP.SPT.Common.Loggers;
using SwiftXP.SPT.ShowMeTheMoney.Client.Configuration;
using SwiftXP.SPT.ShowMeTheMoney.Client.Contexts.Holders;
using SwiftXP.SPT.ShowMeTheMoney.Client.Patches;
using SwiftXP.SPT.ShowMeTheMoney.Client.Services;
using System;
using System.Threading;

namespace SwiftXP.SPT.ShowMeTheMoney.Client;

[BepInPlugin("com.swiftxp.spt.showmethemoney", "Show Me The Money", "2.8.0")]
[BepInDependency("com.sptushonka.custom")]
[BepInDependency("com.fika.headless", BepInDependency.DependencyFlags.SoftDependency)]
[BepInProcess("EscapeFromTarkov.exe")]
public class Plugin : BasePlugin
{
    public static void EnableTooltipUpdatePatch()
    {
        s_tooltipUpdatePatch?.Enable();
    }

    public static void DisableTooltipUpdatePatch()
    {
        s_tooltipUpdatePatch?.Disable();
    }

    public override void Load()
    {
        // Todo: Check if mod is running under fika headless.

        BepInPlugin metadata = MetadataHelper.GetMetadata(this);
        SimpleSptLogger simpleSptLogger = new(metadata.GUID, metadata.Version.ToString());
        PluginConfiguration pluginConfiguration = new(Config, OnForceUpdate);

        PluginContextHolder.SetContextInstances(simpleSptLogger, pluginConfiguration);

        _fleaPriceUpdaterCancellationTokenSource = new CancellationTokenSource();
        _partialRagfairConfigServiceCancellationTokenSource = new CancellationTokenSource();

        _ = new PartialRagfairConfigService(simpleSptLogger)
            .GetPartialRagfairConfigAsync(_partialRagfairConfigServiceCancellationTokenSource.Token);

        _fleaPriceUpdaterService = new FleaPriceUpdaterService(simpleSptLogger);
        _ = _fleaPriceUpdaterService.ContinuouslyUpdateFleaPricesAsync(_fleaPriceUpdaterCancellationTokenSource.Token);

        EnablePatches();
    }

    private static void EnablePatches()
    {
        new TraderClassPatch().Enable();

        new EditBuildScreenShowPatch().Enable();
        new EditBuildScreenClosePatch().Enable();

        new GridItemOnPointerEnterPatch().Enable();
        new GridItemOnPointerExitPatch().Enable();

        new InventoryScreenClosePatch().Enable();

        new SimpleTooltipShowPatch().Enable();

        s_tooltipUpdatePatch = new TooltipUpdatePatch();

        if (PluginContextHolder.Current.Configuration?.FleaTaxToggleMode.IsEnabled() ?? false)
            EnableTooltipUpdatePatch();
    }

    private void OnForceUpdate()
    {
        if (_fleaPriceUpdaterService != null)
            _fleaPriceUpdaterService.ForceUpdate();
    }

    private void Cleanup()
    {
        if (_fleaPriceUpdaterCancellationTokenSource != null)
        {
            _fleaPriceUpdaterCancellationTokenSource.Cancel();
            _fleaPriceUpdaterCancellationTokenSource.Dispose();
            _fleaPriceUpdaterCancellationTokenSource = null;
        }

        if (_partialRagfairConfigServiceCancellationTokenSource != null)
        {
            _partialRagfairConfigServiceCancellationTokenSource.Cancel();
            _partialRagfairConfigServiceCancellationTokenSource.Dispose();
            _partialRagfairConfigServiceCancellationTokenSource = null;
        }
    }

    public override bool Unload()
    {
        Cleanup();
        return true;
    }

    private CancellationTokenSource? _fleaPriceUpdaterCancellationTokenSource;

    private CancellationTokenSource? _partialRagfairConfigServiceCancellationTokenSource;

    private FleaPriceUpdaterService? _fleaPriceUpdaterService;

    private static ModulePatch? s_tooltipUpdatePatch;
}
