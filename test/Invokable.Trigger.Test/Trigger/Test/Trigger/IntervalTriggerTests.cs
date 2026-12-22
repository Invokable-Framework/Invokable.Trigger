using Invokable.Trigger;
using System;
using System.Threading.Tasks;

namespace Invokable.Trigger.Test.Trigger;

public class IntervalTriggerTests
{
    [Test]
    public async Task Fires_on_the_first_evaluation()
    {
        var timeProvider = new TestTimeProvider();
        var trigger = new IntervalTrigger(new IntervalOptions(TimeSpan.FromHours(1)), timeProvider);

        var fires = await trigger.ShouldTriggerAsync(new TriggerContext(null!, null));

        Assert.That(fires, Is.True);
    }

    [Test]
    public async Task Does_not_fire_within_the_interval()
    {
        var timeProvider = new TestTimeProvider();
        var trigger = new IntervalTrigger(new IntervalOptions(TimeSpan.FromHours(1)), timeProvider);
        var context = new TriggerContext(null!, null);

        await trigger.ShouldTriggerAsync(context);
        timeProvider.Now = timeProvider.Now.AddMinutes(5);

        Assert.That(await trigger.ShouldTriggerAsync(context), Is.False);
    }

    [Test]
    public async Task Fires_again_after_the_interval_and_guards_the_next_one()
    {
        var timeProvider = new TestTimeProvider();
        var trigger = new IntervalTrigger(new IntervalOptions(TimeSpan.FromHours(1)), timeProvider);
        var context = new TriggerContext(null!, null);

        Assert.That(await trigger.ShouldTriggerAsync(context), Is.True);
        timeProvider.Now = timeProvider.Now.AddHours(1);
        Assert.That(await trigger.ShouldTriggerAsync(context), Is.True);

        // The firing moment starts the new interval; an immediate re-evaluation does not fire again.
        timeProvider.Now = timeProvider.Now.AddMinutes(30);
        Assert.That(await trigger.ShouldTriggerAsync(context), Is.False);
    }

    [Test]
    public void A_non_positive_interval_throws()
    {
        Assert.That(() => new IntervalTrigger(new IntervalOptions(TimeSpan.Zero)), Throws.TypeOf<ArgumentOutOfRangeException>());
        Assert.That(() => new IntervalTrigger(new IntervalOptions(TimeSpan.FromMinutes(-1))), Throws.TypeOf<ArgumentOutOfRangeException>());
    }
}
