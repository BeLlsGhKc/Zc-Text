using Xunit;
using ZcText.Utils;

namespace ZcText.Tests;

public class DebouncerTests : IDisposable
{
    private readonly List<Debouncer> _debouncers = [];

    public void Dispose()
    {
        foreach (var d in _debouncers)
            d.Dispose();
    }

    private Debouncer CreateDebouncer(TimeSpan delay)
    {
        var d = new Debouncer(delay);
        _debouncers.Add(d);
        return d;
    }

    [Fact]
    public async Task Debounce_ExecutesActionAfterDelay()
    {
        var executed = false;
        var debouncer = CreateDebouncer(TimeSpan.FromMilliseconds(50));

        debouncer.Debounce(() => executed = true);

        // 立即检查，动作不应已执行
        Assert.False(executed);

        // 等待足够时间后应执行
        await Task.Delay(150);
        Assert.True(executed);
    }

    [Fact]
    public async Task Debounce_RapidCalls_OnlyLastOneExecutes()
    {
        var count = 0;
        var debouncer = CreateDebouncer(TimeSpan.FromMilliseconds(100));

        // 快速连续调用 5 次
        for (int i = 0; i < 5; i++)
        {
            debouncer.Debounce(() => Interlocked.Increment(ref count));
            await Task.Delay(20); // 每次间隔远小于防抖延迟
        }

        // 等待最后一次防抖完成
        await Task.Delay(200);

        // 只有最后一次调用的动作被执行
        Assert.Equal(1, count);
    }

    [Fact]
    public async Task Debounce_FirstCallExecutes_AfterDelay()
    {
        var executed = false;
        var debouncer = CreateDebouncer(TimeSpan.FromMilliseconds(50));

        debouncer.Debounce(() => executed = true);
        await Task.Delay(150);

        Assert.True(executed);
    }

    [Fact]
    public void Dispose_PreventsFurtherDebounceCalls()
    {
        var debouncer = CreateDebouncer(TimeSpan.FromMilliseconds(50));
        debouncer.Dispose();

        // Dispose 后调用应抛出 ObjectDisposedException
        Assert.Throws<ObjectDisposedException>(() =>
            debouncer.Debounce(() => { }));
    }

    [Fact]
    public async Task Debounce_ActionWithException_DoesNotCrashDebouncer()
    {
        var secondExecuted = false;
        var debouncer = CreateDebouncer(TimeSpan.FromMilliseconds(50));

        // 第一次调用的动作抛出异常
        debouncer.Debounce(() => throw new InvalidOperationException("测试异常"));
        await Task.Delay(150);

        // 防抖器本身不应崩溃，仍可继续使用
        debouncer.Debounce(() => secondExecuted = true);
        await Task.Delay(150);

        Assert.True(secondExecuted);
    }

    [Fact]
    public async Task Debounce_SeparateCalls_IndependentExecution()
    {
        var results = new List<string>();
        var debouncer = CreateDebouncer(TimeSpan.FromMilliseconds(50));

        debouncer.Debounce(() => results.Add("first"));
        await Task.Delay(150);

        debouncer.Debounce(() => results.Add("second"));
        await Task.Delay(150);

        Assert.Equal(2, results.Count);
        Assert.Equal("first", results[0]);
        Assert.Equal("second", results[1]);
    }

    [Fact]
    public async Task DebounceAsync_ExecutesAsyncActionAfterDelay()
    {
        var executed = false;
        var debouncer = CreateDebouncer(TimeSpan.FromMilliseconds(50));

        debouncer.DebounceAsync(async () =>
        {
            await Task.Yield();
            executed = true;
        });

        Assert.False(executed);

        await Task.Delay(150);
        Assert.True(executed);
    }

    [Fact]
    public async Task DebounceAsync_RapidCalls_OnlyLastExecutes()
    {
        var count = 0;
        var debouncer = CreateDebouncer(TimeSpan.FromMilliseconds(100));

        for (int i = 0; i < 5; i++)
        {
            debouncer.DebounceAsync(async () =>
            {
                await Task.Yield();
                Interlocked.Increment(ref count);
            });
            await Task.Delay(20);
        }

        await Task.Delay(200);
        Assert.Equal(1, count);
    }

    [Fact]
    public void Dispose_MultipleCalls_DoesNotThrow()
    {
        var debouncer = CreateDebouncer(TimeSpan.FromMilliseconds(50));

        // 多次 Dispose 不应抛出异常
        debouncer.Dispose();
        debouncer.Dispose();
    }

    [Fact]
    public async Task Debounce_ZeroDelay_ExecutesQuickly()
    {
        var executed = false;
        var debouncer = CreateDebouncer(TimeSpan.Zero);

        debouncer.Debounce(() => executed = true);

        await Task.Delay(50);
        Assert.True(executed);
    }
}
