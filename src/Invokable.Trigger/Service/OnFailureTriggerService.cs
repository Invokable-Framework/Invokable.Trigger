using Invokable.Configuration;
using Invokable.Trigger;
using System;

namespace Invokable.Service;

/// <summary>The targeted service of the on-failure trigger: creates and removes its configuration on jobs; the trigger takes no options to edit.</summary>
public sealed class OnFailureTriggerService : TriggerOptionsService<OnFailureTrigger, OnFailureOptions>
{
    /// <summary>Creates the on-failure trigger service.</summary>
    /// <param name="registrationService">Commits the changed trigger feature of the job.</param>
    /// <param name="featureService">Reads the current trigger feature of the job.</param>
    public OnFailureTriggerService(TriggerRegistrationService registrationService, IJobFeatureService featureService)
        : base(registrationService, featureService)
    {
    }
}
