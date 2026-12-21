using Invokable.Configuration;
using Invokable.Service;
using Invokable.Trigger.Service;
using System;

namespace Invokable.Trigger.Service;

/// <summary>The targeted service of the weekly trigger: reads, creates, updates, and removes its configuration on jobs.</summary>
public sealed class WeeklyTriggerService : TriggerOptionsService<WeeklyTrigger, WeeklyOptions>
{
    /// <summary>Creates the weekly trigger service.</summary>
    /// <param name="registrationService">Commits the changed trigger feature of the job.</param>
    /// <param name="featureService">Reads the current trigger feature of the job.</param>
    public WeeklyTriggerService(TriggerRegistrationService registrationService, IJobFeatureService featureService)
        : base(registrationService, featureService)
    {
    }
}
