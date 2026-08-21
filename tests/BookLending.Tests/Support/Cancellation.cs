namespace BookLending.Tests.Support;

/// <summary>
/// The token xUnit cancels when a test times out or the run is stopped. Passing it into the
/// services under test is what lets a hung test be cut short instead of hanging the whole run.
/// </summary>
public static class Cancellation
{
    public static CancellationToken Token => TestContext.Current.CancellationToken;
}
