using System.Net;
using TUnit.Assertions;
using TUnit.Assertions.Extensions;
using TUnit.Core;

namespace OpenShock.SDK.CSharp.Tests;

public sealed class TestHubEndpoints
{
    private static readonly Guid HubId = Guid.Parse("bc849182-89e0-43ff-817b-32400be3f97d");

    [Test]
    public async Task TestGetHub()
    {
        HttpRequestMessage? request = null;
        var client = ClientUtils.ApiClient(message =>
        {
            request = message;
            return ClientUtils.RespondJsonFile("GetHub/Success");
        });

        var hub = await client.GetHub(HubId);
        if (!hub.IsT0) Assert.Fail("Failed to get hub, not success");

        await Assert.That(request!.Method).IsEqualTo(HttpMethod.Get);
        await Assert.That(request.RequestUri!.AbsolutePath).IsEqualTo($"/1/devices/{HubId}");

        await Assert.That(hub.AsT0.Value.Id).IsEqualTo(HubId);
        await Assert.That(hub.AsT0.Value.Name).IsEqualTo("Main");
        await Assert.That(hub.AsT0.Value.Token).IsEqualTo("secret-hub-token");
    }

    [Test]
    [Arguments("Hub.NotFound")]
    [Arguments("Device.NotFound")]
    public async Task TestGetHub_NotFound(string problemType)
    {
        var client = ClientUtils.ApiClient(message => ClientUtils.RespondProblem(problemType, HttpStatusCode.NotFound));

        var hub = await client.GetHub(HubId);
        await Assert.That(hub.IsT1).IsTrue();
    }

    [Test]
    public async Task TestGetHub_Unauthenticated()
    {
        var client = ClientUtils.ApiClient(message =>
            ClientUtils.RespondProblem("Authentication.Error", HttpStatusCode.Unauthorized));

        var hub = await client.GetHub(HubId);
        await Assert.That(hub.IsT2).IsTrue();
    }

    [Test]
    public async Task TestGetHub_ServerError()
    {
        var client = ClientUtils.ApiClient(message =>
            ClientUtils.RespondProblem("Something.New", HttpStatusCode.InternalServerError));

        await Assert.That(async () => await client.GetHub(HubId)).Throws<OpenShockApiError>();
    }

    [Test]
    public async Task TestGetHubGateway()
    {
        HttpRequestMessage? request = null;
        var client = ClientUtils.ApiClient(message =>
        {
            request = message;
            return ClientUtils.RespondJsonFile("GetHubGateway/Success");
        });

        var gateway = await client.GetHubGateway(HubId);
        if (!gateway.IsT0) Assert.Fail("Failed to get hub gateway, not success");

        await Assert.That(request!.RequestUri!.AbsolutePath).IsEqualTo($"/1/devices/{HubId}/lcg");
        await Assert.That(gateway.AsT0.Value.Gateway).IsEqualTo("de1-gateway.openshock.app");
        await Assert.That(gateway.AsT0.Value.Country).IsEqualTo("DE");
    }

    [Test]
    [Arguments("Hub.NotFound")]
    [Arguments("Device.NotFound")]
    public async Task TestGetHubGateway_NotFound(string problemType)
    {
        var client = ClientUtils.ApiClient(message => ClientUtils.RespondProblem(problemType, HttpStatusCode.NotFound));

        var gateway = await client.GetHubGateway(HubId);
        await Assert.That(gateway.IsT1).IsTrue();
    }

    [Test]
    [Arguments("Hub.NotOnline")]
    [Arguments("Device.NotOnline")]
    public async Task TestGetHubGateway_Offline(string problemType)
    {
        var client = ClientUtils.ApiClient(message =>
            ClientUtils.RespondProblem(problemType, HttpStatusCode.PreconditionFailed));

        var gateway = await client.GetHubGateway(HubId);
        await Assert.That(gateway.IsT2).IsTrue();
    }

    [Test]
    public async Task TestGetHubGateway_Unauthenticated()
    {
        var client = ClientUtils.ApiClient(message =>
            ClientUtils.RespondProblem("Authentication.Error", HttpStatusCode.Unauthorized));

        var gateway = await client.GetHubGateway(HubId);
        await Assert.That(gateway.IsT3).IsTrue();
    }

    [Test]
    public async Task TestGetHubGateway_UnknownProblem()
    {
        var client = ClientUtils.ApiClient(message =>
            ClientUtils.RespondProblem("Something.New", HttpStatusCode.BadRequest));

        await Assert.That(async () => await client.GetHubGateway(HubId)).Throws<OpenShockApiError>();
    }

    [Test]
    public async Task TestGetHubGateway_NotAProblem()
    {
        var client = ClientUtils.ApiClient(message =>
            ClientUtils.RespondJson("<html>Bad Gateway</html>", HttpStatusCode.BadGateway, "text/html"));

        await Assert.That(async () => await client.GetHubGateway(HubId)).Throws<OpenShockApiError>();
    }

    [Test]
    public async Task TestGetHubGatewayV2()
    {
        HttpRequestMessage? request = null;
        var client = ClientUtils.ApiClient(message =>
        {
            request = message;
            return ClientUtils.RespondJsonFile("GetHubGatewayV2/Success");
        });

        // V2 is not wrapped in a BaseResponse, unlike V1
        var gateway = await client.GetHubGatewayV2(HubId);
        if (!gateway.IsT0) Assert.Fail("Failed to get hub gateway v2, not success");

        await Assert.That(request!.RequestUri!.AbsolutePath).IsEqualTo($"/2/devices/{HubId}/lcg");
        await Assert.That(gateway.AsT0.Value.Host).IsEqualTo("de1-gateway.openshock.app");
        await Assert.That(gateway.AsT0.Value.Port).IsEqualTo((ushort)8443);
        await Assert.That(gateway.AsT0.Value.PathPrefix).IsEqualTo("/gateway");
        await Assert.That(gateway.AsT0.Value.Country).IsEqualTo("DE");
    }

    [Test]
    [Arguments("Hub.NotFound")]
    [Arguments("Device.NotFound")]
    public async Task TestGetHubGatewayV2_NotFound(string problemType)
    {
        var client = ClientUtils.ApiClient(message => ClientUtils.RespondProblem(problemType, HttpStatusCode.NotFound));

        var gateway = await client.GetHubGatewayV2(HubId);
        await Assert.That(gateway.IsT1).IsTrue();
    }

    [Test]
    [Arguments("Hub.NotOnline")]
    [Arguments("Device.NotOnline")]
    public async Task TestGetHubGatewayV2_Offline(string problemType)
    {
        var client = ClientUtils.ApiClient(message =>
            ClientUtils.RespondProblem(problemType, HttpStatusCode.PreconditionFailed));

        var gateway = await client.GetHubGatewayV2(HubId);
        await Assert.That(gateway.IsT2).IsTrue();
    }

    [Test]
    public async Task TestGetHubGatewayV2_Unauthenticated()
    {
        var client = ClientUtils.ApiClient(message =>
            ClientUtils.RespondProblem("Authentication.Error", HttpStatusCode.Unauthorized));

        var gateway = await client.GetHubGatewayV2(HubId);
        await Assert.That(gateway.IsT3).IsTrue();
    }

    [Test]
    public async Task TestGetHubGatewayV2_UnknownProblem()
    {
        var client = ClientUtils.ApiClient(message =>
            ClientUtils.RespondProblem("Something.New", HttpStatusCode.BadRequest));

        await Assert.That(async () => await client.GetHubGatewayV2(HubId)).Throws<OpenShockApiError>();
    }
}
