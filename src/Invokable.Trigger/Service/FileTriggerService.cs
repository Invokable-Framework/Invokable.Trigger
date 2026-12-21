using Invokable.Configuration;
using Invokable.Service;
using Invokable.Trigger.Service;
using System;

namespace Invokable.Trigger.Service;

/// <summary>The targeted service of the file trigger: reads, creates, updates, and removes its configuration on jobs.</summary>
public sealed class FileTriggerService : TriggerOptionsService<FileTrigger, FileOptions>
{
    /// <summary>Creates the file trigger service.</summary>
    /// <param name="registrationService">Commits the changed trigger feature of the job.</param>
    /// <param name="featureService">Reads the current trigger feature of the job.</param>
    public FileTriggerService(TriggerRegistrationService registrationService, IJobFeatureService featureService)
        : base(registrationService, featureService)
    {
    }
}
