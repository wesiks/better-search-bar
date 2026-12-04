using System.Runtime.Versioning;
using BetterSearchBar.Core;
using BetterSearchBar.UI;
using Spectre.Console;

namespace BetterSearchBar;

[SupportedOSPlatform("windows")]
public static class Program
{
    public static int Main(string[] args)
    {
        Console.OutputEncoding = System.Text.Encoding.UTF8;

        if (!OperatingSystem.IsWindows())
        {
            AnsiConsole.MarkupLine("[bold red]Ошибка:[/] Данная утилита предназначена только для операционных систем Windows (Windows 10 / 11).");
            return 1;
        }

        if (args.Length > 0)
        {
            return HandleCliArguments(args);
        }

        ConsoleUI.Run();
        return 0;
    }

    public static int HandleCliArguments(string[] args, IReadOnlyList<ITweak>? tweaks = null, Func<int>? restartSearch = null)
    {
        var activeTweaks = tweaks ?? TweaksRegistry.All;
        var doRestart = restartSearch ?? ProcessHelper.RestartSearchHost;
        var arg = args[0].ToLowerInvariant();

        switch (arg)
        {
            case "--clean-all" or "-c":
                if (HasUnexpectedExtraArgs(args, expectedCount: 1)) return 1;
                AnsiConsole.MarkupLine("[bold cyan]Применение всех твиков очистки поиска...[/]");
                var cleanResults = TweaksRegistry.ApplyAll(activeTweaks);
                int killed = doRestart();
                return PrintCliExecutionResults(cleanResults, $"Процесс поиска перезапущен ({killed} инстансов).");

            case "--restore" or "-r":
                if (HasUnexpectedExtraArgs(args, expectedCount: 1)) return 1;
                AnsiConsole.MarkupLine("[bold yellow]Восстановление стандартных настроек Windows...[/]");
                var restoreResults = TweaksRegistry.RevertAll(activeTweaks);
                int restoredKilled = doRestart();
                return PrintCliExecutionResults(restoreResults, $"Стандартные настройки восстановлены. Процесс поиска перезапущен ({restoredKilled} инстансов).");

            case "--apply" or "-a":
                return HandleTargetedAction(args, activeTweaks, apply: true, doRestart);

            case "--revert":
                return HandleTargetedAction(args, activeTweaks, apply: false, doRestart);

            case "--status" or "-s":
                if (HasUnexpectedExtraArgs(args, expectedCount: 1)) return 1;
                ConsoleUI.PrintHeadlessStatus(activeTweaks);
                return 0;

            case "--restart-search":
                if (HasUnexpectedExtraArgs(args, expectedCount: 1)) return 1;
                int k = doRestart();
                AnsiConsole.MarkupLine($"[bold green]✓ Процесс поиска Windows перезапущен ({k} инстансов).[/]");
                return 0;

            case "--help" or "-h" or "/?":
                PrintHelp();
                return 0;

            default:
                AnsiConsole.MarkupLine($"[bold red]Неизвестный аргумент:[/] {Markup.Escape(args[0])}\n");
                PrintHelp();
                return 1;
        }
    }

    private static int HandleTargetedAction(
        string[] args,
        IReadOnlyList<ITweak> activeTweaks,
        bool apply,
        Func<int> restartSearch)
    {
        if (args.Length < 2 || string.IsNullOrWhiteSpace(args[1]))
        {
            AnsiConsole.MarkupLine($"[bold red]Ошибка:[/] Укажите идентификаторы твиков через запятую после {Markup.Escape(args[0])}.");
            return 1;
        }

        if (HasUnexpectedExtraArgs(args, expectedCount: 2)) return 1;

        var requestedIds = args[1]
            .Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);

        var targets = new List<ITweak>();
        foreach (var id in requestedIds)
        {
            var tweak = activeTweaks.FirstOrDefault(t => string.Equals(t.Id, id, StringComparison.OrdinalIgnoreCase));
            if (tweak == null)
            {
                AnsiConsole.MarkupLine($"[bold red]Неизвестный ID твика:[/] {Markup.Escape(id)}");
                return 1;
            }
            if (!targets.Contains(tweak))
            {
                targets.Add(tweak);
            }
        }

