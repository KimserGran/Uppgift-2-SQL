using Spectre.Console;
using Color = Spectre.Console.Color;
using Rule = Spectre.Console.Rule;

public static class StartupAnimation
{
    public static void Run()
    {
        AnsiConsole.Clear();

        if (AnsiConsole.Profile.Width >= 72)
        {
            AnsiConsole.Write(
                new FigletText("FAILSAFE")
                    .Centered()
                    .Color(Color.Aqua)
            );
        }
        else
        {
            AnsiConsole.Write(
                new Markup("[#46d9ff bold]FAILSAFE[/]")
                    .Centered()
            );
        }

        AnsiConsole.Write(
            new Rule("[#46d9ff bold]WEATHER MONITOR[/]")
                .RuleStyle("#91a6bd")
        );

        AnsiConsole.WriteLine();

        AnsiConsole.MarkupLine(
            "[#91a6bd]Initializing FailSafe WeatherMonitor...[/]"
        );

        AnsiConsole.WriteLine();

        AnsiConsole.Progress()
            .AutoClear(false)
            .HideCompleted(false)
            .Columns(
                new TaskDescriptionColumn(),
                new ProgressBarColumn
                {
                    CompletedStyle = new Style(Color.Green),
                    FinishedStyle = new Style(Color.Green),
                    RemainingStyle = new Style(Color.Grey)
                },
                new PercentageColumn(),
                new SpinnerColumn()
            )
            .Start(ctx =>
            {
                var application = ctx.AddTask(
                    "[aqua]Initializing application[/]",
                    autoStart: false);

                var configuration = ctx.AddTask(
                    "[aqua]Loading configuration[/]",
                    autoStart: false);

                var entityFramework = ctx.AddTask(
                    "[aqua]Initializing Entity Framework[/]",
                    autoStart: false);

                var database = ctx.AddTask(
                    "[aqua]Preparing SQL Server[/]",
                    autoStart: false);

                var services = ctx.AddTask(
                    "[aqua]Loading weather services[/]",
                    autoStart: false);

                var dashboard = ctx.AddTask(
                    "[aqua]Preparing dashboard[/]",
                    autoStart: false);

                ProgressTask[] tasks =
                {
                    application,
                    configuration,
                    entityFramework,
                    database,
                    services,
                    dashboard
                };

                int frame = 0;

                while (tasks.Any(task => !task.IsFinished))
                {
                    for (int i = 0; i < tasks.Length; i++)
                    {
                        if (frame >= i * 12)
                        {
                            if (!tasks[i].IsStarted)
                            {
                                tasks[i].StartTask();
                            }

                            if (!tasks[i].IsFinished)
                            {
                                tasks[i].Increment(2);
                            }
                        }
                    }

                    frame++;

                    Thread.Sleep(40);
                }
            });

        AnsiConsole.WriteLine();

        AnsiConsole.Write(
            new Rule("[green bold]STARTUP COMPLETE[/]")
                .RuleStyle("green")
        );

        AnsiConsole.WriteLine();

        AnsiConsole.Write(
            new Markup(
                "[green]Awaiting SQL-Connection[/]"
            ).Centered()
        );

        Thread.Sleep(1000);

        AnsiConsole.Clear();
    }
}
