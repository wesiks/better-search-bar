using System.Runtime.Versioning;
using BetterSearchBar.Core;
using Microsoft.Win32;

namespace BetterSearchBar.Tweaks;

[SupportedOSPlatform("windows")]
public class BingSearchTweak(IRegistryProvider registry) : ITweak
{
    private const string CurrentUserSearchKey = @"Software\Microsoft\Windows\CurrentVersion\Search";
    private const string MachineSearchPolicyKey = @"SOFTWARE\Policies\Microsoft\Windows\Windows Search";

    public BingSearchTweak() : this(WindowsRegistryProvider.Instance) { }

    public string Id => "bing";
    public string Title => "Веб-поиск Bing в строке поиска";
    public string Description => "Отключает результаты поиска из интернета и Bing в меню поиска Windows. Поиск будет работать мгновенно и только по локальным файлам и программам.";
    public bool RequiresElevation => false;

    public bool IsApplied()
    {
        var bingEnabled = registry.GetDword(RegistryHive.CurrentUser, CurrentUserSearchKey, "BingSearchEnabled");
        var cortanaConsent = registry.GetDword(RegistryHive.CurrentUser, CurrentUserSearchKey, "CortanaConsent");
        var disableWebSearch = registry.GetDword(RegistryHive.LocalMachine, MachineSearchPolicyKey, "DisableWebSearch");

        return (bingEnabled == 0 && cortanaConsent == 0) || disableWebSearch == 1;
    }

    public TweakResult Apply()
    {
        var batch = new RegistryWriteBatch(registry);
        batch.SetDword(RegistryHive.CurrentUser, CurrentUserSearchKey, "BingSearchEnabled", 0);
        batch.SetDword(RegistryHive.CurrentUser, CurrentUserSearchKey, "CortanaConsent", 0);
        batch.SetDword(RegistryHive.LocalMachine, MachineSearchPolicyKey, "ConnectedSearchUseWeb", 0);
        batch.SetDword(RegistryHive.LocalMachine, MachineSearchPolicyKey, "DisableWebSearch", 1);
        return batch.ToResult();
    }

    public TweakResult Revert()
    {
        var batch = new RegistryWriteBatch(registry);
        batch.SetDword(RegistryHive.CurrentUser, CurrentUserSearchKey, "BingSearchEnabled", 1);
        batch.SetDword(RegistryHive.CurrentUser, CurrentUserSearchKey, "CortanaConsent", 1);
        batch.DeleteValue(RegistryHive.LocalMachine, MachineSearchPolicyKey, "ConnectedSearchUseWeb");
        batch.DeleteValue(RegistryHive.LocalMachine, MachineSearchPolicyKey, "DisableWebSearch");
        return batch.ToResult();
    }
}
