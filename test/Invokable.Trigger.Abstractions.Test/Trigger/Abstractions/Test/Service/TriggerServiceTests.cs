using Invokable.Service;
using System.Linq;
using System.Threading.Tasks;

namespace Invokable.Trigger.Abstractions.Test.Service;

public class TriggerServiceTests
{
    [Test]
    public void Register_stores_the_trigger_of_a_job()
    {
        var service = new TriggerService();
        var trigger = new FakeTrigger();

        service.Register("job-1", "0", trigger);

        var registrations = service.Read("job-1");
        Assert.That(registrations, Has.Count.EqualTo(1));
        Assert.That(registrations[0].JobId, Is.EqualTo("job-1"));
        Assert.That(registrations[0].Key, Is.EqualTo("0"));
        Assert.That(registrations[0].Trigger, Is.SameAs(trigger));
    }

    [Test]
    public void Register_replaces_the_registration_with_the_same_key()
    {
        var service = new TriggerService();
        var first = new FakeTrigger();
        var second = new FakeTrigger();

        service.Register("job-1", "0", first);
        service.Register("job-1", "0", second);

        var registrations = service.Read("job-1");
        Assert.That(registrations, Has.Count.EqualTo(1));
        Assert.That(registrations[0].Trigger, Is.SameAs(second));
    }

    [Test]
    public void Read_returns_an_empty_list_for_an_unknown_job()
    {
        var service = new TriggerService();

        Assert.That(service.Read("unknown"), Is.Empty);
    }

    [Test]
    public void ReadAll_returns_the_registrations_of_every_job()
    {
        var service = new TriggerService();
        service.Register("job-1", "0", new FakeTrigger());
        service.Register("job-1", "1", new FakeTrigger());
        service.Register("job-2", "0", new FakeTrigger());

        var registrations = service.ReadAll();

        Assert.That(registrations.Select(registration => registration.JobId).Distinct().ToList(), Has.Count.EqualTo(2));
        Assert.That(registrations.Count, Is.EqualTo(3));
    }

    [Test]
    public void Remove_clears_every_registration_of_a_job()
    {
        var service = new TriggerService();
        service.Register("job-1", "0", new FakeTrigger());
        service.Register("job-1", "1", new FakeTrigger());

        var removed = service.Remove("job-1");

        Assert.That(removed, Is.True);
        Assert.That(service.Read("job-1"), Is.Empty);
        Assert.That(service.Remove("job-1"), Is.False);
    }
}
