using System.Runtime.Versioning;
using BetterSearchBar.Core;
using Microsoft.Win32;

namespace BetterSearchBar.Tweaks;

[SupportedOSPlatform("windows")]
public class RecommendationsTweak(IRegistryProvider registry) : ITweak
{
    private const string UserExplorerPolicyKey = @"Software\Policies\Microsoft\Windows\Explorer";
    private const string MachineExplorerPolicyKey = @"SOFTWARE\Policies\Microsoft\Windows\Explorer";
    private const string ExplorerAdvancedKey = @"Software\Microsoft\Windows\CurrentVersion\Explorer\Advanced";
    private const string ContentDeliveryKey = @"Software\Microsoft\Windows\CurrentVersion\ContentDeliveryManager";

    public RecommendationsTweak() : this(WindowsRegistryProvider.Instance) { }

    public string Id => "recommendations";
    public string Title => "Блок «Рекомендации» (советы, ярлыки, настройки)";
    public string Description => "Отключает блок «Рекомендации» в меню Пуск и поиске (советы, ярлыки, настройки и рекомендуемые приложения).";
    public bool RequiresElevation => false;

    public bool IsApplied()
    {
        var userHideRec = registry.GetDword(RegistryHive.CurrentUser, UserExplorerPolicyKey, "HideRecommendedSection");
        var machineHideRec = registry.GetDword(RegistryHive.LocalMachine, MachineExplorerPolicyKey, "HideRecommendedSection");
        var iris = registry.GetDword(RegistryHive.CurrentUser, ExplorerAdvancedKey, "Start_IrisRecommendations");
        var sub353698 = registry.GetDword(RegistryHive.CurrentUser, ContentDeliveryKey, "SubscribedContent-353698Enabled");

        return (userHideRec == 1 || machineHideRec == 1) && iris == 0 && sub353698 == 0;
    }

    public TweakResult Apply()
    {
        var batch = new RegistryWriteBatch(registry);
        batch.SetDword(RegistryHive.CurrentUser, UserExplorerPolicyKey, "HideRecommendedSection", 1);
        batch.SetDword(RegistryHive.CurrentUser, UserExplorerPolicyKey, "NoRecentDocsHistory", 1);

        batch.SetDword(RegistryHive.CurrentUser, ExplorerAdvancedKey, "Start_IrisRecommendations", 0);
        batch.SetDword(RegistryHive.CurrentUser, ExplorerAdvancedKey, "Start_TrackDocs", 0);
        batch.SetDword(RegistryHive.CurrentUser, ExplorerAdvancedKey, "Start_AccountNotifications", 0);
        batch.SetDword(RegistryHive.CurrentUser, ExplorerAdvancedKey, "Start_Layout", 1);

        // 353694/353696/353698: Start menu recommended tips, websites, and app suggestions
        batch.SetDword(RegistryHive.CurrentUser, ContentDeliveryKey, "SubscribedContent-353698Enabled", 0);
        batch.SetDword(RegistryHive.CurrentUser, ContentDeliveryKey, "SubscribedContent-353694Enabled", 0);
        batch.SetDword(RegistryHive.CurrentUser, ContentDeliveryKey, "SubscribedContent-353696Enabled", 0);

        batch.SetDword(RegistryHive.LocalMachine, MachineExplorerPolicyKey, "HideRecommendedSection", 1);
        batch.SetDword(RegistryHive.LocalMachine, MachineExplorerPolicyKey, "NoRecentDocsHistory", 1);
        return batch.ToResult();
    }

    public TweakResult Revert()
    {
        var batch = new RegistryWriteBatch(registry);
        batch.DeleteValue(RegistryHive.CurrentUser, UserExplorerPolicyKey, "HideRecommendedSection");
        batch.DeleteValue(RegistryHive.CurrentUser, UserExplorerPolicyKey, "NoRecentDocsHistory");

        batch.SetDword(RegistryHive.CurrentUser, ExplorerAdvancedKey, "Start_IrisRecommendations", 1);
        batch.SetDword(RegistryHive.CurrentUser, ExplorerAdvancedKey, "Start_TrackDocs", 1);
        batch.SetDword(RegistryHive.CurrentUser, ExplorerAdvancedKey, "Start_AccountNotifications", 1);
        batch.DeleteValue(RegistryHive.CurrentUser, ExplorerAdvancedKey, "Start_Layout");

        batch.SetDword(RegistryHive.CurrentUser, ContentDeliveryKey, "SubscribedContent-353698Enabled", 1);
        batch.SetDword(RegistryHive.CurrentUser, ContentDeliveryKey, "SubscribedContent-353694Enabled", 1);
        batch.SetDword(RegistryHive.CurrentUser, ContentDeliveryKey, "SubscribedContent-353696Enabled", 1);

        batch.DeleteValue(RegistryHive.LocalMachine, MachineExplorerPolicyKey, "HideRecommendedSection");
        batch.DeleteValue(RegistryHive.LocalMachine, MachineExplorerPolicyKey, "NoRecentDocsHistory");
        return batch.ToResult();
    }
}
