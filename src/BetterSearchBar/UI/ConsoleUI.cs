using System.Diagnostics;
using System.Runtime.Versioning;
using System.Security.Principal;
using BetterSearchBar.Core;
using Spectre.Console;

namespace BetterSearchBar.UI;

[SupportedOSPlatform("windows")]
public static class ConsoleUI
{
    private const string ActionCustom = "Настроить очистку (выбрать компоненты вручную)";
    private const string ActionCleanAll = "Быстрая очистка (отключить весь мусор и рекламу)";
    private const string ActionRestore = "Восстановить стандартные настройки Windows";
    private const string ActionRestart = "Перезапустить процесс поиска (SearchHost)";
    private const string ActionElevate = "Перезапустить утилиту с правами Администратора";
    private const string ActionExit = "Выход";

    public static void Run()
    {
        if (Console.IsInputRedirected)
        {
            PrintHeadlessStatus();
            return;
        }

        while (true)
        {
            AnsiConsole.Clear();
            RenderHeader();
            RenderStatusTable(TweaksRegistry.All);

            var isElevated = IsAdministrator();
            var choices = new List<string>
            {
                ActionCustom,
                ActionCleanAll,
                ActionRestore,
                ActionRestart,
            };

            if (!isElevated)
            {
                choices.Add(ActionElevate);
            }

            choices.Add(ActionExit);

            var selection = AnsiConsole.Prompt(
                new SelectionPrompt<string>()
                    .Title("\n[bold cyan]Выберите действие (стрелки ↑/↓ и Enter):[/]")
                    .PageSize(10)
                    .HighlightStyle(new Style(foreground: Color.Cyan1, decoration: Decoration.Bold))
                    .AddChoices(choices));

            switch (selection)
            {
                case ActionExit:
                    AnsiConsole.MarkupLine("[grey]Завершение работы BetterSearchBar. До свидания![/]");
                    return;
                case ActionCustom:
                    HandleCustomSelection();
                    break;
                case ActionCleanAll:
                    HandleApplyAll();
                    break;
                case ActionRestore:
                    HandleRevertAll();
                    break;
                case ActionRestart:
                    HandleRestartSearch();
                    break;
                case ActionElevate:
                    RelaunchAsAdmin();
                    return;
            }
        }
    }

    public static void RenderHeader()
    {
        var rule = new Rule("[bold dodgerblue1]BetterSearchBar — Очистка поиска Windows[/]")
        {
            Style = Style.Parse("dodgerblue1")
        };
        rule.Centered();
        AnsiConsole.Write(rule);

        var isElevated = IsAdministrator();
        var adminBadge = isElevated
            ? "[bold green] Администратор [/]"
            : "[bold yellow] Обычный пользователь (для системных политик HKLM и службы поиска нужен запуск от Администратора) [/]";

        AnsiConsole.MarkupLine("[grey]Разработчик:[/] [bold dodgerblue1]wesiks[/] [grey]•[/] [grey]Telegram:[/] [bold dodgerblue1]@wesiks[/] [grey](https://t.me/wesiks)[/]");
        AnsiConsole.MarkupLine($"[grey]Режим прав:[/] {adminBadge}");
        AnsiConsole.MarkupLine($"[grey]Система:[/] [white]{Environment.OSVersion}[/]\n");
    }

    public static void RenderStatusTable(IReadOnlyList<ITweak>? tweaks = null)
    {
        var list = tweaks ?? TweaksRegistry.All;
        var table = new Table()
            .Border(TableBorder.Rounded)
            .BorderColor(Color.Grey37)
            .Title("[bold white]Текущее состояние компонентов поиска[/]");

        table.AddColumn(new TableColumn("[grey]#[/]").Centered());
        table.AddColumn(new TableColumn("[grey]ID[/]"));
        table.AddColumn(new TableColumn("[bold]Компонент[/]"));
        table.AddColumn(new TableColumn("[bold]Статус[/]").Centered());
        table.AddColumn(new TableColumn("[grey]Описание[/]"));

        int index = 1;
        foreach (var tweak in list)
        {
            bool applied = tweak.IsApplied();
            string status = applied
                ? "[bold green]✓ Чисто (отключено)[/]"
                : "[bold red]✗ Мусор активен[/]";

            table.AddRow(
                $"[grey]{index++}[/]",
                $"[cyan]{Markup.Escape(tweak.Id)}[/]",
                $"[bold]{Markup.Escape(tweak.Title)}[/]",
                status,
                $"[grey]{Markup.Escape(tweak.Description)}[/]");
        }

        AnsiConsole.Write(table);
    }

    private static void HandleCustomSelection()
    {
        AnsiConsole.Clear();
        RenderHeader();

        var prompt = new MultiSelectionPrompt<ITweak>()
            .Title("[bold yellow]Отметьте компоненты, которые нужно ОТКЛЮЧИТЬ (очистить):[/]\n" +
                   "[grey](Используйте [bold white]Пробел[/] для выбора/снятия отметки, [bold white]Enter[/] для подтверждения)[/]\n")
            .Required(false)
            .PageSize(10)
            .UseConverter(t => t.RequiresElevation ? $"{t.Title} [grey](требует прав Админа)[/]" : t.Title)
            .HighlightStyle(new Style(foreground: Color.Cyan1, decoration: Decoration.Bold));

        foreach (var tweak in TweaksRegistry.All)
        {
            var choice = prompt.AddChoice(tweak);
            if (tweak.IsApplied())
            {
                choice.Select();
            }
        }

        var selectedTweaks = AnsiConsole.Prompt(prompt);

        IReadOnlyList<TweakExecutionItem> results = [];
        AnsiConsole.Status()
            .Spinner(Spinner.Known.Dots)
            .Start("[bold cyan]Применение выбранных настроек...[/]", ctx =>
            {
                results = TweaksRegistry.ApplySelected(selectedTweaks);
                Thread.Sleep(250);
                ctx.Status("[bold cyan]Перезапуск процесса поиска Windows...[/]");
                ProcessHelper.RestartSearchHost();
                Thread.Sleep(250);
            });

        RenderExecutionFeedback(results, "Выбранные настройки применены!");
        PressAnyKeyToContinue();
    }

