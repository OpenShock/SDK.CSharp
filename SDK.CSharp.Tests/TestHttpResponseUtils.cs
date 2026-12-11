using System.Net;
using System.Net.Mime;
using System.Text.Json;
using OpenShock.SDK.CSharp.Utils;
using TUnit.Assertions;
using TUnit.Assertions.Extensions;
using TUnit.Core;

namespace OpenShock.SDK.CSharp.Tests;

public sealed class TestHttpResponseUtils
{
    // The API client always reads with case-insensitive options, the backend sends camelCase
    private static readonly JsonSerializerOptions CaseInsensitive = new() { PropertyNameCaseInsensitive = true };

    [Test]
    public async Task TestIsSuccess()
    {
        using var response = ClientUtils.RespondJson("{}");
        await Assert.That(response.IsSuccess()).IsTrue();
    }

    [Test]
    public async Task TestIsSuccess_NonJson()
    {
        using var response = ClientUtils.RespondJson("<html></html>", HttpStatusCode.OK, "text/html");
        await Assert.That(response.IsSuccess()).IsFalse();
    }

    [Test]
    public async Task TestIsSuccess_ErrorStatus()
    {
        using var response = ClientUtils.RespondJson("{}", HttpStatusCode.BadRequest);
        await Assert.That(response.IsSuccess()).IsFalse();
    }

    [Test]
    public async Task TestIsProblem()
    {
        using var response = ClientUtils.RespondProblem("Test", HttpStatusCode.BadRequest);
        await Assert.That(response.IsProblem()).IsTrue();
        await Assert.That(response.IsSuccess()).IsFalse();
    }

    [Test]
    public async Task TestIsProblem_PlainJson()
    {
        using var response = ClientUtils.RespondJson("{}", HttpStatusCode.BadRequest, MediaTypeNames.Application.Json);
        await Assert.That(response.IsProblem()).IsFalse();
    }

    [Test]
    public async Task TestReadBaseResponseAsJsonAsync()
    {
        using var response = ClientUtils.RespondJson("""{"message":"","data":42}""");
        await Assert.That(await response.Content.ReadBaseResponseAsJsonAsync<int>(jsonSerializerOptions: CaseInsensitive))
            .IsEqualTo(42);
    }

    [Test]
    public async Task TestReadBaseResponseAsJsonAsync_NullData()
    {
        using var response = ClientUtils.RespondJson("""{"message":"","data":null}""");
        await Assert.That(async () =>
                await response.Content.ReadBaseResponseAsJsonAsync<string>(jsonSerializerOptions: CaseInsensitive))
            .Throws<OpenShockSdkError>();
    }

    [Test]
    public async Task TestReadAsJsonAsync_NullBody()
    {
        using var response = ClientUtils.RespondJson("null");
        await Assert.That(async () => await response.Content.ReadAsJsonAsync<object>())
            .Throws<OpenShockSdkError>();
    }
}
