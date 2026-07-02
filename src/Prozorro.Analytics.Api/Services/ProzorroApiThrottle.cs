namespace Prozorro.Analytics.Api.Services;

public sealed class ProzorroApiThrottle(IConfiguration configuration)
{
    private readonly SemaphoreSlim _semaphore = new(Math.Max(1, configuration.GetValue("Prozorro:MaxConcurrency", 4)));
    private readonly TimeSpan _minDelay = TimeSpan.FromMilliseconds(Math.Max(0, configuration.GetValue("Prozorro:MinDelayMs", 100)));

    public async Task<IDisposable> WaitAsync(CancellationToken cancellationToken)
    {
        await _semaphore.WaitAsync(cancellationToken);
        if (_minDelay > TimeSpan.Zero)
        {
            await Task.Delay(_minDelay, cancellationToken);
        }

        return new Releaser(_semaphore);
    }

    private sealed class Releaser(SemaphoreSlim semaphore) : IDisposable
    {
        public void Dispose()
        {
            semaphore.Release();
        }
    }
}
