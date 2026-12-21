using Invokable.Configuration;
using Invokable.Service;
using Invokable.Trigger.Service;
using System;

namespace Invokable.Trigger.Service;

/// <summary>The targeted service of the interval trigger: reads, creates, updates, and removes its configuration on jobs.</summary>
public sealed class IntervalTriggerService : TriggerOptionsService<IntervalTrigger, IntervalOptions>
{
    /// <summary>Creates the interval trigger service.</summary>
    /// <param name="registrationService">Commits the changed trigger feature of the job.</param>
    /// <param name="featureService">Reads the current trigger feature of the job.</param>
    public IntervalTriggerService(TriggerRegistrationService registrationService, IJobFeatureService featureService)
        : base(registrationService, featureService)
    {
    }
}
