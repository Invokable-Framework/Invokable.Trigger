using Invokable.Configuration;
using Invokable.Service;
using Invokable.Filter;
using Invokable.Trigger.Service;
using System;

namespace Invokable.Trigger.Service;

/// <summary>The targeted service of the time-window filter: reads, adds, updates, and removes its configuration on the triggers of jobs.</summary>
public sealed class TimeWindowFilterService : TriggerFilterOptionsService<TimeWindowFilter, TimeWindowOptions>
{
    /// <summary>Creates the time-window filter service.</summary>
    /// <param name="registrationService">Commits the changed trigger feature of the job.</param>
    /// <param name="featureService">Reads the current trigger feature of the job.</param>
    public TimeWindowFilterService(TriggerRegistrationService registrationService, IJobFeatureService featureService)
        : base(registrationService, featureService)
    {
    }
}
