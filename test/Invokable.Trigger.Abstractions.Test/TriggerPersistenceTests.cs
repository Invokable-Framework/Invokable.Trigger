using Invokable.Configuration;
using Invokable.Service;
using Invokable.Storages;
using Invokable.Trigger;
using Invokable.Trigger.Configuration;
using Invokable.Trigger.Service;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Moq;
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;

namespace Invokable.Trigger.Abstractions.Test;

public class TriggerPersistenceTests
{
    [Test]
    public async Task The_restored_feature_wins_over_the_code_configuration()
    {
        // The store carries a persisted configuration that differs from the code: a plain trigger instead of the configured one.
        var store = new Mock<IJobFeatureStore>();
        store
            .Setup(item => item.ReadForJobAsync("test-job", It.IsAny<CancellationToken>()))
            .ReturnsAsync(new Dictionary<string, string>
            {
                [typeof(TriggersFeature).FullName!] = """{"triggers":[{"triggerType":"Invokable.Trigger.Abstractions.Test.SimpleTrigger","optionsType":null,"configJson":null,"filters":[]}]}"""
            });
        store
            .Setup(item => item.ReadGlobalsAsync(It.IsAny<CancellationToken>()))
            .ReturnsAsync(new Dictionary<string, string>());

        var hostBuilder = Host.CreateApplicationBuilder();
        hostBuilder.Services.AddInvokable(configure =>
        {
            configure.ConfigureJobs(jobs => jobs
                .Add<TestWorker>(worker => worker.RunAsync)
                .Id("test-job")
                .Triggers(triggers => triggers.Trigger(scope => scope
                    .AddTrigger(typeof(TestTrigger), typeof(TestTriggerOptions), """{"value":1}"""))));
            configure.AddTriggers();
        });
        hostBuilder.Services.AddSingleton<IJobFeatureStore>(store.Object);

        using var host = hostBuilder.Build();
        await host.StartAsync();
        try
        {
            var registrations = host.Services.GetRequiredService<ITriggerService>().Read("test-job");

            Assert.That(registrations, Has.Count.EqualTo(1));
            Assert.That(registrations[0].Trigger, Is.InstanceOf<SimpleTrigger>());
        }
        finally
        {
            await host.StopAsync();
        }
    }

    [Test]
    public async Task The_trigger_configuration_survives_a_restart_and_the_database_wins()
    {
        var databaseFile = Path.Combine(Path.GetTempPath(), $"invokable-triggers-{Guid.NewGuid():N}.db");
        try
        {
            // Instance A — the code configures two triggers; the store bootstraps them.
            using (var hostA = CreateHost(databaseFile, jobs => jobs
                .Add<TestWorker>(worker => worker.RunAsync)
                .Id("test-job")
                .Triggers(triggers => triggers
                    .Trigger(scope => scope.AddTrigger(typeof(SimpleTrigger)))
                    .Trigger(scope => scope.Interval(TimeSpan.FromMinutes(5))))))
            {
                await hostA.StartAsync();
                try
                {
                    Assert.That(hostA.Services.GetRequiredService<ITriggerService>().Read("test-job"), Has.Count.EqualTo(2));
                }
                finally
                {
                    await hostA.StopAsync();
                }
            }

            // Instance B — the code configuration is reduced to one trigger; the database still carries two and wins.
            using (var hostB = CreateHost(databaseFile, jobs => jobs
                .Add<TestWorker>(worker => worker.RunAsync)
                .Id("test-job")
                .Triggers(triggers => triggers.Trigger(scope => scope.AddTrigger(typeof(SimpleTrigger))))))
            {
                await hostB.StartAsync();
                try
                {
                    var registrations = hostB.Services.GetRequiredService<ITriggerService>().Read("test-job");

                    Assert.That(registrations, Has.Count.EqualTo(2));
                    Assert.That(registrations[1].Trigger, Is.InstanceOf<IntervalTrigger>());
                }
                finally
                {
                    await hostB.StopAsync();
                }
            }
        }
        finally
        {
            File.Delete(databaseFile);
        }
    }

    [Test]
    public async Task A_job_without_the_trigger_feature_stays_trigger_free()
    {
        var databaseFile = Path.Combine(Path.GetTempPath(), $"invokable-triggers-{Guid.NewGuid():N}.db");
        try
        {
            using var host = CreateHost(databaseFile, jobs =>
            {
                jobs.Add<TestWorker>(worker => worker.RunAsync).Id("with-triggers")
                    .Triggers(triggers => triggers.Trigger(scope => scope.Interval(TimeSpan.FromMinutes(5))));
                jobs.Add<TestWorker>(worker => worker.RunAsync).Id("without-triggers");
            });

            await host.StartAsync();
            try
            {
                var triggerService = host.Services.GetRequiredService<ITriggerService>();

                Assert.That(triggerService.Read("with-triggers"), Has.Count.EqualTo(1));
                Assert.That(triggerService.Read("without-triggers"), Is.Empty);
            }
            finally
            {
                await host.StopAsync();
            }
        }
        finally
        {
            File.Delete(databaseFile);
        }
    }

    private static IHost CreateHost(string databaseFile, Action<JobDescriptionCollection> configureJobs)
    {
        var hostBuilder = Host.CreateApplicationBuilder();
        hostBuilder.Services.AddInvokable(configure =>
        {
            configure.ConfigureJobs(configureJobs);
            configure.UseStorage(db => db.UseSqlite($"Data Source={databaseFile}"));
            configure.AddTriggers();
        });
        return hostBuilder.Build();
    }
}
