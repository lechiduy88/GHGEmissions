using System.Threading;

namespace GHGEmissions.API.Helpers;

public static class DashboardCacheSignal
{
    private static CancellationTokenSource _cts = new CancellationTokenSource();

    public static CancellationToken Token => _cts.Token;

    public static void Invalidate()
    {
        var oldCts = Interlocked.Exchange(ref _cts, new CancellationTokenSource());
        oldCts.Cancel();
        oldCts.Dispose();
    }
}
