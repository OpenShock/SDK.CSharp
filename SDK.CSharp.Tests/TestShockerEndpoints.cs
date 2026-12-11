using System.Net;
using System.Text.Json;
using OpenShock.SDK.CSharp.Models;
using TUnit.Assertions;
using TUnit.Assertions.Extensions;
using TUnit.Core;

namespace OpenShock.SDK.CSharp.Tests;

public sealed class TestShockerEndpoints
{
    private static readonly Guid ShockerId = Guid.Parse("d9267ca6-d69b-4b7a-b482-c455f75a4408");

    [Test]
    public async Task TestGetOwnShockers()
    {
        HttpRequestMessage? request = null;
        var client = ClientUtils.ApiClient(message =>
        {
            request = message;
            return ClientUtils.RespondJsonFile("GetOwnShockers/Success");
        });

        var ownShockers = await client.GetOwnShockers();
        if (!ownShockers.IsT0) Assert.Fail("Failed to get own shockers, not success");

        await Assert.That(request!.Method).IsEqualTo(HttpMethod.Get);
        await Assert.That(request.RequestUri!.AbsolutePath).IsEqualTo("/1/shockers/own");

        var hubs = ownShockers.AsT0.Value;
        await Assert.That(hubs.Length).IsEqualTo(2);
        await Assert.That(hubs[0].Name).IsEqualTo("Main");

        var shockers = hubs[0].Shockers.ToArray();
        await Assert.That(shockers.Length).IsEqualTo(2);
        await Assert.That(shockers[0].Id).IsEqualTo(ShockerId);
        await Assert.That(shockers[0].Name).IsEqualTo("Left Leg");
        await Assert.That(shockers[0].RfId).IsEqualTo((ushort)1337);
        await Assert.That(shockers[0].Model).IsEqualTo(ShockerModelType.CaiXianlin);
        await Assert.That(shockers[1].Model).IsEqualTo(ShockerModelType.Petrainer998DR);
    }

    [Test]
    public async Task TestGetOwnShockers_UnknownModel()
    {
        var client = ClientUtils.ApiClient(message => ClientUtils.RespondJsonFile("GetOwnShockers/Success"));

        var ownShockers = await client.GetOwnShockers();
        if (!ownShockers.IsT0) Assert.Fail("Failed to get own shockers, not success");

        // Models this SDK version doesn't know about must not fail the whole response
        var debugShocker = ownShockers.AsT0.Value[1].Shockers.Single(x => x.Name == "Debug 2");
        await Assert.That(debugShocker.Model).IsEqualTo(ShockerModelType.Unknown);
    }

    [Test]
    public async Task TestGetOwnShockers_Unauthenticated()
    {
        var client = ClientUtils.ApiClient(message =>
            ClientUtils.RespondProblem("Authentication.Error", HttpStatusCode.Unauthorized));

        var ownShockers = await client.GetOwnShockers();
        await Assert.That(ownShockers.IsT1).IsTrue();
    }

    [Test]
    public async Task TestGetOwnShockers_ServerError()
    {
        var client = ClientUtils.ApiClient(message =>
            ClientUtils.RespondJson("{}", HttpStatusCode.InternalServerError));

        await Assert.That(async () => await client.GetOwnShockers()).Throws<OpenShockApiError>();
    }

