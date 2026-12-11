using Microsoft.AspNetCore.SignalR.Client;
using OpenShock.SDK.CSharp.Hub;
using TUnit.Assertions;
using TUnit.Assertions.Extensions;
using TUnit.Core;

namespace OpenShock.SDK.CSharp.Tests;

public sealed class TestRetryPolicy
{
    [Test]
    [Arguments(0L, 0)]
    [Arguments(1L, 2)]
    [Arguments(2L, 10)]
    [Arguments(3L, 30)]
    [Arguments(4L, 30)]
    [Arguments(1000L, 30)]
    public async Task TestOpenShockRetryPolicy(long previousRetryCount, int expectedSeconds)
    {
        var delay = new OpenShockRetryPolicy().NextRetryDelay(new RetryContext
        {
            PreviousRetryCount = previousRetryCount
        });

        // Never returns null, SignalR would stop reconnecting
        await Assert.That(delay).IsEqualTo(TimeSpan.FromSeconds(expectedSeconds));
    }
}
