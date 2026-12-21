using Invokable.Configuration;
using Invokable.Service;
using Invokable.Storages;
using Invokable.Trigger.Configuration;
using Invokable.Trigger.Dialogs;
using Invokable.Trigger.Service;
using Invokable.Filter;
using Invokable.WebService.UI.Catalog;
using Invokable.WebService.UI.Descriptors;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Moq;
using System;
using System.Linq;
using System.Text.Json;
using System.Threading.Tasks;

namespace Invokable.Trigger.Abstractions.Test;

public class TriggersDialogTests
{
    private static readonly string DialogId = typeof(TriggersDialog).FullName!;

    [Test]
    public async Task Open_returns_an_entry_per_configured_trigger_with_its_filters()
    {
        using var host = CreateHost(store: null, configureJobs: jobs => jobs
            .Add<TestWorker>(worker => worker.RunAsync)
            .Id("test-job")
            .Trigger(scope => scope
                .AddTrigger(typeof(TestTrigger), typeof(TestTriggerOptions), """{"value":3}""")
                .AddFilter(typeof(TestFilter), typeof(TestFilterOptions), """{"name":"hq"}"""))
            .Trigger(scope => scope.AddTrigger(typeof(SimpleTrigger))));

        var invoker = host.Services.GetRequiredService<IDialogInvoker>();
        var open = await invoker.OpenAsync(DialogId, "test-job", host.Services);

        Assert.That(open, Is.Not.Null);

        // Entry 0 — the trigger fields from its dialog:
        var values = open!.Values!.Value;
        var entry0 = values.GetProperty("triggers")[0];
        Assert.That(entry0.GetProperty("triggerType").GetString(), Is.EqualTo(typeof(TestTrigger).FullName));
        Assert.That(entry0.GetProperty("value").GetInt32(), Is.EqualTo(3));
        var filter0 = entry0.GetProperty("filters")[0];
        Assert.That(filter0.GetProperty("filterType").GetString(), Is.EqualTo(typeof(TestFilter).FullName));
        Assert.That(filter0.GetProperty("name").GetString(), Is.EqualTo("hq"));

        // Entry 1 — the fallback trigger without a dialog:
        var entry1 = values.GetProperty("triggers")[1];
        Assert.That(entry1.GetProperty("triggerType").GetString(), Is.EqualTo(typeof(SimpleTrigger).FullName));

        // The schema: the entry sections describe their content, the fallback renders the raw configuration.
        var sections = open.Schema.Sections;
        Assert.That(sections[0].Title, Is.EqualTo("Test — 3"));
        Assert.That(sections[0].Fields[0].Key, Is.EqualTo("triggers[0].value"));
        Assert.That(sections[1].Title, Is.EqualTo("Test filter — hq"));
        Assert.That(sections[1].Fields[0].Key, Is.EqualTo("triggers[0].filters[0].name"));
        Assert.That(sections[2].Title, Is.EqualTo("SimpleTrigger"));
        Assert.That(sections[2].Fields[0].Key, Is.EqualTo("triggers[1].config"));
        Assert.That(sections[^1].Title, Is.EqualTo("Add a trigger"));

        // Every entry carries its remove action; the add section carries the add action.
        Assert.That(sections[0].Actions!.Single().Key, Is.EqualTo("remove-0"));
        Assert.That(sections[1].Actions!.Single().Key, Is.EqualTo("remove-filter-0-0"));
        Assert.That(sections[^1].Actions!.Single().Key, Is.EqualTo("add"));
    }

    [Test]
    public async Task Submit_persists_the_feature_and_applies_the_registrations()
    {
        var store = new Mock<IJobFeatureStore>();
        using var host = CreateHost(store.Object, configureJobs: jobs => jobs
            .Add<TestWorker>(worker => worker.RunAsync)
            .Id("test-job")
            .Trigger(scope => scope.AddTrigger(typeof(TestTrigger), typeof(TestTriggerOptions), """{"value":1}""")));

        var values = JsonSerializer.SerializeToElement(new
        {
            triggers = new object[]
            {
                new { triggerType = typeof(TestTrigger).FullName, value = 7 }
            }
        }, DialogJsonOptions.SerializerOptions);

        var invoker = host.Services.GetRequiredService<IDialogInvoker>();
        var submission = await invoker.SubmitAsync(DialogId, "test-job", host.Services, values, null);

        Assert.That(submission, Is.Not.Null);
        Assert.That(submission!.Result.Ok, Is.True);

        store.Verify(item => item.UpsertForJobAsync(
            "test-job",
            typeof(TriggersFeature).FullName!,
            It.Is<string>(json => json.Contains(typeof(TestTrigger).FullName!) && json.Contains("7")),
            It.IsAny<CancellationToken>()), Times.Once);

        var registrations = host.Services.GetRequiredService<ITriggerService>().Read("test-job");
        Assert.That(registrations, Has.Count.EqualTo(1));
        Assert.That(registrations[0].Trigger, Is.InstanceOf<TestTrigger>());
        Assert.That(((TestTrigger)registrations[0].Trigger).Options.Value, Is.EqualTo(7));
    }