    [Test]
    public async Task TestGetSharedShockers()
    {
        HttpRequestMessage? request = null;
        var client = ClientUtils.ApiClient(message =>
        {
            request = message;
            return ClientUtils.RespondJsonFile("GetSharedShockers/Success");
        });

        var sharedShockers = await client.GetSharedShockers();
        if (!sharedShockers.IsT0) Assert.Fail("Failed to get shared shockers, not success");

        await Assert.That(request!.Method).IsEqualTo(HttpMethod.Get);
        await Assert.That(request.RequestUri!.AbsolutePath).IsEqualTo("/1/shockers/shared");

        var owners = sharedShockers.AsT0.Value;
        await Assert.That(owners.Length).IsEqualTo(1);
        await Assert.That(owners[0].Name).IsEqualTo("Friend");
        await Assert.That(owners[0].Devices.Count).IsEqualTo(1);

        var shocker = owners[0].Devices[0].Shockers.Single();
        await Assert.That(shocker.Name).IsEqualTo("Arm");
        await Assert.That(shocker.IsPaused).IsTrue();
        await Assert.That(shocker.Permissions.Vibrate).IsTrue();
        await Assert.That(shocker.Permissions.Sound).IsFalse();
        await Assert.That(shocker.Permissions.Shock).IsTrue();
        await Assert.That(shocker.Permissions.Live).IsTrue();
        await Assert.That(shocker.Limits.Intensity).IsEqualTo((byte?)50);
        await Assert.That(shocker.Limits.Duration).IsNull();
    }

    [Test]
    public async Task TestGetSharedShockers_Unauthenticated()
    {
        var client = ClientUtils.ApiClient(message =>
            ClientUtils.RespondProblem("Authentication.Error", HttpStatusCode.Unauthorized));

        var sharedShockers = await client.GetSharedShockers();
        await Assert.That(sharedShockers.IsT1).IsTrue();
    }

    [Test]
    public async Task TestControlShocker()
    {
        HttpRequestMessage? request = null;
        string? body = null;
        var client = ClientUtils.ApiClient(async message =>
        {
            request = message;
            body = await message.Content!.ReadAsStringAsync();
            return ClientUtils.RespondJson("""{"message":"Successfully sent control messages"}""");
        });

        var result = await client.ControlShocker(CreateControlRequest());
        await Assert.That(result.IsT0).IsTrue();

        await Assert.That(request!.Method).IsEqualTo(HttpMethod.Post);
        await Assert.That(request.RequestUri!.AbsolutePath).IsEqualTo("/2/shockers/control");

        using var json = JsonDocument.Parse(body!);
        await Assert.That(json.RootElement.GetProperty("customName").GetString()).IsEqualTo("Tests");

        var shock = json.RootElement.GetProperty("shocks")[0];
        await Assert.That(shock.GetProperty("id").GetGuid()).IsEqualTo(ShockerId);
        // ControlType is [EnumAsInteger], the backend expects a number here
        await Assert.That(shock.GetProperty("type").ValueKind).IsEqualTo(JsonValueKind.Number);
        await Assert.That(shock.GetProperty("type").GetInt32()).IsEqualTo((int)ControlType.Vibrate);
        await Assert.That(shock.GetProperty("intensity").GetInt32()).IsEqualTo(50);
        await Assert.That(shock.GetProperty("duration").GetInt32()).IsEqualTo(1000);
        await Assert.That(shock.GetProperty("exclusive").GetBoolean()).IsFalse();
    }

    [Test]
    public async Task TestControlShocker_NotFound()
    {
        var client = ClientUtils.ApiClient(message =>
            ClientUtils.RespondProblem("Shocker.Control.NotFound", HttpStatusCode.NotFound, ShockerId));

        var result = await client.ControlShocker(CreateControlRequest());
        await Assert.That(result.IsT1).IsTrue();
        await Assert.That(result.AsT1.Value).IsEqualTo(ShockerId);
    }

    [Test]
    public async Task TestControlShocker_Paused()
    {
        var client = ClientUtils.ApiClient(message =>
            ClientUtils.RespondProblem("Shocker.Control.Paused", HttpStatusCode.PreconditionFailed, ShockerId));

        var result = await client.ControlShocker(CreateControlRequest());
        await Assert.That(result.IsT2).IsTrue();
        await Assert.That(result.AsT2.Value).IsEqualTo(ShockerId);
    }

