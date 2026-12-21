using Invokable.Trigger;
using Invokable.Trigger.Configuration;
using Microsoft.Extensions.DependencyInjection;
using System;
using System.Threading.Tasks;

namespace Invokable.Trigger.Test;

public class JobTriggerBuilderExtensionsTests
{
    private static readonly DateTimeOffset Base = new(2026, 12, 21, 9, 0, 0, TimeSpan.Zero); // 09:00 UTC

    [Test]
    public async Task Interval_declares_the_trigger_and_round_trips_through_the_factory()
    {
        var timeProvider = new TestTimeProvider();
        using var provider = new ServiceCollection()
            .AddSingleton<TimeProvider>(timeProvider)
            .BuildServiceProvider();

        var triggers = new JobTriggersBuilder();
        triggers.Trigger(scope => scope.Interval(TimeSpan.FromHours(1)));
        var definition = triggers.Build()[0];

        Assert.That(definition.TriggerType, Is.EqualTo(typeof(IntervalTrigger).FullName));
        Assert.That(definition.OptionsType, Is.EqualTo(typeof(IntervalOptions).FullName));

        var trigger = TriggerFactory.CreateTrigger(provider, definition);
        var context = new TriggerContext(null!, null);

        Assert.That(await trigger.ShouldTriggerAsync(context), Is.True);   // the first evaluation fires
        timeProvider.Now = timeProvider.Now.AddMinutes(30);
        Assert.That(await trigger.ShouldTriggerAsync(context), Is.False);  // within the serialized interval
        timeProvider.Now = timeProvider.Now.AddMinutes(30);
        Assert.That(await trigger.ShouldTriggerAsync(context), Is.True);   // after the hour
    }

    [Test]
    public async Task Interval_creates_a_working_trigger_without_a_registered_time_provider()
    {
        using var provider = new ServiceCollection().BuildServiceProvider();

        var triggers = new JobTriggersBuilder();
        triggers.Trigger(scope => scope.Interval(TimeSpan.FromHours(1)));
        var trigger = TriggerFactory.CreateTrigger(provider, triggers.Build()[0]);

        Assert.That(await trigger.ShouldTriggerAsync(new TriggerContext(null!, null)), Is.True);
    }

    [Test]
    public async Task Daily_declares_the_trigger_and_round_trips_through_the_factory()
    {
        var timeProvider = new TestTimeProvider { Now = Base };
        using var provider = new ServiceCollection()
            .AddSingleton<TimeProvider>(timeProvider)
            .BuildServiceProvider();

        var triggers = new JobTriggersBuilder();
        triggers.Trigger(scope => scope.Daily("10:00"));
        var definition = triggers.Build()[0];

        Assert.That(definition.TriggerType, Is.EqualTo(typeof(DailyTrigger).FullName));

        var trigger = (DailyTrigger)TriggerFactory.CreateTrigger(provider, definition);

        Assert.That(trigger.NextOccurrence, Is.EqualTo(new DateTime(2026, 12, 21, 10, 0, 0)));
    }

    [Test]
    public void Daily_rejects_an_invalid_time()
    {
        var triggers = new JobTriggersBuilder();

        Assert.That(() => triggers.Trigger(scope => scope.Daily("25:99")), Throws.TypeOf<ArgumentException>());
    }

    [Test]
    public async Task TimeWindowFilter_declares_the_filter_and_round_trips_through_the_factory()
    {
        var timeProvider = new TestTimeProvider { Now = Base.AddMinutes(90) }; // 10:30 UTC — within the window
        using var provider = new ServiceCollection()
            .AddSingleton<TimeProvider>(timeProvider)
            .BuildServiceProvider();

        var triggers = new JobTriggersBuilder();
        triggers.Trigger(scope => scope.Interval(TimeSpan.FromHours(1)).TimeWindowFilter("10:00", "12:00"));
        var definition = triggers.Build()[0];

        Assert.That(definition.Filters, Has.Count.EqualTo(1));
        Assert.That(definition.Filters[0].FilterType, Is.EqualTo(typeof(TimeWindowFilter).FullName));

        var filter = TriggerFactory.CreateFilter(provider, definition.Filters[0]);
        var context = new TriggerContext(null!, null);

        Assert.That(await filter.ShouldExecuteAsync(context), Is.True);
        timeProvider.Now = Base.AddHours(4); // 13:00 UTC — outside the serialized window
        Assert.That(await filter.ShouldExecuteAsync(context), Is.False);
    }

    [Test]
    public void TimeWindowFilter_rejects_invalid_times()
    {
        var triggers = new JobTriggersBuilder();

        Assert.That(() => triggers.Trigger(scope => scope.TimeWindowFilter("abc", "12:00")), Throws.TypeOf<ArgumentException>());
        Assert.That(() => triggers.Trigger(scope => scope.TimeWindowFilter("10:00", "")), Throws.TypeOf<ArgumentException>());
    }
}
