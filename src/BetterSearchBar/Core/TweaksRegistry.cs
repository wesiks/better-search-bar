using System.Runtime.Versioning;
using BetterSearchBar.Tweaks;

namespace BetterSearchBar.Core;

public readonly record struct TweakExecutionItem(ITweak Tweak, TweakResult Result);

[SupportedOSPlatform("windows")]
public static class TweaksRegistry
{
    private static readonly List<ITweak> _tweaks = CreateDefaultTweaks();

    public static IReadOnlyList<ITweak> All => _tweaks;

    public static List<ITweak> CreateDefaultTweaks(
        IRegistryProvider? registry = null,
        IServiceController? serviceController = null)
    {
        var reg = registry ?? WindowsRegistryProvider.Instance;
        var svc = serviceController ?? WindowsServiceController.Instance;

        return
        [
            new AdsTweak(reg),
            new SearchHighlightsTweak(reg),
            new BingSearchTweak(reg),
            new CloudSearchTweak(reg),
            new TopAppsTweak(reg),
            new QuickSearchesTweak(reg),
            new RecommendationsTweak(reg),
            new IndexingServiceTweak(svc)
        ];
    }

    public static ITweak? GetById(string id) =>
        _tweaks.FirstOrDefault(t => string.Equals(t.Id, id, StringComparison.OrdinalIgnoreCase));

    public static IReadOnlyList<TweakExecutionItem> ApplyAll() =>
        ApplyAll(_tweaks);

    public static IReadOnlyList<TweakExecutionItem> ApplyAll(IEnumerable<ITweak> tweaks) =>
        tweaks.Select(t => new TweakExecutionItem(t, t.Apply())).ToList();

    public static IReadOnlyList<TweakExecutionItem> RevertAll() =>
        RevertAll(_tweaks);

    public static IReadOnlyList<TweakExecutionItem> RevertAll(IEnumerable<ITweak> tweaks) =>
        tweaks.Select(t => new TweakExecutionItem(t, t.Revert())).ToList();

    public static IReadOnlyList<TweakExecutionItem> ApplySelected(IEnumerable<ITweak> selected) =>
        ApplySelected(_tweaks, selected);

    public static IReadOnlyList<TweakExecutionItem> ApplySelected(
        IEnumerable<ITweak> allTweaks,
        IEnumerable<ITweak> selected)
    {
        var ordered = allTweaks.ToList();
        var selectedIds = new HashSet<string>(selected.Select(t => t.Id), StringComparer.OrdinalIgnoreCase);

        // Snapshot current state before mutating so unselected tweaks are only reverted if previously active.
        var previouslyApplied = ordered
            .Where(t => t.IsApplied())
            .Select(t => t.Id)
            .ToHashSet(StringComparer.OrdinalIgnoreCase);

        var results = new List<TweakExecutionItem>();

        foreach (var tweak in ordered)
        {
            if (!selectedIds.Contains(tweak.Id) && previouslyApplied.Contains(tweak.Id))
            {
                results.Add(new TweakExecutionItem(tweak, tweak.Revert()));
            }
        }

        foreach (var tweak in ordered)
        {
            if (selectedIds.Contains(tweak.Id))
            {
                results.Add(new TweakExecutionItem(tweak, tweak.Apply()));
            }
        }

        return results;
    }
}
