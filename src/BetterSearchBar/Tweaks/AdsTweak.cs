using System.Runtime.Versioning;
using BetterSearchBar.Core;
using Microsoft.Win32;

namespace BetterSearchBar.Tweaks;

[SupportedOSPlatform("windows")]
public class AdsTweak(IRegistryProvider registry) : ITweak
{
    private const string ContentDeliveryKey = @"Software\Microsoft\Windows\CurrentVersion\ContentDeliveryManager";
    private const string CloudContentPolicyKey = @"SOFTWARE\Policies\Microsoft\Windows\CloudContent";

    public AdsTweak() : this(WindowsRegistryProvider.Instance) { }

    public string Id => "ads";
    public string Title => "Реклама и промо-игры («Игры для вас», карточки)";
    public string Description => "Отключает предложения спонсируемых игр, рекламные карточки и автоустановку мусорных приложений в меню поиска и системы.";
    public bool RequiresElevation => false;

    public bool IsApplied()
    {
        var suggestions = registry.GetDword(RegistryHive.CurrentUser, ContentDeliveryKey, "SystemPaneSuggestionsEnabled");
        var sub338388 = registry.GetDword(RegistryHive.CurrentUser, ContentDeliveryKey, "SubscribedContent-338388Enabled");
        var sub338389 = registry.GetDword(RegistryHive.CurrentUser, ContentDeliveryKey, "SubscribedContent-338389Enabled");
        var silentApps = registry.GetDword(RegistryHive.CurrentUser, ContentDeliveryKey, "SilentInstalledAppsEnabled");

        return suggestions == 0 && sub338388 == 0 && sub338389 == 0 && silentApps == 0;
    }

    public TweakResult Apply()
    {
        var batch = new RegistryWriteBatch(registry);
        batch.SetDword(RegistryHive.CurrentUser, ContentDeliveryKey, "SystemPaneSuggestionsEnabled", 0);
        // 338388: suggestions in Start/Search, 338389: Windows tips/spotlight cards
        batch.SetDword(RegistryHive.CurrentUser, ContentDeliveryKey, "SubscribedContent-338388Enabled", 0);
        batch.SetDword(RegistryHive.CurrentUser, ContentDeliveryKey, "SubscribedContent-338389Enabled", 0);
        batch.SetDword(RegistryHive.CurrentUser, ContentDeliveryKey, "SilentInstalledAppsEnabled", 0);
        batch.SetDword(RegistryHive.LocalMachine, CloudContentPolicyKey, "DisableWindowsConsumerFeatures", 1);
        return batch.ToResult();
    }

    public TweakResult Revert()
    {
        var batch = new RegistryWriteBatch(registry);
        batch.SetDword(RegistryHive.CurrentUser, ContentDeliveryKey, "SystemPaneSuggestionsEnabled", 1);
        batch.SetDword(RegistryHive.CurrentUser, ContentDeliveryKey, "SubscribedContent-338388Enabled", 1);
        batch.SetDword(RegistryHive.CurrentUser, ContentDeliveryKey, "SubscribedContent-338389Enabled", 1);
        batch.SetDword(RegistryHive.CurrentUser, ContentDeliveryKey, "SilentInstalledAppsEnabled", 1);
        batch.DeleteValue(RegistryHive.LocalMachine, CloudContentPolicyKey, "DisableWindowsConsumerFeatures");
        return batch.ToResult();
    }
}
