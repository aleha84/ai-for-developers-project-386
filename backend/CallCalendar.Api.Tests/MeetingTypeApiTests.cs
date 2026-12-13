using System.Net;
using System.Net.Http.Json;
using System.Text.Json;

using CallCalendar.Dal.Abstractions;

using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Extensions.DependencyInjection;

namespace CallCalendar.Api.Tests;

public sealed class MeetingTypeApiTests
{
    private const string MeetingTypesPath = "/api/meeting-types";
    private const string AdminMeetingTypesPath = "/api/admin/meeting-types";
    private static readonly string[] OrderedTitles = ["Альфа", "Вега", "Бета", "Гамма"];

    [Fact]
    public async Task GetMeetingTypesReturnsEmptyArrayWhenCatalogIsEmpty()
    {
        using var factory = new WebApplicationFactory<Program>();
        using var client = factory.CreateClient();

        using var response = await client.GetAsync(MeetingTypesPath);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        using var body = JsonDocument.Parse(await response.Content.ReadAsStringAsync());
        Assert.Equal(JsonValueKind.Array, body.RootElement.ValueKind);
        Assert.Empty(body.RootElement.EnumerateArray());
    }

    [Fact]
    public async Task GetMeetingTypesReturnsOnlyActiveTypesInRequiredOrder()
    {
        using var factory = new WebApplicationFactory<Program>();
        var repository = factory.Services.GetRequiredService<IMeetingTypeRepository>();
        repository.Add("Бета", null, 30);
        repository.Add("Гамма", null, 90);
        repository.Add("Альфа", null, 15);
        repository.Add("Вега", null, 15);
        repository.Add("Скрытый", null, 15, isActive: false);

        using var client = factory.CreateClient();
        using var response = await client.GetAsync(MeetingTypesPath);
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);

        using var body = JsonDocument.Parse(await response.Content.ReadAsStringAsync());
        var items = body.RootElement.EnumerateArray().ToArray();

