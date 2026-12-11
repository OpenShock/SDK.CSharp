using OpenShock.SDK.CSharp.Updatables;
using OpenShock.SDK.CSharp.Utils;
using TUnit.Assertions;
using TUnit.Assertions.Extensions;
using TUnit.Core;

namespace OpenShock.SDK.CSharp.Tests;

public sealed class TestAsyncUtilities
{
    private static readonly TimeSpan NotifyTimeout = TimeSpan.FromSeconds(5);

    [Test]
    public async Task TestAsyncUpdatableVariable_NotifiesOnChange()
    {
        var variable = new AsyncUpdatableVariable<int>(1);
        var notified = new TaskCompletionSource<int>(TaskCreationOptions.RunContinuationsAsynchronously);
        await using var subscription = await variable.Updated.SubscribeAsync(value =>
        {
            notified.TrySetResult(value);
            return Task.CompletedTask;
        });

        variable.Value = 2;

        await Assert.That(variable.Value).IsEqualTo(2);
        await Assert.That(await notified.Task.WaitAsync(NotifyTimeout)).IsEqualTo(2);
    }

    [Test]
    public async Task TestAsyncUpdatableVariable_NoNotifyWhenUnchanged()
    {
        var variable = new AsyncUpdatableVariable<int>(1);
        var notifications = 0;
        await using var subscription = await variable.Updated.SubscribeAsync(value =>
        {
            Interlocked.Increment(ref notifications);
            return Task.CompletedTask;
        });

        variable.Value = 1;
        variable.UpdateWithoutNotify(3);

        // Notifications are dispatched on the thread pool, give them a chance to (wrongly) arrive
        await Task.Delay(100);

        await Assert.That(variable.Value).IsEqualTo(3);
        await Assert.That(notifications).IsEqualTo(0);
    }

    [Test]
    public async Task TestRaise_NullHandlers()
    {
        Func<Task>? handlers = null;
        Func<int, Task>? handlers1 = null;
        Func<int, string, Task>? handlers2 = null;

        await handlers.Raise();
        await handlers1.Raise(1);
        await handlers2.Raise(1, "a");
    }

    [Test]
    public async Task TestRaise_InvokesAllHandlers()
    {
        var received = new List<(int, string)>();
        Func<int, string, Task>? handlers = null;
        handlers += (a, b) =>
        {
            lock (received) received.Add((a, b));
            return Task.CompletedTask;
        };
        handlers += async (a, b) =>
        {
            await Task.Yield();
            lock (received) received.Add((a * 10, b));
        };

        await handlers.Raise(4, "x");

        await Assert.That(received.Count).IsEqualTo(2);
        await Assert.That(received.Contains((4, "x"))).IsTrue();
        await Assert.That(received.Contains((40, "x"))).IsTrue();
    }
}
