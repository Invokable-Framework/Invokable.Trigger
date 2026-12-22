using Invokable.Trigger;
using System.Collections.Generic;

namespace Invokable.Service;

/// <summary>Stores the trigger registrations of the jobs; the trigger engine evaluates them.</summary>
public interface ITriggerService
{
    /// <summary>Registers one trigger for a job; an existing registration with the same key is replaced.</summary>
    /// <param name="jobId">The stable identifier of the job.</param>
    /// <param name="key">The key of the registration within the job; the definition index by default.</param>
    /// <param name="trigger">The trigger instance.</param>
    void Register(string jobId, string key, ITrigger trigger);

    /// <summary>Reads the trigger registrations of one job.</summary>
    /// <param name="jobId">The stable identifier of the job.</param>
    /// <returns>The registrations of the job, or an empty list when none exist.</returns>
    /// <remarks>The order of the registrations is not defined; each trigger fires independently.</remarks>
    IReadOnlyList<TriggerRegistration> Read(string jobId);

    /// <summary>Reads every trigger registration of every job.</summary>
    /// <returns>All registrations.</returns>
    /// <remarks>The order of the registrations is not defined; each trigger fires independently.</remarks>
    IReadOnlyList<TriggerRegistration> ReadAll();

    /// <summary>Removes every trigger registration of a job.</summary>
    /// <param name="jobId">The stable identifier of the job.</param>
    /// <returns><see langword="true"/> when registrations existed and were removed.</returns>
    bool Remove(string jobId);
}
