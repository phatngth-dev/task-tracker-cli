namespace TaskTracker.Unit.Tests.Fakes;

/// <summary>
/// A deterministic <see cref="TimeProvider"/> for handler tests.
/// </summary>
public sealed class TestTimeProvider(DateTimeOffset utcNow) : TimeProvider
{
    public DateTimeOffset UtcNow { get; set; } = utcNow;

    public override DateTimeOffset GetUtcNow()
    {
        return UtcNow;
    }
}
