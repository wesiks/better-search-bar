namespace BetterSearchBar.Core;

public enum TweakActionStatus
{
    Success,
    PartialSuccess,
    RequiresAdmin,
    Failed
}

public readonly record struct TweakResult(TweakActionStatus Status, string? Message = null)
{
    public static TweakResult Ok() => new(TweakActionStatus.Success);
    public static TweakResult Partial(string message) => new(TweakActionStatus.PartialSuccess, message);
    public static TweakResult NeedsAdmin(string message) => new(TweakActionStatus.RequiresAdmin, message);
    public static TweakResult Fail(string message) => new(TweakActionStatus.Failed, message);
}

public interface ITweak
{
    string Id { get; }
    string Title { get; }
    string Description { get; }
    bool RequiresElevation { get; }

    bool IsApplied();
    TweakResult Apply();
    TweakResult Revert();
}
