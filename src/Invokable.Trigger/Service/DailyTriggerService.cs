using Invokable.Configuration;
using Invokable.Trigger;
using System;

namespace Invokable.Service;

/// <summary>The targeted service of the daily trigger: reads, creates, updates, and removes its configuration on jobs.</summary>
public sealed class DailyTriggerService : TriggerOptionsService<DailyTrigger, DailyOptions>
{
    /// <summary>Creates the daily trigger service.</summary>
    /// <param name="registrationService">Commits the changed trigger feature of the job.</param>
    /// <param name="featureService">Reads the current trigger feature of the job.</param>
    public DailyTriggerService(TriggerRegistrationService registrationService, IJobFeatureService featureService)
        : base(registrationService, featureService)
    {
    }
}
