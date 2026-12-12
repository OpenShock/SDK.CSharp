using Microsoft.Extensions.Logging;
using OpenShock.SDK.CSharp.Hub;
using OpenShock.SDK.CSharp.Models;
using Serilog;

namespace OpenShock.SDK.CSharp.Example.Http;

public sealed class HubDemo : IExample
{
    private readonly ExampleConfig _config;

    public HubDemo(ExampleConfig config)
    {
        _config = config;
    }


    public async Task Start()
    {
        var apiClient = new OpenShockApiClient(new ApiClientOptions
        {
            Token = _config.ApiToken
        });

        var openshockSignalrHub = new OpenShockHubClient();

        await openshockSignalrHub.Setup(new HubClientOptions
        {
            Token = _config.ApiToken,
            Server = _config.ApiUrl,
            ConfigureLogging = builder =>
            {
                builder.ClearProviders();
                builder.AddSerilog();
            }
        });
        
        using var onWelcomeSub = openshockSignalrHub.OnWelcome.Subscribe(async connectionId =>
        {
            Console.WriteLine($"OnWelcome to OpenShock Hub with connection ID: {connectionId}");
            await Task.Delay(10000);
        });
        
        using var onConnectedSub = openshockSignalrHub.OnConnected.Subscribe(hubId =>
        {
            Console.WriteLine($"OnConnected to OpenShock Hub with ID: {hubId}");
            return Task.CompletedTask;
        });
        
        using var onReconnected = openshockSignalrHub.OnReconnected.Subscribe(hubId =>
        {
            Console.WriteLine($"OnReconnected from OpenShock Hub with ID: {hubId}");
            return Task.CompletedTask;
        });
        
        using var onReconnectingSub = openshockSignalrHub.OnReconnecting.Subscribe(exception =>
        {
            Console.WriteLine($"OnReconnecting to OpenShock Hub due to: {exception?.Message}");
            return Task.CompletedTask;
        });
        
        
        using var onLogSub = openshockSignalrHub.OnLog.Subscribe(logEvent =>
        {
            Console.WriteLine($"OnLog: {logEvent}");
            return Task.CompletedTask;
        });
        
        using var onHubUpdateSub = openshockSignalrHub.OnHubUpdate.Subscribe(hubUpdateEventArgs =>
        {
            Console.WriteLine($"OnHubUpdate: {hubUpdateEventArgs}");
            return Task.CompletedTask;
        });
        
        using var onHubStatusSub = openshockSignalrHub.OnHubStatus.Subscribe(hubOnlineStates =>
        {
            Console.WriteLine($"OnHubStatus: {string.Join(", ", hubOnlineStates)}");
            return Task.CompletedTask;
        });
        
        await openshockSignalrHub.StartAsync();

        Console.WriteLine("OpenShock Hub client started. Press Enter to send a control command... type any character to exit.");
        while (true)
        {
            if(!string.IsNullOrWhiteSpace(Console.ReadLine()))
            {
                Console.WriteLine("Exiting OpenShock Hub demo.");
                break;
            }    
            
            await openshockSignalrHub.Control(_config.Shockers.Select(x => new Control
            {
                Id = x,
                Type = ControlType.Vibrate,
                Intensity = 50,
                Duration = 1000
            }));
        }
    }
}