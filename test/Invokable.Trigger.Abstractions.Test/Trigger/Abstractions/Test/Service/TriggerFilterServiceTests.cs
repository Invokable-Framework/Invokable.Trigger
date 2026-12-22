using Invokable.TriggerFilter;
using Invokable.Service;
using System.Linq;
using System.Threading.Tasks;

namespace Invokable.Trigger.Abstractions.Test.Service;

public class TriggerFilterServiceTests
{
    [Test]
    public void Register_stores_the_filters_of_a_trigger()
    {
        var service = new TriggerFilterService();
        var filters = new ITriggerFilter[] { new FakeFilter(), new FakeFilter(false) };

        service.Register("job-1", "0", filters);

        var read = service.Read("job-1", "0");
        Assert.That(read, Is.EquivalentTo(filters));
    }

    [Test]
    public void Register_replaces_the_set_with_the_same_key()
    {
        var service = new TriggerFilterService();
        service.Register("job-1", "0", new ITriggerFilter[] { new FakeFilter() });
        var replacement = new ITriggerFilter[] { new FakeFilter(false) };

        service.Register("job-1", "0", replacement);

        Assert.That(service.Read("job-1", "0"), Is.EquivalentTo(replacement));
    }

    [Test]
    public void Read_returns_an_empty_list_for_an_unknown_key()
    {
        var service = new TriggerFilterService();
        service.Register("job-1", "0", new ITriggerFilter[] { new FakeFilter() });

        Assert.That(service.Read("job-1", "1"), Is.Empty);
        Assert.That(service.Read("unknown", "0"), Is.Empty);
    }

    [Test]
    public void Remove_clears_every_filter_set_of_a_job()
    {
        var service = new TriggerFilterService();
        service.Register("job-1", "0", new ITriggerFilter[] { new FakeFilter() });
        service.Register("job-1", "1", new ITriggerFilter[] { new FakeFilter() });

        var removed = service.Remove("job-1");

        Assert.That(removed, Is.True);
        Assert.That(service.Read("job-1", "0"), Is.Empty);
        Assert.That(service.Remove("job-1"), Is.False);
    }
}