        Assert.Equal(
            OrderedTitles,
            items.Select(item => item.GetProperty("title").GetString()));
        Assert.All(
            items,
            item =>
            {
                Assert.False(item.TryGetProperty("isActive", out _));
                Assert.False(item.TryGetProperty("description", out _));
            });
    }

    [Fact]
    public async Task CreateMeetingTypeReturnsCreatedPublicTypeWithLocation()
    {
        using var factory = new WebApplicationFactory<Program>();
        using var client = factory.CreateClient();
        var clientProvidedId = Guid.NewGuid();

        using var response = await client.PostAsJsonAsync(
            AdminMeetingTypesPath,
            new
            {
                id = clientProvidedId,
                title = "  Консультация  ",
                description = "  Разберём задачу  ",
                durationMinutes = 45,
                isActive = false,
            });

        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        Assert.Equal(
            MeetingTypesPath,
            response.Headers.Location?.OriginalString);

        using var body = JsonDocument.Parse(await response.Content.ReadAsStringAsync());
        Assert.True(Guid.TryParse(body.RootElement.GetProperty("id").GetString(), out var createdId));
        Assert.NotEqual(clientProvidedId, createdId);
        Assert.Equal("Консультация", body.RootElement.GetProperty("title").GetString());
        Assert.Equal("Разберём задачу", body.RootElement.GetProperty("description").GetString());
        Assert.Equal(45, body.RootElement.GetProperty("durationMinutes").GetInt32());
        Assert.False(body.RootElement.TryGetProperty("isActive", out _));

        using var catalog = await client.GetAsync(MeetingTypesPath);
        using var catalogBody = JsonDocument.Parse(await catalog.Content.ReadAsStringAsync());
        Assert.Single(catalogBody.RootElement.EnumerateArray());
    }

    [Fact]
    public async Task CreateMeetingTypeOmitsEmptyDescription()
    {
        using var factory = new WebApplicationFactory<Program>();
        using var client = factory.CreateClient();

        using var response = await client.PostAsJsonAsync(
            AdminMeetingTypesPath,
            new
            {
                title = "Консультация",
                description = "   ",
                durationMinutes = 30,
            });

        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        using var body = JsonDocument.Parse(await response.Content.ReadAsStringAsync());
        Assert.False(body.RootElement.TryGetProperty("description", out _));
    }

    [Fact]
    public async Task CreateMeetingTypeReturnsValidationErrorsForInvalidFields()
    {
        using var factory = new WebApplicationFactory<Program>();
        using var client = factory.CreateClient();

        using var response = await client.PostAsJsonAsync(
            AdminMeetingTypesPath,
            new
            {
                title = "ab",
                description = new string('x', 501),
                durationMinutes = 20,
            });

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        Assert.Equal(
            "application/problem+json",
            response.Content.Headers.ContentType?.MediaType);

        using var body = JsonDocument.Parse(await response.Content.ReadAsStringAsync());
        var root = body.RootElement;
        Assert.Equal("validation_failed", root.GetProperty("code").GetString());
        Assert.False(string.IsNullOrWhiteSpace(root.GetProperty("traceId").GetString()));

        var fields = root.GetProperty("errors")
            .EnumerateArray()
            .Select(error => error.GetProperty("field").GetString())
            .ToArray();
        Assert.Contains("title", fields);
        Assert.Contains("description", fields);
        Assert.Contains("durationMinutes", fields);

        var durationError = root.GetProperty("errors")
            .EnumerateArray()
            .Single(error => error.GetProperty("field").GetString() == "durationMinutes");
        Assert.Contains(
            "Длительность",
            durationError.GetProperty("message").GetString(),
            StringComparison.Ordinal);
    }

    [Fact]
    public async Task CreateMeetingTypeReturnsConflictForDuplicateTitleIgnoringCase()
    {
        using var factory = new WebApplicationFactory<Program>();
        using var client = factory.CreateClient();

        using var created = await client.PostAsJsonAsync(
            AdminMeetingTypesPath,
            new { title = "Консультация", durationMinutes = 30 });
        Assert.Equal(HttpStatusCode.Created, created.StatusCode);

        using var response = await client.PostAsJsonAsync(
            AdminMeetingTypesPath,
            new { title = "  консультация  ", durationMinutes = 60 });

        Assert.Equal(HttpStatusCode.Conflict, response.StatusCode);
        using var body = JsonDocument.Parse(await response.Content.ReadAsStringAsync());
        Assert.Equal(
            "meeting_type_title_taken",
            body.RootElement.GetProperty("code").GetString());
        Assert.False(string.IsNullOrWhiteSpace(body.RootElement.GetProperty("traceId").GetString()));
    }

    [Fact]
    public async Task ParallelCreationOfSameTitleAddsExactlyOneMeetingType()
    {
        using var factory = new WebApplicationFactory<Program>();
        using var client = factory.CreateClient();

        var responses = await Task.WhenAll(
            client.PostAsJsonAsync(
                AdminMeetingTypesPath,
                new { title = "Консультация", durationMinutes = 30 }),
            client.PostAsJsonAsync(
                AdminMeetingTypesPath,
                new { title = "  консультация  ", durationMinutes = 60 }));

        try
        {
            Assert.Equal(
                1,
                responses.Count(response => response.StatusCode == HttpStatusCode.Created));
            var conflict = Assert.Single(
                responses,
                response => response.StatusCode == HttpStatusCode.Conflict);

            using var body = JsonDocument.Parse(await conflict.Content.ReadAsStringAsync());
            Assert.Equal(
                "meeting_type_title_taken",
                body.RootElement.GetProperty("code").GetString());

            var repository = factory.Services.GetRequiredService<IMeetingTypeRepository>();
            Assert.Single(repository.List());
        }
        finally
        {
            foreach (var response in responses)
            {
                response.Dispose();
            }
        }
    }

    [Fact]
    public async Task CreateMeetingTypeReturnsInvalidRequestForMalformedJson()
    {
        using var factory = new WebApplicationFactory<Program>();
        using var client = factory.CreateClient();
        using var content = new StringContent("{ not json", System.Text.Encoding.UTF8, "application/json");

        using var response = await client.PostAsync(AdminMeetingTypesPath, content);

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        Assert.Equal(
            "application/problem+json",
            response.Content.Headers.ContentType?.MediaType);

        using var body = JsonDocument.Parse(await response.Content.ReadAsStringAsync());
        Assert.Equal("invalid_request", body.RootElement.GetProperty("code").GetString());
        Assert.False(string.IsNullOrWhiteSpace(body.RootElement.GetProperty("traceId").GetString()));
    }

    [Fact]
    public async Task CreateMeetingTypeReturnsUnsupportedMediaTypeForWrongContentType()
    {
        using var factory = new WebApplicationFactory<Program>();
        using var client = factory.CreateClient();
        using var content = new StringContent("title=test", System.Text.Encoding.UTF8, "text/plain");

        using var response = await client.PostAsync(AdminMeetingTypesPath, content);

        Assert.Equal(HttpStatusCode.UnsupportedMediaType, response.StatusCode);
        Assert.Equal(
            "application/problem+json",
            response.Content.Headers.ContentType?.MediaType);

        using var body = JsonDocument.Parse(await response.Content.ReadAsStringAsync());
        Assert.Equal(
            "unsupported_media_type",
            body.RootElement.GetProperty("code").GetString());
        Assert.False(string.IsNullOrWhiteSpace(body.RootElement.GetProperty("traceId").GetString()));
    }

    [Fact]
    public async Task UnexpectedExceptionReturnsSafeProblemDetails()
    {
        using var factory = new ThrowingMeetingTypeServiceFactory();
        using var client = factory.CreateClient();

        using var response = await client.GetAsync(MeetingTypesPath);

        Assert.Equal(HttpStatusCode.InternalServerError, response.StatusCode);
        Assert.Equal(
            "application/problem+json",
            response.Content.Headers.ContentType?.MediaType);

        using var body = JsonDocument.Parse(await response.Content.ReadAsStringAsync());
        var root = body.RootElement;
        Assert.Equal("internal_error", root.GetProperty("code").GetString());
        Assert.False(string.IsNullOrWhiteSpace(root.GetProperty("traceId").GetString()));
        Assert.DoesNotContain("boom", root.GetProperty("detail").GetString(), StringComparison.OrdinalIgnoreCase);
    }

    [Theory]
    [InlineData(2, HttpStatusCode.BadRequest)]
    [InlineData(3, HttpStatusCode.Created)]
    [InlineData(100, HttpStatusCode.Created)]
    [InlineData(101, HttpStatusCode.BadRequest)]
    public async Task CreateMeetingTypeEnforcesTitleLengthAfterTrim(
        int length,
        HttpStatusCode expectedStatus)
    {
        using var factory = new WebApplicationFactory<Program>();
        using var client = factory.CreateClient();

        using var response = await client.PostAsJsonAsync(
            AdminMeetingTypesPath,
            new
            {
                title = $"  {new string('т', length)}  ",
                durationMinutes = 30,
            });

        Assert.Equal(expectedStatus, response.StatusCode);
        await AssertProblemDetailsAsync(response, expectedStatus);
    }

    [Theory]
    [InlineData(500, HttpStatusCode.Created)]
    [InlineData(501, HttpStatusCode.BadRequest)]
    public async Task CreateMeetingTypeEnforcesDescriptionLengthAfterTrim(
        int length,
        HttpStatusCode expectedStatus)
    {
        using var factory = new WebApplicationFactory<Program>();
        using var client = factory.CreateClient();

        using var response = await client.PostAsJsonAsync(
            AdminMeetingTypesPath,
            new
            {
                title = "Консультация",
                description = $"  {new string('о', length)}  ",
                durationMinutes = 30,
            });

        Assert.Equal(expectedStatus, response.StatusCode);
        await AssertProblemDetailsAsync(response, expectedStatus);
    }

    [Theory]
    [InlineData(15, HttpStatusCode.Created)]
    [InlineData(30, HttpStatusCode.Created)]
    [InlineData(45, HttpStatusCode.Created)]
    [InlineData(60, HttpStatusCode.Created)]
    [InlineData(90, HttpStatusCode.Created)]
    [InlineData(0, HttpStatusCode.BadRequest)]
    [InlineData(20, HttpStatusCode.BadRequest)]
    [InlineData(120, HttpStatusCode.BadRequest)]
    public async Task CreateMeetingTypeAcceptsOnlySupportedDurations(
        int durationMinutes,
        HttpStatusCode expectedStatus)
    {
        using var factory = new WebApplicationFactory<Program>();
        using var client = factory.CreateClient();

        using var response = await client.PostAsJsonAsync(
            AdminMeetingTypesPath,
            new { title = "Консультация", durationMinutes });

        Assert.Equal(expectedStatus, response.StatusCode);
        await AssertProblemDetailsAsync(response, expectedStatus);
    }

    [Fact]
    public async Task CreateMeetingTypeUnexpectedExceptionReturnsSafeProblemDetails()
    {
        using var factory = new ThrowingMeetingTypeServiceFactory();
        using var client = factory.CreateClient();

        using var response = await client.PostAsJsonAsync(
            AdminMeetingTypesPath,
            new { title = "Консультация", durationMinutes = 30 });

        Assert.Equal(HttpStatusCode.InternalServerError, response.StatusCode);
        Assert.Equal(
            "application/problem+json",
            response.Content.Headers.ContentType?.MediaType);

        using var body = JsonDocument.Parse(await response.Content.ReadAsStringAsync());
        var root = body.RootElement;
        Assert.Equal("internal_error", root.GetProperty("code").GetString());
        Assert.False(string.IsNullOrWhiteSpace(root.GetProperty("traceId").GetString()));
        Assert.DoesNotContain("boom", root.GetProperty("detail").GetString(), StringComparison.OrdinalIgnoreCase);
    }

    private static async Task AssertProblemDetailsAsync(
        HttpResponseMessage response,
        HttpStatusCode expectedStatus)
    {
        if (expectedStatus == HttpStatusCode.Created)
        {
            return;
        }

        Assert.Equal(
            "application/problem+json",
            response.Content.Headers.ContentType?.MediaType);

        using var body = JsonDocument.Parse(await response.Content.ReadAsStringAsync());
        var root = body.RootElement;
        Assert.Equal("validation_failed", root.GetProperty("code").GetString());
        Assert.False(string.IsNullOrWhiteSpace(root.GetProperty("traceId").GetString()));
        Assert.NotEmpty(root.GetProperty("errors").EnumerateArray());
    }
}
