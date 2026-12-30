using Accordeon_Project.Core;
using Xunit;

namespace Accordeon_Project.Tests;

public class WriteQueueTests
{
    [Fact]
    public async Task Enqueue_executes_writes_in_order()
    {
        var order = new List<int>();
        for (int i = 1; i <= 10; i++)
            await WriteQueue.Enqueue(() => { lock (order) order.Add(i); });

        await WriteQueue.FlushAsync();
        Assert.Equal(Enumerable.Range(1, 10), order);
    }

    [Fact]
    public async Task FlushAsync_waits_for_pending_writes()
    {
        int written = 0;
        _ = WriteQueue.Enqueue(() => written++);
        await WriteQueue.FlushAsync();
        Assert.Equal(1, written);
    }

    [Fact]
    public void Enqueue_rejects_null_write()
    {
        Assert.Throws<ArgumentNullException>(
            () => WriteQueue.Enqueue(null!).GetAwaiter().GetResult());
    }
}