    private static void HandleApplyAll()
    {
        IReadOnlyList<TweakExecutionItem> results = [];
        AnsiConsole.Status()
            .Spinner(Spinner.Known.Dots)
            .Start("[bold cyan]Отключение всех видов рекламы, Bing и мусора в поиске...[/]", ctx =>
            {
                results = TweaksRegistry.ApplyAll();
                Thread.Sleep(250);
                ctx.Status("[bold cyan]Перезапуск процесса поиска Windows...[/]");
                ProcessHelper.RestartSearchHost();
                Thread.Sleep(250);
            });

        RenderExecutionFeedback(
            results,
            "Все компоненты успешно очищены!\n[grey]Реклама, баннеры, тренды Bing и облачный поиск отключены.[/]");
        PressAnyKeyToContinue();
    }

    private static void HandleRevertAll()
    {
        bool confirm = AnsiConsole.Confirm("[bold red]Вы уверены, что хотите вернуть стандартные настройки Windows (включить рекламу и Bing)?[/]", defaultValue: false);
        if (!confirm) return;

        IReadOnlyList<TweakExecutionItem> results = [];
        AnsiConsole.Status()
            .Spinner(Spinner.Known.Dots)
            .Start("[bold cyan]Восстановление стандартных настроек Windows...[/]", ctx =>
            {
                results = TweaksRegistry.RevertAll();
                Thread.Sleep(250);
                ctx.Status("[bold cyan]Перезапуск процесса поиска Windows...[/]");
                ProcessHelper.RestartSearchHost();
                Thread.Sleep(250);
            });

        RenderExecutionFeedback(results, "Стандартные настройки Windows восстановлены.");
        PressAnyKeyToContinue();
    }

    private static void RenderExecutionFeedback(IReadOnlyList<TweakExecutionItem> results, string fullSuccessMessage)
    {
        var issues = results.Where(r => r.Result.Status != TweakActionStatus.Success).ToList();

        if (issues.Count == 0)
        {
            var panel = new Panel($"[bold green]{fullSuccessMessage}[/]")
            {
                Border = BoxBorder.Rounded,
                BorderStyle = new Style(Color.Green)
            };
            AnsiConsole.Write(panel);
            return;
        }

        AnsiConsole.WriteLine();
        foreach (var issue in issues)
        {
            var color = issue.Result.Status == TweakActionStatus.PartialSuccess ? "yellow" : "red";
            var icon = issue.Result.Status == TweakActionStatus.PartialSuccess ? "!" : "✗";
            AnsiConsole.MarkupLine($"[{color}]{icon} {Markup.Escape(issue.Tweak.Title)}:[/] {Markup.Escape(issue.Result.Message ?? string.Empty)}");
        }

        AnsiConsole.MarkupLine("\n[bold yellow]Операция завершена с ограничениями. Запустите от имени Администратора для полного применения.[/]");
    }

    private static void HandleRestartSearch()
    {
        int killed = 0;
        AnsiConsole.Status()
            .Spinner(Spinner.Known.Dots)
            .Start("[bold cyan]Перезапуск фоновых процессов поиска...[/]", _ =>
            {
                killed = ProcessHelper.RestartSearchHost();
                Thread.Sleep(300);
            });

        AnsiConsole.MarkupLine($"[bold green]✓ Процессы поиска обновлены (перезапущено процессов: {killed}).[/]");
        AnsiConsole.MarkupLine("[grey]Нажмите Win + S или откройте поиск на панели задач, чтобы увидеть изменения.[/]");
        PressAnyKeyToContinue();
    }

    public static void PrintHeadlessStatus(IReadOnlyList<ITweak>? tweaks = null)
    {
        RenderHeader();
        RenderStatusTable(tweaks);
    }

    private static void PressAnyKeyToContinue()
    {
        if (Console.IsInputRedirected) return;
        AnsiConsole.Markup("\n[grey]Нажмите любую клавишу для возврата в меню...[/]");
        try
        {
            Console.ReadKey(intercept: true);
        }
        catch
        {
        }
    }

    private static bool IsAdministrator()
    {
        try
        {
            using var identity = WindowsIdentity.GetCurrent();
            var principal = new WindowsPrincipal(identity);
            return principal.IsInRole(WindowsBuiltInRole.Administrator);
        }
        catch
        {
            return false;
        }
    }

    private static void RelaunchAsAdmin()
    {
        try
        {
            var processInfo = new ProcessStartInfo
            {
                FileName = Environment.ProcessPath ?? Process.GetCurrentProcess().MainModule?.FileName ?? "dotnet",
                UseShellExecute = true,
                Verb = "runas"
            };

            Process.Start(processInfo);
        }
        catch (Exception ex)
        {
            AnsiConsole.MarkupLine($"[red]Не удалось перезапустить с повышенными привилегиями: {Markup.Escape(ex.Message)}[/]");
            PressAnyKeyToContinue();
        }
    }
}
