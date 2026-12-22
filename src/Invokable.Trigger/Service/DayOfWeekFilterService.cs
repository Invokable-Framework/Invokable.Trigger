using Invokable.Configuration;
using Invokable.TriggerFilter;
using System;

namespace Invokable.Service;

/// <summary>The targeted service of the days filter: reads, adds, updates, and removes its configuration on the triggers of jobs.</summary>
public sealed class DayOfWeekFilterService : TriggerFilterOptionsService<DayOfWeekFilter, DaysFilterOptions>
{
    /// <summary>Creates the days filter service.</summary>
    /// <param name="registrationService">Commits the changed trigger feature of the job.</param>
    /// <param name="featureService">Reads the current trigger feature of the job.</param>
    public DayOfWeekFilterService(TriggerRegistrationService registrationService, IJobFeatureService featureService)
        : base(registrationService, featureService)
    {
    }
}
