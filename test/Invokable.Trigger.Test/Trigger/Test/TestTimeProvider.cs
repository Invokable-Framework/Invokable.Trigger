using System;

namespace Invokable.Trigger.Test;

/// <summary>A controllable time source for the trigger tests; it only supports <see cref="GetUtcNow"/>.</summary>
public sealed class TestTimeProvider : TimeProvider
{
    /// <summary>Gets or sets the UTC time the provider reports; it starts at 2026-12-21 09:00 UTC.</summary>
    public DateTimeOffset Now { get; set; } = new DateTimeOffset(2026, 12, 21, 9, 0, 0, TimeSpan.Zero);

    /// <inheritdoc />
    public override DateTimeOffset GetUtcNow() => Now;
}
