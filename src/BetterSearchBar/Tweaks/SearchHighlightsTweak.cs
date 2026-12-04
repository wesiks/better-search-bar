using System.Runtime.Versioning;
using BetterSearchBar.Core;
using Microsoft.Win32;

namespace BetterSearchBar.Tweaks;

[SupportedOSPlatform("windows")]
public class SearchHighlightsTweak(IRegistryProvider registry) : ITweak
{
    private const string SearchSettingsKey = @"Software\Microsoft\Windows\CurrentVersion\SearchSettings";
    private const string WindowsSearchPolicyKey = @"SOFTWARE\Policies\Microsoft\Windows\Windows Search";

    public SearchHighlightsTweak() : this(WindowsRegistryProvider.Instance) { }

    public string Id => "highlights";
    public string Title => "Search Highlights («Изображение дня», дудлы Bing)";
    public string Description => "Убирает ежедневные картинки Bing, исторические факты, тренды и анимированные дудлы из строки и окна поиска.";
    public bool RequiresElevation => false;

    public bool IsApplied()
    {
        var dynamicBox = registry.GetDword(RegistryHive.CurrentUser, SearchSettingsKey, "IsDynamicSearchBoxEnabled");
        var policyDynamic = registry.GetDword(RegistryHive.LocalMachine, WindowsSearchPolicyKey, "EnableDynamicContentInWSB");

        return dynamicBox == 0 || policyDynamic == 0;
    }

    public TweakResult Apply()
    {
        var batch = new RegistryWriteBatch(registry);
        batch.SetDword(RegistryHive.CurrentUser, SearchSettingsKey, "IsDynamicSearchBoxEnabled", 0);
        batch.SetDword(RegistryHive.LocalMachine, WindowsSearchPolicyKey, "EnableDynamicContentInWSB", 0);
        return batch.ToResult();
    }

    public TweakResult Revert()
    {
        var batch = new RegistryWriteBatch(registry);
        batch.SetDword(RegistryHive.CurrentUser, SearchSettingsKey, "IsDynamicSearchBoxEnabled", 1);
        batch.DeleteValue(RegistryHive.LocalMachine, WindowsSearchPolicyKey, "EnableDynamicContentInWSB");
        return batch.ToResult();
    }
}
