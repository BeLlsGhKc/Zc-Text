namespace ZcText.Utils;

/// <summary>
/// 防抖工具类
/// </summary>
public sealed class Debouncer : IDisposable
{
    private readonly TimeSpan _delay;
    private CancellationTokenSource? _cts;
    private bool _disposed;

    public Debouncer(TimeSpan delay)
    {
        _delay = delay;
    }

    /// <summary>
    /// 执行防抖操作
    /// </summary>
    public void Debounce(Action action)
    {
        ObjectDisposedException.ThrowIf(_disposed, this);

        _cts?.Cancel();
        _cts = new CancellationTokenSource();
        var token = _cts.Token;

        _ = Task.Delay(_delay, token).ContinueWith(t =>
        {
            if (!t.IsCanceled)
            {
                action();
            }
        }, TaskScheduler.Default);
    }

    /// <summary>
    /// 执行防抖操作（异步）
    /// </summary>
    public void DebounceAsync(Func<Task> action)
    {
        ObjectDisposedException.ThrowIf(_disposed, this);

        _cts?.Cancel();
        _cts = new CancellationTokenSource();
        var token = _cts.Token;

        _ = Task.Delay(_delay, token).ContinueWith(async t =>
        {
            if (!t.IsCanceled)
            {
                await action();
            }
        }, TaskScheduler.Default);
    }

    public void Dispose()
    {
        if (!_disposed)
        {
            _disposed = true;
            _cts?.Cancel();
            _cts?.Dispose();
        }
    }
}
