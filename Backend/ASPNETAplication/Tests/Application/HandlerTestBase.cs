namespace Tests.Application;

internal abstract class HandlerTestBase : IDisposable
{
    private readonly CancellationTokenSource _cancellation = new();

    protected CancellationToken Ct => _cancellation.Token;

    public void Dispose()
    {
        _cancellation.Dispose();
        GC.SuppressFinalize(this);
    }
}
