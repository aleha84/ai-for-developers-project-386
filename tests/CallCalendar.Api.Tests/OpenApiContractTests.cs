using System.Globalization;
using System.Net;

using Microsoft.AspNetCore.Mvc.Testing;

using NSwag;

namespace CallCalendar.Api.Tests;

public sealed class OpenApiContractTests : IClassFixture<WebApplicationFactory<Program>>
{
    private readonly HttpClient _client;

    public OpenApiContractTests(WebApplicationFactory<Program> factory)
    {
        _client = factory.CreateClient();
    }

    [Fact]
    public async Task GetHealthMatchesOpenApiContract()
    {
        using var response = await _client.GetAsync("/health");

        await AssertMatchesContractAsync("get", "/health", "200", response);
    }

    private static async Task AssertMatchesContractAsync(
        string method,
        string path,
        string statusCode,
        HttpResponseMessage response)
    {
        var documentPath = Path.Combine(AppContext.BaseDirectory, "openapi.yaml");
        var document = await OpenApiYamlDocument.FromFileAsync(documentPath);

        var operation = document.Operations.SingleOrDefault(
            candidate => string.Equals(candidate.Path, path, StringComparison.OrdinalIgnoreCase)
                && string.Equals(candidate.Method, method, StringComparison.OrdinalIgnoreCase));

        Assert.NotNull(operation);
        Assert.Equal(int.Parse(statusCode, CultureInfo.InvariantCulture), (int)response.StatusCode);

        var contractResponse = operation.Operation.ActualResponses[statusCode];
        var schema = contractResponse.Schema;

        Assert.NotNull(schema);
        Assert.Equal("application/json", response.Content.Headers.ContentType?.MediaType);

        var json = await response.Content.ReadAsStringAsync();
        var errors = schema.Validate(json);

        Assert.True(
            errors.Count == 0,
            string.Join(Environment.NewLine, errors.Select(error => error.ToString())));
    }
}
