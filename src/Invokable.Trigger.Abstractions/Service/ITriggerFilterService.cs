using Invokable.TriggerFilter;
using System.Collections.Generic;

namespace Invokable.Service;

/// <summary>Stores the filter instances of the trigger registrations; the trigger engine evaluates them in order.</summary>
public interface ITriggerFilterService
{
    /// <summary>Registers the filters of one trigger registration; an existing set with the same key is replaced.</summary>
    /// <param name="jobId">The stable identifier of the job.</param>
    /// <param name="key">The key of the trigger registration the filters belong to.</param>
    /// <param name="filters">The filter instances in evaluation order.</param>
    void Register(string jobId, string key, IReadOnlyList<ITriggerFilter> filters);

    /// <summary>Reads the filters of one trigger registration.</summary>
    /// <param name="jobId">The stable identifier of the job.</param>
    /// <param name="key">The key of the trigger registration the filters belong to.</param>
    /// <returns>The filters in evaluation order, or an empty list when none exist.</returns>
    IReadOnlyList<ITriggerFilter> Read(string jobId, string key);

    /// <summary>Removes every filter set of a job.</summary>
    /// <param name="jobId">The stable identifier of the job.</param>
    /// <returns><see langword="true"/> when filter sets existed and were removed.</returns>
    bool Remove(string jobId);
}
