using Invokable.Configuration;
using Invokable.Service;
using Invokable.Filter;
using Invokable.Trigger.Service;
using System;

namespace Invokable.Trigger.Service;

/// <summary>The targeted service of the max-executions filter: reads, adds, updates, and removes its configuration on the triggers of jobs.</summary>
public sealed class MaxExecutionsFilterService : TriggerFilterOptionsService<MaxExecutionsFilter, MaxExecutionsOptions>
{
    /// <summary>Creates the max-executions filter service.</summary>
    /// <param name="registrationService">Commits the changed trigger feature of the job.</param>
    /// <param name="featureService">Reads the current trigger feature of the job.</param>
    public MaxExecutionsFilterService(TriggerRegistrationService registrationService, IJobFeatureService featureService)
        : base(registrationService, featureService)
    {
    }
}
