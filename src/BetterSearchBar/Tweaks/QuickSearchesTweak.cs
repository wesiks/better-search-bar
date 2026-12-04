using System.Runtime.Versioning;
using BetterSearchBar.Core;
using Microsoft.Win32;

namespace BetterSearchBar.Tweaks;

[SupportedOSPlatform("windows")]
public class QuickSearchesTweak(IRegistryProvider registry) : ITweak
{
    private const string UserExplorerPolicyKey = @"Software\Policies\Microsoft\Windows\Explorer";
    private const string MachineExplorerPolicyKey = @"SOFTWARE\Policies\Microsoft\Windows\Explorer";
    private const string MachineSearchPolicyKey = @"SOFTWARE\Policies\Microsoft\Windows\Windows Search";

    public QuickSearchesTweak() : this(WindowsRegistryProvider.Instance) { }

    public string Id => "quicksearches";
    public string Title => "Блок «Запросы для быстрого поиска» (предложения)";
    public string Description => "Убирает список поисковых подсказок быстрых настроек и веб-предложений в окне поиска.";
    public bool RequiresElevation => false;

    public bool IsApplied()
    {
        var userSuggestions = registry.GetDword(RegistryHive.CurrentUser, UserExplorerPolicyKey, "DisableSearchBoxSuggestions");
        var machineSuggestions = registry.GetDword(RegistryHive.LocalMachine, MachineExplorerPolicyKey, "DisableSearchBoxSuggestions");

        return userSuggestions == 1 || machineSuggestions == 1;
    }

    public TweakResult Apply()
    {
        var batch = new RegistryWriteBatch(registry);
        batch.SetDword(RegistryHive.CurrentUser, UserExplorerPolicyKey, "DisableSearchBoxSuggestions", 1);
        batch.SetDword(RegistryHive.LocalMachine, MachineExplorerPolicyKey, "DisableSearchBoxSuggestions", 1);
        batch.SetDword(RegistryHive.LocalMachine, MachineSearchPolicyKey, "DoNotUseWebResults", 1);
        return batch.ToResult();
    }

    public TweakResult Revert()
    {
        var batch = new RegistryWriteBatch(registry);
        batch.DeleteValue(RegistryHive.CurrentUser, UserExplorerPolicyKey, "DisableSearchBoxSuggestions");
        batch.DeleteValue(RegistryHive.LocalMachine, MachineExplorerPolicyKey, "DisableSearchBoxSuggestions");
        batch.DeleteValue(RegistryHive.LocalMachine, MachineSearchPolicyKey, "DoNotUseWebResults");
        return batch.ToResult();
    }
}
