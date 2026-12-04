using System.Runtime.Versioning;
using BetterSearchBar.Core;
using Microsoft.Win32;

namespace BetterSearchBar.Tweaks;

[SupportedOSPlatform("windows")]
public class TopAppsTweak(IRegistryProvider registry) : ITweak
{
    private const string SearchSettingsKey = @"Software\Microsoft\Windows\CurrentVersion\SearchSettings";
    private const string ExplorerAdvancedKey = @"Software\Microsoft\Windows\CurrentVersion\Explorer\Advanced";
    private const string UserExplorerPolicyKey = @"Software\Policies\Microsoft\Windows\Explorer";
    private const string MachineExplorerPolicyKey = @"SOFTWARE\Policies\Microsoft\Windows\Explorer";
    private const string JumplistDataKey = @"Software\Microsoft\Windows\CurrentVersion\Search\JumplistData";

    public TopAppsTweak() : this(WindowsRegistryProvider.Instance) { }

    public string Id => "topapps";
    public string Title => "Блок «Главные приложения» и история запусков";
    public string Description => "Убирает список часто используемых и недавних программ из меню поиска и отключает отслеживание их запуска.";
    public bool RequiresElevation => false;

    public bool IsApplied()
    {
        var deviceHistory = registry.GetDword(RegistryHive.CurrentUser, SearchSettingsKey, "IsDeviceSearchHistoryEnabled");
        var trackProgs = registry.GetDword(RegistryHive.CurrentUser, ExplorerAdvancedKey, "Start_TrackProgs");
        var userNoInstr = registry.GetDword(RegistryHive.CurrentUser, UserExplorerPolicyKey, "NoInstrumentation");
        var machineNoInstr = registry.GetDword(RegistryHive.LocalMachine, MachineExplorerPolicyKey, "NoInstrumentation");

        return deviceHistory == 0 && (trackProgs == 0 || userNoInstr == 1 || machineNoInstr == 1);
    }

    public TweakResult Apply()
    {
        var batch = new RegistryWriteBatch(registry);
        batch.SetDword(RegistryHive.CurrentUser, SearchSettingsKey, "IsDeviceSearchHistoryEnabled", 0);
        batch.SetDword(RegistryHive.CurrentUser, ExplorerAdvancedKey, "Start_TrackProgs", 0);
        batch.SetDword(RegistryHive.CurrentUser, UserExplorerPolicyKey, "NoInstrumentation", 1);
        batch.SetDword(RegistryHive.CurrentUser, UserExplorerPolicyKey, "ShowMostUsedApps", 0);
        batch.SetDword(RegistryHive.LocalMachine, MachineExplorerPolicyKey, "NoInstrumentation", 1);
        batch.SetDword(RegistryHive.LocalMachine, MachineExplorerPolicyKey, "ShowMostUsedApps", 0);
        batch.ClearSubKeyValues(RegistryHive.CurrentUser, JumplistDataKey);
        return batch.ToResult();
    }

    public TweakResult Revert()
    {
        var batch = new RegistryWriteBatch(registry);
        batch.SetDword(RegistryHive.CurrentUser, SearchSettingsKey, "IsDeviceSearchHistoryEnabled", 1);
        batch.SetDword(RegistryHive.CurrentUser, ExplorerAdvancedKey, "Start_TrackProgs", 1);
        batch.DeleteValue(RegistryHive.CurrentUser, UserExplorerPolicyKey, "NoInstrumentation");
        batch.DeleteValue(RegistryHive.CurrentUser, UserExplorerPolicyKey, "ShowMostUsedApps");
        batch.DeleteValue(RegistryHive.LocalMachine, MachineExplorerPolicyKey, "NoInstrumentation");
        batch.DeleteValue(RegistryHive.LocalMachine, MachineExplorerPolicyKey, "ShowMostUsedApps");
        return batch.ToResult();
    }
}