    [Test]
    public async Task TestControlShocker_NoPermission()
    {
        var client = ClientUtils.ApiClient(message =>
            ClientUtils.RespondProblem("Shocker.Control.NoPermission", HttpStatusCode.Forbidden, ShockerId));

        var result = await client.ControlShocker(CreateControlRequest());
        await Assert.That(result.IsT3).IsTrue();
        await Assert.That(result.AsT3.Value).IsEqualTo(ShockerId);
    }

    [Test]
    public async Task TestControlShocker_Unauthenticated()
    {
        var client = ClientUtils.ApiClient(message =>
            ClientUtils.RespondProblem("Authentication.Error", HttpStatusCode.Unauthorized));

        var result = await client.ControlShocker(CreateControlRequest());
        await Assert.That(result.IsT4).IsTrue();
    }

    [Test]
    public async Task TestControlShocker_UnknownProblem()
    {
        var client = ClientUtils.ApiClient(message =>
            ClientUtils.RespondProblem("Something.New", HttpStatusCode.BadRequest, ShockerId));

        await Assert.That(async () => await client.ControlShocker(CreateControlRequest()))
            .Throws<OpenShockApiError>();
    }

    [Test]
    public async Task TestControlShocker_NotAProblem()
    {
        var client = ClientUtils.ApiClient(message =>
            ClientUtils.RespondJson("<html>Bad Gateway</html>", HttpStatusCode.BadGateway, "text/html"));

        await Assert.That(async () => await client.ControlShocker(CreateControlRequest()))
            .Throws<OpenShockApiError>();
    }

    [Test]
    [Arguments(true)]
    [Arguments(false)]
    public async Task TestPauseShocker(bool paused)
    {
        HttpRequestMessage? request = null;
        string? body = null;
        var client = ClientUtils.ApiClient(async message =>
        {
            request = message;
            body = await message.Content!.ReadAsStringAsync();
            return ClientUtils.RespondJson($$"""{"message":"","data":{{(paused ? "true" : "false")}}}""");
        });

        var result = await client.PauseShocker(ShockerId, paused);
        if (!result.IsT0) Assert.Fail("Failed to pause shocker, not success");
        await Assert.That(result.AsT0.Value).IsEqualTo(paused);

        await Assert.That(request!.Method).IsEqualTo(HttpMethod.Post);
        await Assert.That(request.RequestUri!.AbsolutePath).IsEqualTo($"/1/shockers/{ShockerId}/pause");

        var pauseRequest = JsonSerializer.Deserialize<PauseRequest>(body!, JsonSerializerOptions.Web);
        await Assert.That(pauseRequest!.Pause).IsEqualTo(paused);
    }

    [Test]
    public async Task TestPauseShocker_NotFound()
    {
        var client = ClientUtils.ApiClient(message =>
            ClientUtils.RespondProblem("Shocker.NotFound", HttpStatusCode.NotFound));

        var result = await client.PauseShocker(ShockerId, true);
        await Assert.That(result.IsT1).IsTrue();
    }

    [Test]
    public async Task TestPauseShocker_UnknownProblem()
    {
        var client = ClientUtils.ApiClient(message =>
            ClientUtils.RespondProblem("Something.New", HttpStatusCode.BadRequest));

        var exception = await Assert.That(async () => await client.PauseShocker(ShockerId, true))
            .Throws<OpenShockApiError>();
        await Assert.That(exception!.ProblemDetails!.Type).IsEqualTo("Something.New");
    }

    [Test]
    public async Task TestPauseShocker_NotAProblem()
    {
        var client = ClientUtils.ApiClient(message =>
            ClientUtils.RespondJson("{}", HttpStatusCode.InternalServerError));

        await Assert.That(async () => await client.PauseShocker(ShockerId, true)).Throws<OpenShockApiError>();
    }

    private static ControlRequest CreateControlRequest() => new()
    {
        Shocks =
        [
            new Control
            {
                Id = ShockerId,
                Type = ControlType.Vibrate,
                Intensity = 50,
                Duration = 1000
            }
        ],
        CustomName = "Tests"
    };
}
