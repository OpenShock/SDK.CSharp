using System.Net;
using OpenShock.SDK.CSharp.Models;
using TUnit.Assertions;
using TUnit.Assertions.Extensions;
using TUnit.Core;

namespace OpenShock.SDK.CSharp.Tests;

public sealed class TestUserEndpoints
{
    [Test]
    public async Task TestGetSelf()
    {
        HttpRequestMessage? request = null;
        var client = ClientUtils.ApiClient(message =>
        {
            request = message;
            return ClientUtils.RespondJsonFile("GetSelf/Success");
        });

        var self = await client.GetSelf();
        if (!self.IsT0) Assert.Fail("Failed to get self, not success");

        await Assert.That(request!.RequestUri!.AbsolutePath).IsEqualTo("/1/users/self");
        await Assert.That(self.AsT0.Value.Name).IsEqualTo("LucHeart");
        await Assert.That(self.AsT0.Value.Rank).IsEqualTo(RankType.Admin);
    }

    [Test]
    public async Task TestGetSelf_Unauthenticated()
    {
        var client = ClientUtils.ApiClient(message =>
            ClientUtils.RespondProblem("Authentication.Error", HttpStatusCode.Unauthorized));

        var self = await client.GetSelf();
        await Assert.That(self.IsT1).IsTrue();
    }

    [Test]
    public async Task TestGetSelf_NonJsonSuccess()
    {
        // e.g. a captive portal or misconfigured proxy answering with HTML
        var client = ClientUtils.ApiClient(message =>
            ClientUtils.RespondJson("<html>Hello</html>", HttpStatusCode.OK, "text/html"));

        await Assert.That(async () => await client.GetSelf()).Throws<OpenShockApiError>();
    }

    [Test]
    public async Task TestGetRoot()
    {
        HttpRequestMessage? request = null;
        var client = ClientUtils.ApiClient(message =>
        {
            request = message;
            return ClientUtils.RespondJsonFile("GetRoot/Success");
        });

        var root = await client.GetRoot();

        await Assert.That(request!.RequestUri!.AbsolutePath).IsEqualTo("/1");
        await Assert.That(root.Version).IsEqualTo("3.4.0");
        await Assert.That(root.Commit).IsEqualTo("a1b2c3d4e5f6");
        await Assert.That(root.CurrentTime).IsEqualTo(new DateTimeOffset(2026, 9, 10, 12, 0, 0, TimeSpan.Zero));
        await Assert.That(root.FrontendUrl).IsEqualTo(new Uri("https://openshock.app"));
        await Assert.That(root.ShortLinkUrl).IsEqualTo(new Uri("https://openshock.to"));
    }
}
