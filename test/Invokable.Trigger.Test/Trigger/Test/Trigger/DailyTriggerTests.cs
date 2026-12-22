using Invokable.Trigger;
using System;
using System.Threading.Tasks;

namespace Invokable.Trigger.Test.Trigger;

public class DailyTriggerTests
{
    private static readonly DateTimeOffset Base = new(2026, 12, 21, 9, 0, 0, TimeSpan.Zero); // Montag, 09:00 UTC

    [Test]
    public async Task The_next_occurrence_is_today_when_the_time_is_ahead()
    {
        var timeProvider = new TestTimeProvider { Now = Base };
        var trigger = new DailyTrigger(new DailyOptions(new TimeOnly(10, 0)), timeProvider);

        Assert.That(trigger.NextOccurrence, Is.EqualTo(new DateTime(2026, 12, 21, 10, 0, 0)));
    }

    [Test]
    public async Task The_next_occurrence_is_tomorrow_when_the_time_has_passed()
    {
        var timeProvider = new TestTimeProvider { Now = Base };
        var trigger = new DailyTrigger(new DailyOptions(new TimeOnly(8, 0)), timeProvider);

        Assert.That(trigger.NextOccurrence, Is.EqualTo(new DateTime(2026, 12, 22, 8, 0, 0)));
    }

    [Test]
    public async Task It_does_not_fire_before_the_occurrence()
    {
        var timeProvider = new TestTimeProvider { Now = Base };
        var trigger = new DailyTrigger(new DailyOptions(new TimeOnly(10, 0)), timeProvider);
        var context = new TriggerContext(null!, null);

        timeProvider.Now = timeProvider.Now.AddMinutes(30);

        Assert.That(await trigger.ShouldTriggerAsync(context), Is.False);
        Assert.That(trigger.NextOccurrence, Is.EqualTo(new DateTime(2026, 12, 21, 10, 0, 0)));
    }

    [Test]
    public async Task It_fires_at_the_occurrence_and_rolls_to_the_next_day()
    {
        var timeProvider = new TestTimeProvider { Now = Base };
        var trigger = new DailyTrigger(new DailyOptions(new TimeOnly(10, 0)), timeProvider);
        var context = new TriggerContext(null!, null);

        timeProvider.Now = timeProvider.Now.AddHours(1); // 10:00 UTC

        Assert.That(await trigger.ShouldTriggerAsync(context), Is.True);
        Assert.That(trigger.NextOccurrence, Is.EqualTo(new DateTime(2026, 12, 22, 10, 0, 0)));
    }

    [Test]
    public async Task It_fires_when_the_occurrence_was_missed()
    {
        var timeProvider = new TestTimeProvider { Now = Base };
        var trigger = new DailyTrigger(new DailyOptions(new TimeOnly(10, 0)), timeProvider);
        var context = new TriggerContext(null!, null);

        timeProvider.Now = timeProvider.Now.AddHours(3); // 12:00 UTC — the 10:00 run was missed

        Assert.That(await trigger.ShouldTriggerAsync(context), Is.True);
        Assert.That(trigger.NextOccurrence, Is.EqualTo(new DateTime(2026, 12, 22, 10, 0, 0)));
    }
}