    [Test]
    public async Task Submit_reports_prefixed_field_errors_and_does_not_persist()
    {
        var store = new Mock<IJobFeatureStore>();
        using var host = CreateHost(store.Object, configureJobs: jobs => jobs
            .Add<TestWorker>(worker => worker.RunAsync)
            .Id("test-job"));

        var values = JsonSerializer.SerializeToElement(new
        {
            triggers = new object[]
            {
                new { triggerType = typeof(TestTrigger).FullName, value = 0 }
            }
        }, DialogJsonOptions.SerializerOptions);

        var invoker = host.Services.GetRequiredService<IDialogInvoker>();
        var submission = await invoker.SubmitAsync(DialogId, "test-job", host.Services, values, null);

        Assert.That(submission!.Result.Ok, Is.False);
        Assert.That(submission.Result.Errors!["triggers[0].value"], Does.Contain("at least 1"));
        store.Verify(item => item.UpsertForJobAsync(It.IsAny<string>(), It.IsAny<string>(), It.IsAny<string>(), It.IsAny<CancellationToken>()), Times.Never);
    }

    [Test]
    public async Task Add_appends_an_entry_and_the_response_carries_the_fresh_schema()
    {
        using var host = CreateHost(store: null, configureJobs: jobs => jobs
            .Add<TestWorker>(worker => worker.RunAsync)
            .Id("test-job"));

        var values = JsonSerializer.SerializeToElement(new
        {
            addType = typeof(TestTrigger).FullName,
            triggers = Array.Empty<object>()
        }, DialogJsonOptions.SerializerOptions);

        var invoker = host.Services.GetRequiredService<IDialogInvoker>();
        var submission = await invoker.SubmitAsync(DialogId, "test-job", host.Services, values, "add");

        Assert.That(submission!.Result.Ok, Is.True);
        Assert.That(submission.Schema, Is.Not.Null);
        Assert.That(submission.Values, Is.Not.Null);

        var sections = submission.Schema!.Sections;
        Assert.That(sections, Has.Count.EqualTo(2));
        Assert.That(sections[0].Title, Is.EqualTo("Test"));
        Assert.That(sections[0].Fields[0].Key, Is.EqualTo("triggers[0].value"));
        Assert.That(sections[^1].Title, Is.EqualTo("Add a trigger"));
    }

    [Test]
    public async Task Remove_restructures_the_dialog()
    {
        using var host = CreateHost(store: null, configureJobs: jobs => jobs
            .Add<TestWorker>(worker => worker.RunAsync)
            .Id("test-job")
            .Trigger(scope => scope.AddTrigger(typeof(TestTrigger), typeof(TestTriggerOptions), """{"value":2}"""))
            .Trigger(scope => scope.AddTrigger(typeof(SimpleTrigger))));

        var values = JsonSerializer.SerializeToElement(new
        {
            triggers = new object[]
            {
                new { triggerType = typeof(TestTrigger).FullName, value = 2 },
                new { triggerType = typeof(SimpleTrigger).FullName }
            }
        }, DialogJsonOptions.SerializerOptions);

        var invoker = host.Services.GetRequiredService<IDialogInvoker>();
        var submission = await invoker.SubmitAsync(DialogId, "test-job", host.Services, values, "remove-0");

        Assert.That(submission!.Result.Ok, Is.True);
        var sections = submission.Schema!.Sections;
        Assert.That(sections, Has.Count.EqualTo(2));
        Assert.That(sections[0].Title, Is.EqualTo("SimpleTrigger"));
        Assert.That(sections[0].Fields[0].Key, Is.EqualTo("triggers[0].config"));
    }

    [Test]
    public async Task The_triggers_dialog_is_registered_by_AddTriggers()
    {
        using var host = CreateHost(store: null, configureJobs: jobs => jobs.Add<TestWorker>(worker => worker.RunAsync).Id("test-job"));

        var invoker = host.Services.GetRequiredService<IDialogInvoker>();
        var open = await invoker.OpenAsync(DialogId, "test-job", host.Services);

        Assert.That(open, Is.Not.Null);
        Assert.That(open!.Schema.Group, Is.EqualTo("Triggers"));
        Assert.That(host.Services.GetRequiredService<TriggerRegistrationService>(), Is.Not.Null);
    }

    private static IHost CreateHost(IJobFeatureStore? store, Action<JobDescriptionCollection>? configureJobs)
    {
        var hostBuilder = Host.CreateApplicationBuilder();
        hostBuilder.Services.AddInvokable(configure =>
        {
            configure.ConfigureJobs(jobs => configureJobs?.Invoke(jobs));
            configure.AddTriggers();
        });

        if (store is not null)
        {
            hostBuilder.Services.AddSingleton<IJobFeatureStore>(store);
        }

        hostBuilder.Services.AddSingleton<ITriggerDialog, TestTriggerDialog>();
        hostBuilder.Services.AddSingleton<ITriggerFilterDialog, TestFilterDialog>();
        // The invoker is normally registered by the dashboard; the tests drive it directly.
        hostBuilder.Services.AddSingleton<IDialogInvoker, DialogInvoker>();

        return hostBuilder.Build();
    }
}
