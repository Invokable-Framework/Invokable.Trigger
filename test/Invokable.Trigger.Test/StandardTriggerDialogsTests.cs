using Invokable.Service;
using Invokable.Trigger.Configuration;
using Invokable.Filter;
using Invokable.Trigger.Dialogs;
using Invokable.Trigger.Service;
using Invokable.WebService.UI.Catalog;
using Invokable.WebService.UI.Descriptors;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using System;
using System.Linq;
using System.Text.Json;
using System.Text.Json.Nodes;
using System.Threading.Tasks;

namespace Invokable.Trigger.Test;

public class StandardTriggerDialogsTests
{
    private static readonly DateTimeOffset Base = new(2026, 12, 21, 9, 0, 0, TimeSpan.Zero); // 09:00 UTC

    [Test]
    public async Task The_interval_dialog_round_trips_through_the_factory()
    {
        var timeProvider = new TestTimeProvider();
        using var provider = new ServiceCollection()
            .AddSingleton<TimeProvider>(timeProvider)
            .BuildServiceProvider();

        var dialog = new IntervalTriggerDialog();
        var submission = dialog.SubmitEntry("triggers[0]", new JsonObject { ["interval"] = "00:10:00" });

        Assert.That(submission.ConfigJson, Is.EqualTo("""{"interval":"00:10:00"}"""));

        var definition = new TriggerDefinition(typeof(IntervalTrigger).FullName!, typeof(IntervalOptions).FullName!, submission.ConfigJson, Array.Empty<TriggerFilterDefinition>());
        var trigger = (IntervalTrigger)TriggerFactory.CreateTrigger(provider, definition);
        var context = new TriggerContext(null!, null);

        Assert.That(await trigger.ShouldTriggerAsync(context), Is.True);   // the first evaluation fires
        timeProvider.Now = timeProvider.Now.AddMinutes(5);
        Assert.That(await trigger.ShouldTriggerAsync(context), Is.False);  // within the configured ten minutes
        timeProvider.Now = timeProvider.Now.AddMinutes(5);
        Assert.That(await trigger.ShouldTriggerAsync(context), Is.True);   // after the interval
    }

    [Test]
    public void The_interval_dialog_rejects_a_non_positive_interval()
    {
        var dialog = new IntervalTriggerDialog();

        var submission = dialog.SubmitEntry("triggers[0]", new JsonObject { ["interval"] = "00:00:00" });

        Assert.That(submission.ConfigJson, Is.Null);
        Assert.That(submission.FieldErrors!["triggers[0].interval"], Does.Contain("positive"));
    }

    [Test]
    public async Task The_daily_dialog_round_trips_through_the_factory()
    {
        var timeProvider = new TestTimeProvider { Now = Base };
        using var provider = new ServiceCollection()
            .AddSingleton<TimeProvider>(timeProvider)
            .BuildServiceProvider();

        var dialog = new DailyTriggerDialog();
        var submission = dialog.SubmitEntry("triggers[0]", new JsonObject { ["timeOfDay"] = "22:00:00" });

        var definition = new TriggerDefinition(typeof(DailyTrigger).FullName!, typeof(DailyOptions).FullName!, submission.ConfigJson, Array.Empty<TriggerFilterDefinition>());
        var trigger = (DailyTrigger)TriggerFactory.CreateTrigger(provider, definition);

        Assert.That(trigger.NextOccurrence, Is.EqualTo(new DateTime(2026, 12, 21, 22, 0, 0)));
        Assert.That(dialog.Describe(new DailyOptions(new TimeOnly(22, 0))), Is.EqualTo("Daily — 22:00 UTC"));
    }

    [Test]
    public async Task The_time_window_dialog_round_trips_through_the_factory()
    {
        var timeProvider = new TestTimeProvider { Now = Base.AddMinutes(90) }; // 10:30 UTC — within the window
        using var provider = new ServiceCollection()
            .AddSingleton<TimeProvider>(timeProvider)
            .BuildServiceProvider();

        var dialog = new TimeWindowFilterDialog();
        var submission = dialog.SubmitEntry("triggers[0].filters[0]", new JsonObject { ["start"] = "08:00:00", ["end"] = "18:00:00" });

        var definition = new TriggerFilterDefinition(typeof(TimeWindowFilter).FullName!, typeof(TimeWindowOptions).FullName!, submission.ConfigJson);
        var filter = (TimeWindowFilter)TriggerFactory.CreateFilter(provider, definition);

        Assert.That(await filter.ShouldExecuteAsync(new TriggerContext(null!, null)), Is.True);
        timeProvider.Now = Base.AddHours(10); // 19:00 UTC — outside the window
        Assert.That(await filter.ShouldExecuteAsync(new TriggerContext(null!, null)), Is.False);
        Assert.That(dialog.Describe(new TimeWindowOptions(new TimeOnly(8, 0), new TimeOnly(18, 0))), Is.EqualTo("Time window — 08:00–18:00 UTC"));
    }

    [Test]
    public void The_dialogs_declare_their_types_and_defaults()
    {
        var interval = new IntervalTriggerDialog();
        Assert.That(interval.TriggerType, Is.EqualTo(typeof(IntervalTrigger)));
        Assert.That(interval.OptionsType, Is.EqualTo(typeof(IntervalOptions)));
        Assert.That(((IntervalOptions)interval.CreateDefault()).Interval, Is.EqualTo(TimeSpan.FromMinutes(5)));

        var daily = new DailyTriggerDialog();
        Assert.That(daily.TriggerType, Is.EqualTo(typeof(DailyTrigger)));
        Assert.That(((DailyOptions)daily.CreateDefault()).TimeOfDay, Is.EqualTo(new TimeOnly(6, 0)));

        var window = new TimeWindowFilterDialog();
        Assert.That(window.FilterType, Is.EqualTo(typeof(TimeWindowFilter)));
        Assert.That(((TimeWindowOptions)window.CreateDefault()).Start, Is.EqualTo(new TimeOnly(8, 0)));
    }

    [Test]
    public async Task The_triggers_dialog_renders_the_standard_dialog_fields()
    {
        var hostBuilder = Host.CreateApplicationBuilder();
        hostBuilder.Services.AddInvokable(configure =>
        {
            configure.ConfigureJobs(jobs => jobs
                .Add((Func<Task>)(() => Task.CompletedTask))
                .Id("test-job")
                .Trigger(scope => scope.Interval(TimeSpan.FromMinutes(5))));
            configure.AddTriggers();
            configure.AddStandardTriggerDialogs();
        });
        hostBuilder.Services.AddSingleton<IDialogInvoker, DialogInvoker>();

        using var host = hostBuilder.Build();
        var invoker = host.Services.GetRequiredService<IDialogInvoker>();
        var open = await invoker.OpenAsync(typeof(TriggersDialog).FullName!, "test-job", host.Services);

        Assert.That(open, Is.Not.Null);
        var section = open!.Schema.Sections[0];
        Assert.That(section.Title, Is.EqualTo("Interval — 00:05:00"));
        Assert.That(section.Fields[0].Key, Is.EqualTo("triggers[0].interval"));
        Assert.That(section.Fields[0].Kind, Is.EqualTo(FieldKind.Duration));

        var addSection = open.Schema.Sections[^1];
        var picker = addSection.Fields.Single(field => field.Key == "addType");
        Assert.That(picker.Kind, Is.EqualTo(FieldKind.Select));
        Assert.That(picker.Options!.Select(option => option.Label), Is.EqualTo(new[]
        {
            "Interval", "Daily", "Weekly", "At", "After", "On failure", "File watcher", "Event", "After job"
        }));
    }
}
