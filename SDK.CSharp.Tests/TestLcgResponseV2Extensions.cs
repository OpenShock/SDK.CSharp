using OpenShock.SDK.CSharp.Models;
using TUnit.Assertions;
using TUnit.Assertions.Extensions;
using TUnit.Core;

namespace OpenShock.SDK.CSharp.Tests;

public sealed class TestLcgResponseV2Extensions
{
    [Test]
    [Arguments((ushort)443, "", "wss://gateway.example.com")]
    [Arguments((ushort)443, "/", "wss://gateway.example.com")]
    [Arguments((ushort)443, "/gateway", "wss://gateway.example.com/gateway")]
    [Arguments((ushort)443, "/gateway/", "wss://gateway.example.com/gateway")]
    [Arguments((ushort)443, "gateway", "wss://gateway.example.com/gateway")]
    [Arguments((ushort)8443, "", "wss://gateway.example.com:8443")]
    [Arguments((ushort)8443, "/a/b/", "wss://gateway.example.com:8443/a/b")]
    public async Task TestGetGatewayWsUrl(ushort port, string pathPrefix, string expected)
    {
        await Assert.That(CreateGateway(port, pathPrefix).GetGatewayWsUrl()).IsEqualTo(expected);
    }

    [Test]
    [Arguments((ushort)443, "", "gateway.example.com")]
    [Arguments((ushort)443, "/gateway/", "gateway.example.com/gateway")]
    [Arguments((ushort)8443, "/gateway", "gateway.example.com:8443/gateway")]
    public async Task TestGetGatewayDisplayUrl(ushort port, string pathPrefix, string expected)
    {
        await Assert.That(CreateGateway(port, pathPrefix).GetGatewayDisplayUrl()).IsEqualTo(expected);
    }

    [Test]
    public async Task TestNullGateway()
    {
        LcgResponseV2? gateway = null;
        await Assert.That(gateway.GetGatewayWsUrl()).IsEqualTo(string.Empty);
        await Assert.That(gateway.GetGatewayDisplayUrl()).IsEqualTo(string.Empty);
    }

    private static LcgResponseV2 CreateGateway(ushort port, string pathPrefix) => new()
    {
        Host = "gateway.example.com",
        Port = port,
        PathPrefix = pathPrefix,
        Country = "DE"
    };
}
