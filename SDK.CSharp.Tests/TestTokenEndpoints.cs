using System.Net;
using OpenShock.SDK.CSharp.Models;
using TUnit.Assertions;
using TUnit.Assertions.Extensions;
using TUnit.Core;

namespace OpenShock.SDK.CSharp.Tests;

public sealed class TestTokenEndpoints
{
    [Test]
    public async Task TestGetTokenSelf()
    {
        HttpRequestMessage? request = null;
        var client = ClientUtils.ApiClient(message =>
        {
            request = message;
            return ClientUtils.RespondJsonFile("GetTokenSelf/Success");
        });

        var tokenSelf = await client.GetTokenSelf();
        if (!tokenSelf.IsT0) Assert.Fail("Failed to get token self, not success");

        await Assert.That(request!.RequestUri!.AbsolutePath).IsEqualTo("/1/tokens/self");

        await Assert.That(tokenSelf.AsT0.Value.Name).IsEqualTo("Desktop");
        await Assert.That(tokenSelf.AsT0.Value.ValidUntil).IsNull();

        var permissions = tokenSelf.AsT0.Value.Permissions;

        await Assert.That(permissions.Contains(PermissionType.Shockers_Use)).IsTrue();
        await Assert.That(permissions.Contains(PermissionType.Usershares_Edit)).IsTrue();
        await Assert.That(permissions.Contains(PermissionType.Publicshares_Pause)).IsTrue();

        // Permissions this SDK version doesn't know about must not fail the whole response
        await Assert.That(permissions.Contains(PermissionType.Unknown)).IsTrue();
    }

    [Test]
    public async Task TestGetTokenSelf_Unauthenticated()
    {
        var client = ClientUtils.ApiClient(message =>
            ClientUtils.RespondProblem("Authentication.Error", HttpStatusCode.Unauthorized));

        var tokenSelf = await client.GetTokenSelf();
        await Assert.That(tokenSelf.IsT1).IsTrue();
    }

    [Test]
    public async Task TestGetTokenSelf_Problem()
    {
        var client = ClientUtils.ApiClient(message =>
            ClientUtils.RespondProblem("Token.NotApiToken", HttpStatusCode.Forbidden));

        var exception = await Assert.That(async () => await client.GetTokenSelf()).Throws<OpenShockApiError>();
        await Assert.That(exception!.ProblemDetails!.Type).IsEqualTo("Token.NotApiToken");
        await Assert.That(exception.ProblemDetails.RequestId).IsEqualTo("test-request-id");
    }

    [Test]
    public async Task TestGetTokenSelf_NotAProblem()
    {
        var client = ClientUtils.ApiClient(message =>
            ClientUtils.RespondJson("{}", HttpStatusCode.InternalServerError));

        var exception = await Assert.That(async () => await client.GetTokenSelf()).Throws<OpenShockApiError>();
        await Assert.That(exception!.ProblemDetails).IsNull();
    }
}
