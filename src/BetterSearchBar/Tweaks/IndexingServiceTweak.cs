using System.Runtime.Versioning;
using BetterSearchBar.Core;

namespace BetterSearchBar.Tweaks;

[SupportedOSPlatform("windows")]
public class IndexingServiceTweak(IServiceController serviceController) : ITweak
{
    private const string ServiceName = "wsearch";

    public IndexingServiceTweak() : this(WindowsServiceController.Instance) { }

    public string Id => "indexing";
    public string Title => "Уведомление об индексировании (служба Windows Search)";
    public string Description => "Запускает службу поиска Windows, убирая предупреждение «Индексирование поиска отключено» и восстанавливая локальный поиск.";
    public bool RequiresElevation => true;

    public bool IsApplied() => serviceController.IsServiceRunning(ServiceName);

    public TweakResult Apply()
    {
        var configResult = serviceController.ConfigureStartMode(ServiceName, "delayed-auto");
        if (configResult.Status == ServiceCommandStatus.AccessDenied)
        {
            return TweakResult.NeedsAdmin("Для управления службой Windows Search требуются права Администратора.");
        }

        if (configResult.Status == ServiceCommandStatus.Failed)
        {
            return TweakResult.Fail($"Не удалось настроить службу {ServiceName} (код {configResult.ExitCode}).");
        }

        var startResult = serviceController.StartService(ServiceName, TimeSpan.FromSeconds(3));
        if (startResult.Status == ServiceCommandStatus.AccessDenied)
        {
            return TweakResult.NeedsAdmin("Для запуска службы Windows Search требуются права Администратора.");
        }

        if (startResult.Status == ServiceCommandStatus.Failed)
        {
            return TweakResult.Fail($"Не удалось запустить службу {ServiceName} (код {startResult.ExitCode}).");
        }

        return TweakResult.Ok();
    }

    public TweakResult Revert()
    {
        // Windows Search is enabled by default in Windows 10/11; restoring defaults should not disable it.
        return TweakResult.Ok();
    }
}
