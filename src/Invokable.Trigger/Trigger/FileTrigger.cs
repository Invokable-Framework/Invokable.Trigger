using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Logging.Abstractions;
using System;
using System.IO;
using System.Threading;
using System.Threading.Tasks;

namespace Invokable.Trigger;

/// <summary>Fires when a matching file in the watched directory changed or appeared since the last firing; the detection is polled against the newest last-write time.</summary>
/// <remarks>
/// The watermark is initialized at construction — only changes after the start fire (the backlog of existing files does not).
/// A missing directory is not an error: the trigger stays silent until the directory appears.
/// The trigger signals only — the job discovers the matching files itself, because the trigger system carries no payload.
/// Several changed files fire the trigger once; the job re-scans and processes them all.
/// </remarks>
public sealed class FileTrigger : ITrigger
{
    private readonly string directory;
    private readonly string pattern;
    private readonly TimeProvider timeProvider;
    private readonly ILogger<FileTrigger> logger;
    private DateTime watermark;

    /// <summary>Creates the file trigger.</summary>
    /// <param name="options">The options with the watched directory and the file name pattern.</param>
    /// <param name="timeProvider">The time source, or <see langword="null"/> for the system time.</param>
    /// <param name="logger">An optional logger.</param>
    public FileTrigger(FileTriggerOptions options, TimeProvider? timeProvider = null, ILogger<FileTrigger>? logger = null)
    {
        options = options ?? throw new ArgumentNullException(nameof(options));

        ArgumentException.ThrowIfNullOrWhiteSpace(options.Directory);

        directory = options.Directory;
        pattern = string.IsNullOrWhiteSpace(options.Pattern) ? "*.*" : options.Pattern;
        this.timeProvider = timeProvider ?? TimeProvider.System;
        this.logger = logger ?? NullLogger<FileTrigger>.Instance;
        watermark = this.timeProvider.GetUtcNow().UtcDateTime;
    }

    /// <inheritdoc />
    public Task<bool> ShouldTriggerAsync(TriggerContext context, CancellationToken cancellationToken = default)
    {
        var info = new DirectoryInfo(directory);

        if (!info.Exists)
        {
            logger.LogDebug("The watched directory {Directory} does not exist; the trigger stays silent.", info.FullName);
            return Task.FromResult(false);
        }

        DateTime? newest = null;
        foreach (var file in info.EnumerateFiles(pattern))
        {
            if (file.LastWriteTimeUtc > (newest ?? DateTime.MinValue))
            {
                newest = file.LastWriteTimeUtc;
            }
        }

        if (newest is null || newest.Value <= watermark)
        {
            return Task.FromResult(false);
        }

        watermark = newest.Value;
        return Task.FromResult(true);
    }
}
