using System.Runtime.Versioning;
using BetterSearchBar.Core;
using Microsoft.Win32;

namespace BetterSearchBar.Tweaks;

[SupportedOSPlatform("windows")]
public class CloudSearchTweak(IRegistryProvider registry) : ITweak
{
    private const string MachineSearchPolicyKey = @"SOFTWARE\Policies\Microsoft\Windows\Windows Search";
    private const string CurrentUserSearchSettingsKey = @"Software\Microsoft\Windows\CurrentVersion\SearchSettings";

    public CloudSearchTweak() : this(WindowsRegistryProvider.Instance) { }

    public string Id => "cloud";
    public string Title => "Облачный поиск (Microsoft Account & AAD)";
    public string Description => "Отключает синхронизацию облачной истории поиска и интеграцию учетной записи Microsoft/Work в результатах поиска.";
    public bool RequiresElevation => false;

    public bool IsApplied()
    {
        var aad = registry.GetDword(RegistryHive.CurrentUser, CurrentUserSearchSettingsKey, "IsAADCloudSearchEnabled");
        var msa = registry.GetDword(RegistryHive.CurrentUser, CurrentUserSearchSettingsKey, "IsMSACloudSearchEnabled");
        var allowCloud = registry.GetDword(RegistryHive.LocalMachine, MachineSearchPolicyKey, "AllowCloudSearch");

        return (aad == 0 && msa == 0) || allowCloud == 0;
    }

    public TweakResult Apply()
    {
        var batch = new RegistryWriteBatch(registry);
        batch.SetDword(RegistryHive.CurrentUser, CurrentUserSearchSettingsKey, "IsAADCloudSearchEnabled", 0);
        batch.SetDword(RegistryHive.CurrentUser, CurrentUserSearchSettingsKey, "IsMSACloudSearchEnabled", 0);
        batch.SetDword(RegistryHive.LocalMachine, MachineSearchPolicyKey, "AllowCloudSearch", 0);
        return batch.ToResult();
    }

    public TweakResult Revert()
    {
        var batch = new RegistryWriteBatch(registry);
        batch.SetDword(RegistryHive.CurrentUser, CurrentUserSearchSettingsKey, "IsAADCloudSearchEnabled", 1);
        batch.SetDword(RegistryHive.CurrentUser, CurrentUserSearchSettingsKey, "IsMSACloudSearchEnabled", 1);
        batch.DeleteValue(RegistryHive.LocalMachine, MachineSearchPolicyKey, "AllowCloudSearch");
        return batch.ToResult();
    }
}
