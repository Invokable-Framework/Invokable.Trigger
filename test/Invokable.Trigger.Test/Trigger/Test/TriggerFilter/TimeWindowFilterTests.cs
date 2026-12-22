using Invokable.TriggerFilter;
using Invokable.Trigger;
using System;
using System.Threading.Tasks;

namespace Invokable.Trigger.Test.TriggerFilter;

public class TimeWindowFilterTests
{
    private static readonly DateTimeOffset Base = new(2026, 12, 21, 9, 0, 0, TimeSpan.Zero); // 09:00 UTC

    [Test]
    public async Task Passes_within_the_window()
    {
        var timeProvider = new TestTimeProvider { Now = Base.AddMinutes(90) }; // 10:30 UTC
        var filter = new TimeWindowFilter(new TimeWindowOptions(new TimeOnly(10, 0), new TimeOnly(12, 0)), timeProvider);

        Assert.That(await filter.ShouldExecuteAsync(new TriggerContext(null!, null)), Is.True);
    }

    [Test]
    public async Task Passes_at_the_start_boundary()
    {
        var timeProvider = new TestTimeProvider { Now = Base.AddHours(1) }; // 10:00 UTC — start inclusive
        var filter = new TimeWindowFilter(new TimeWindowOptions(new TimeOnly(10, 0), new TimeOnly(12, 0)), timeProvider);

        Assert.That(await filter.ShouldExecuteAsync(new TriggerContext(null!, null)), Is.True);
    }

    [Test]
    public async Task Vetoes_at_the_end_boundary()
    {
        var timeProvider = new TestTimeProvider { Now = Base.AddHours(3) }; // 12:00 UTC — end exclusive
        var filter = new TimeWindowFilter(new TimeWindowOptions(new TimeOnly(10, 0), new TimeOnly(12, 0)), timeProvider);

        Assert.That(await filter.ShouldExecuteAsync(new TriggerContext(null!, null)), Is.False);
    }

    [Test]
    public async Task Vetoes_outside_the_window()
    {
        var before = new TestTimeProvider { Now = Base.AddMinutes(59) }; // 09:59 UTC
        var after = new TestTimeProvider { Now = Base.AddHours(3).AddMinutes(1) }; // 12:01 UTC
        var beforeFilter = new TimeWindowFilter(new TimeWindowOptions(new TimeOnly(10, 0), new TimeOnly(12, 0)), before);
        var afterFilter = new TimeWindowFilter(new TimeWindowOptions(new TimeOnly(10, 0), new TimeOnly(12, 0)), after);

        Assert.That(await beforeFilter.ShouldExecuteAsync(new TriggerContext(null!, null)), Is.False);
        Assert.That(await afterFilter.ShouldExecuteAsync(new TriggerContext(null!, null)), Is.False);
    }

    [Test]
    public async Task Supports_a_window_crossing_midnight()
    {
        var lateEvening = new TestTimeProvider { Now = Base.AddHours(14) }; // 23:00 UTC
        var earlyMorning = new TestTimeProvider { Now = Base.AddHours(-6) }; // 03:00 UTC
        var midday = new TestTimeProvider { Now = Base.AddHours(3) }; // 12:00 UTC
        var nightFilter = new TimeWindowFilter(new TimeWindowOptions(new TimeOnly(22, 0), new TimeOnly(6, 0)), lateEvening);
        var morningFilter = new TimeWindowFilter(new TimeWindowOptions(new TimeOnly(22, 0), new TimeOnly(6, 0)), earlyMorning);
        var dayFilter = new TimeWindowFilter(new TimeWindowOptions(new TimeOnly(22, 0), new TimeOnly(6, 0)), midday);

        Assert.That(await nightFilter.ShouldExecuteAsync(new TriggerContext(null!, null)), Is.True);
        Assert.That(await morningFilter.ShouldExecuteAsync(new TriggerContext(null!, null)), Is.True);
        Assert.That(await dayFilter.ShouldExecuteAsync(new TriggerContext(null!, null)), Is.False);
    }

    [Test]
    public async Task An_empty_window_vetoes_always()
    {
        var timeProvider = new TestTimeProvider { Now = Base.AddHours(1) }; // 10:00 UTC
        var filter = new TimeWindowFilter(new TimeWindowOptions(new TimeOnly(10, 0), new TimeOnly(10, 0)), timeProvider);

        Assert.That(await filter.ShouldExecuteAsync(new TriggerContext(null!, null)), Is.False);
    }
}
