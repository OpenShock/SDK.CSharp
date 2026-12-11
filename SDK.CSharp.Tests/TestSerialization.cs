using System.Text.Json;
using OpenShock.SDK.CSharp.Hub.Utils;
using OpenShock.SDK.CSharp.Models;
using OpenShock.SDK.CSharp.Serialization;
using Semver;
using TUnit.Assertions;
using TUnit.Assertions.Extensions;
using TUnit.Core;

namespace OpenShock.SDK.CSharp.Tests;

public sealed class TestSerialization
{
    // Mirrors the options used by OpenShockApiClient
    private static readonly JsonSerializerOptions ApiOptions = new()
    {
        PropertyNameCaseInsensitive = true,
        Converters = { new PermissionTypeConverter(), new CustomJsonStringEnumConverter() }
    };

    [Test]
    public async Task TestPermissionType_RoundTrip()
    {
        foreach (var permission in Enum.GetValues<PermissionType>())
        {
            var json = JsonSerializer.Serialize(permission, ApiOptions);
            var deserialized = JsonSerializer.Deserialize<PermissionType>(json, ApiOptions);
            await Assert.That(deserialized).IsEqualTo(permission);
        }
    }

    [Test]
    public async Task TestPermissionType_WritesName()
    {
        await Assert.That(JsonSerializer.Serialize(PermissionType.Shockers_Use, ApiOptions))
            .IsEqualTo("\"shockers.use\"");
    }

    [Test]
    public async Task TestPermissionType_EveryValueHasBinding()
    {
        var permissions = Enum.GetValues<PermissionType>();
        await Assert.That(PermissionTypeBindings.PermissionTypeToName.Count).IsEqualTo(permissions.Length);
        await Assert.That(PermissionTypeBindings.NameToPermissionType.Count).IsEqualTo(permissions.Length);
    }

    [Test]
    public async Task TestPermissionType_UnknownName()
    {
        await Assert.That(JsonSerializer.Deserialize<PermissionType>("\"future.permission\"", ApiOptions))
            .IsEqualTo(PermissionType.Unknown);
    }

    [Test]
    public async Task TestPermissionType_NonString()
    {
        await Assert.That(() => JsonSerializer.Deserialize<PermissionType>("0", ApiOptions))
            .Throws<JsonException>();
    }

    [Test]
    public async Task TestEnumAsInteger()
    {
        await Assert.That(JsonSerializer.Serialize(ControlType.Shock, ApiOptions)).IsEqualTo("1");
        await Assert.That(JsonSerializer.Deserialize<ControlType>("2", ApiOptions)).IsEqualTo(ControlType.Vibrate);
    }

    [Test]
    public async Task TestEnumAsString()
    {
        await Assert.That(JsonSerializer.Serialize(RankType.Admin, ApiOptions)).IsEqualTo("\"Admin\"");
        await Assert.That(JsonSerializer.Deserialize<RankType>("\"Support\"", ApiOptions)).IsEqualTo(RankType.Support);
    }

    [Test]
    [Arguments("\"CaiXianlin\"", ShockerModelType.CaiXianlin)]
    [Arguments("\"PetTrainer\"", ShockerModelType.PetTrainer)]
    [Arguments("\"Petrainer998DR\"", ShockerModelType.Petrainer998DR)]
    [Arguments("\"SomeFutureModel\"", ShockerModelType.Unknown)]
    [Arguments("\"\"", ShockerModelType.Unknown)]
    public async Task TestUnknownEnumTypeConverter(string json, ShockerModelType expected)
    {
        var options = new JsonSerializerOptions { Converters = { new UnknownEnumTypeConverter<ShockerModelType>() } };
        await Assert.That(JsonSerializer.Deserialize<ShockerModelType>(json, options)).IsEqualTo(expected);
    }

    [Test]
    public async Task TestUnknownEnumTypeConverter_Write()
    {
        var options = new JsonSerializerOptions { Converters = { new UnknownEnumTypeConverter<ShockerModelType>() } };
        await Assert.That(JsonSerializer.Serialize(ShockerModelType.Petrainer998DR, options))
            .IsEqualTo("\"Petrainer998DR\"");
    }

    [Test]
    public async Task TestSemVersionJsonConverter_RoundTrip()
    {
        var options = new JsonSerializerOptions { Converters = { new SemVersionJsonConverter() } };

        var version = JsonSerializer.Deserialize<SemVersion>("\"1.2.3-beta.1+build.5\"", options);
        await Assert.That(version!.Major).IsEqualTo(1);
        await Assert.That(version.Minor).IsEqualTo(2);
        await Assert.That(version.Patch).IsEqualTo(3);
        await Assert.That(version.Prerelease).IsEqualTo("beta.1");
        await Assert.That(version.Metadata).IsEqualTo("build.5");

        // The default encoder escapes '+', so compare the round-tripped value rather than the raw string
        var roundTripped = JsonSerializer.Deserialize<SemVersion>(JsonSerializer.Serialize(version, options), options);
        await Assert.That(roundTripped).IsEqualTo(version);
    }
}
