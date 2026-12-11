using System.Net;
using System.Net.Mime;
using System.Text;
using System.Text.Json;

namespace OpenShock.SDK.CSharp.Tests;

public static class ClientUtils
{
    private const string MockBasePath = "ApiMockResponses/"; 
    
    public static OpenShockApiClient ApiClient(Func<HttpRequestMessage, HttpResponseMessage> sendAsync)
    {
        var httpClient =
            new HttpClient(new HttpMessageHandlerStub((message, token) => Task.FromResult(sendAsync(message))))
            {
                BaseAddress = new Uri("http://localhost")
            };
        return new OpenShockApiClient(httpClient);
    }

    public static OpenShockApiClient ApiClient(Func<HttpRequestMessage, Task<HttpResponseMessage>> sendAsync)
    {
        var httpClient =
            new HttpClient(new HttpMessageHandlerStub((message, token) => sendAsync(message)))
            {
                BaseAddress = new Uri("http://localhost")
            };
        return new OpenShockApiClient(httpClient);
    }
    
    public static HttpResponseMessage RespondJson(string json, HttpStatusCode statusCode = HttpStatusCode.OK,
        string contentType = MediaTypeNames.Application.Json)
    {
        return new HttpResponseMessage(statusCode)
        {
            Content = new StringContent(json, Encoding.UTF8, contentType)
        };
    }

    public static HttpResponseMessage RespondProblem(string type, HttpStatusCode statusCode, Guid? shockerId = null)
    {
        var problem = new Dictionary<string, object?>
        {
            ["type"] = type,
            ["title"] = $"{type} title",
            ["status"] = (int)statusCode,
            ["detail"] = $"{type} detail",
            ["requestId"] = "test-request-id"
        };
        if (shockerId != null) problem["shockerId"] = shockerId;

        return RespondJson(JsonSerializer.Serialize(problem), statusCode, MediaTypeNames.Application.ProblemJson);
    }

    public static async Task<HttpResponseMessage> RespondJsonFile(string path,
        HttpStatusCode statusCode = HttpStatusCode.OK, string contentType = MediaTypeNames.Application.Json)
    {
        var fullPath = Path.Combine(MockBasePath, $"{path}.json");
        if(!File.Exists(fullPath)) throw new FileNotFoundException("File not found " + fullPath, fullPath);
        var fileContent = await File.ReadAllTextAsync(fullPath);
        return new HttpResponseMessage(statusCode)
        {
            Content = new StringContent(fileContent, Encoding.UTF8, contentType)
        };
    }
}