        var results = apply ? TweaksRegistry.ApplyAll(targets) : TweaksRegistry.RevertAll(targets);
        int killed = restartSearch();
        var actionLabel = apply ? "Применены выбранные твики" : "Откачены выбранные твики";
        return PrintCliExecutionResults(results, $"{actionLabel}. Процесс поиска перезапущен ({killed} инстансов).");
    }

    private static bool HasUnexpectedExtraArgs(string[] args, int expectedCount)
    {
        if (args.Length <= expectedCount) return false;
        AnsiConsole.MarkupLine($"[bold red]Неожиданный аргумент:[/] {Markup.Escape(args[expectedCount])}\n");
        PrintHelp();
        return true;
    }

    private static int PrintCliExecutionResults(IReadOnlyList<TweakExecutionItem> results, string summary)
    {
        bool hasFatal = false;
        bool hasPartial = false;

        foreach (var item in results)
        {
            switch (item.Result.Status)
            {
                case TweakActionStatus.PartialSuccess:
                    hasPartial = true;
                    AnsiConsole.MarkupLine($"[yellow]! {Markup.Escape(item.Tweak.Id)}:[/] {Markup.Escape(item.Result.Message ?? "Применено частично.")}");
                    break;
                case TweakActionStatus.RequiresAdmin:
                    hasFatal = true;
                    AnsiConsole.MarkupLine($"[red]✗ {Markup.Escape(item.Tweak.Id)}:[/] {Markup.Escape(item.Result.Message ?? "Требуются права Администратора.")}");
                    break;
                case TweakActionStatus.Failed:
                    hasFatal = true;
                    AnsiConsole.MarkupLine($"[red]✗ {Markup.Escape(item.Tweak.Id)}:[/] {Markup.Escape(item.Result.Message ?? "Ошибка выполнения.")}");
                    break;
            }
        }

        if (hasFatal)
        {
            AnsiConsole.MarkupLine($"[bold yellow]! Выполнено с предупреждениями/ошибками. {Markup.Escape(summary)}[/]");
            return 1;
        }

        if (hasPartial)
        {
            AnsiConsole.MarkupLine($"[bold yellow]! Выполнено частично (для HKLM запустите от Администратора). {Markup.Escape(summary)}[/]");
            return 0;
        }

        AnsiConsole.MarkupLine($"[bold green]✓ {Markup.Escape(summary)}[/]");
        return 0;
    }

    private static void PrintHelp()
    {
        AnsiConsole.MarkupLine("[bold dodgerblue1]BetterSearchBar — CLI утилита для очистки поиска Windows[/]");
        AnsiConsole.MarkupLine("[grey]Автор:[/] [bold dodgerblue1]wesiks[/] [grey]•[/] [grey]Telegram:[/] [bold dodgerblue1]@wesiks[/] [grey](https://t.me/wesiks)[/]\n");
        AnsiConsole.MarkupLine("[bold]Использование:[/] [white]BetterSearchBar [[опции]][/]\n");
        AnsiConsole.MarkupLine("[bold]Опции без интерактивного режима:[/] ");
        AnsiConsole.MarkupLine("  [white]-c, --clean-all[/]        Отключить всю рекламу, промо-игры, тренды Bing и облачный поиск");
        AnsiConsole.MarkupLine("  [white]-r, --restore[/]          Восстановить стандартные настройки Windows");
        AnsiConsole.MarkupLine("  [white]-a, --apply <ids>[/]      Применить указанные твики (ID через запятую, см. --status)");
        AnsiConsole.MarkupLine("  [white]--revert <ids>[/]         Откатить указанные твики (ID через запятую)");
        AnsiConsole.MarkupLine("  [white]-s, --status[/]           Показать текущий статус всех компонентов поиска");
        AnsiConsole.MarkupLine("  [white]--restart-search[/]       Перезапустить процесс SearchHost для применения настроек");
        AnsiConsole.MarkupLine("  [white]-h, --help[/]             Показать эту справку\n");
        AnsiConsole.MarkupLine("[grey]При запуске без аргументов открывается интерактивное псевдографическое меню.[/]");
    }
}
