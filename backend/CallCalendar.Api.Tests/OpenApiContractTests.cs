using System.Globalization;
using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using System.Text.RegularExpressions;

using CallCalendar.Dal.Abstractions;
using CallCalendar.Dal.Models;

using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Extensions.DependencyInjection;

using NSwag;

namespace CallCalendar.Api.Tests;

public sealed class OpenApiContractTests
{
    private const string MeetingTypesPath = "/api/meeting-types";
    private const string AdminMeetingTypesPath = "/api/admin/meeting-types";
    private const string BookingWindowPath = "/api/booking-window";
    private const string AvailabilityPath = "/api/availability";
    private const string BookingsPath = "/api/bookings";
    private const string AdminBookingsPath = "/api/admin/bookings";
    private static readonly DateTimeOffset AvailabilityClock = new(
        2026,
        12,
        13,
        0,
        0,
        0,
        TimeSpan.Zero);

    [Fact]
    public async Task GetHealthMatchesOpenApiContract()
    {
        using var factory = new WebApplicationFactory<Program>();
        using var client = factory.CreateClient();

        using var response = await client.GetAsync("/health");

        await AssertMatchesContractAsync("get", "/health", "200", response);
    }

    [Fact]
    public async Task ListMeetingTypesMatchesOpenApiContract()
    {
        using var factory = new WebApplicationFactory<Program>();
        var repository = factory.Services.GetRequiredService<IMeetingTypeRepository>();
        repository.TryAdd(new MeetingTypeRecord(
            Guid.NewGuid(),
            "Консультация",
            "Описание",
            30,
            true));

        using var client = factory.CreateClient();
        using var response = await client.GetAsync(MeetingTypesPath);

        await AssertMatchesContractAsync("get", MeetingTypesPath, "200", response);
    }

    [Fact]
    public async Task GetBookingWindowMatchesOpenApiContract()
    {
        using var factory = new WebApplicationFactory<Program>();
        using var client = factory.CreateClient();

        using var response = await client.GetAsync(BookingWindowPath);

        await AssertMatchesContractAsync("get", BookingWindowPath, "200", response);
    }

    [Fact]
    public async Task GetBookingWindowUnexpectedErrorMatchesOpenApiContract()
    {
        using var factory = new ThrowingBookingWindowServiceFactory();
        using var client = factory.CreateClient();

        using var response = await client.GetAsync(BookingWindowPath);

        await AssertMatchesContractAsync("get", BookingWindowPath, "500", response);

        using var body = JsonDocument.Parse(await response.Content.ReadAsStringAsync());
        Assert.Equal("internal_error", body.RootElement.GetProperty("code").GetString());
        AssertMatchesTraceId(body.RootElement.GetProperty("traceId").GetString());
    }

    [Fact]
    public async Task GetAvailabilityMatchesOpenApiContract()
    {
        using var factory = new FixedTimeFactory(AvailabilityClock);
        var repository = factory.Services.GetRequiredService<IMeetingTypeRepository>();
        var record = new MeetingTypeRecord(
            Guid.NewGuid(),
            "Консультация",
            null,
            30,
            true);
        repository.TryAdd(record);

        using var client = factory.CreateClient();
        using var response = await client.GetAsync(
            $"{AvailabilityPath}?meetingTypeId={record.Id}&date=2026-12-14");

        await AssertMatchesContractAsync("get", AvailabilityPath, "200", response);
    }

    [Fact]
    public async Task GetAvailabilityValidationErrorMatchesOpenApiContract()
    {
        using var factory = new FixedTimeFactory(AvailabilityClock);
        using var client = factory.CreateClient();

        using var response = await client.GetAsync(
            $"{AvailabilityPath}?meetingTypeId={Guid.NewGuid()}&date=2026-12-32");

        await AssertMatchesContractAsync("get", AvailabilityPath, "400", response);

        using var body = JsonDocument.Parse(await response.Content.ReadAsStringAsync());
        Assert.Equal("validation_failed", body.RootElement.GetProperty("code").GetString());
        AssertMatchesTraceId(body.RootElement.GetProperty("traceId").GetString());
        Assert.NotEmpty(body.RootElement.GetProperty("errors").EnumerateArray());
    }

    [Fact]
    public async Task GetAvailabilityNotFoundMatchesOpenApiContract()
    {
        using var factory = new FixedTimeFactory(AvailabilityClock);
        using var client = factory.CreateClient();

        using var response = await client.GetAsync(
            $"{AvailabilityPath}?meetingTypeId={Guid.NewGuid()}&date=2026-12-14");

        await AssertMatchesContractAsync("get", AvailabilityPath, "404", response);

        using var body = JsonDocument.Parse(await response.Content.ReadAsStringAsync());
        Assert.Equal(
            "meeting_type_not_found",
            body.RootElement.GetProperty("code").GetString());
        AssertMatchesTraceId(body.RootElement.GetProperty("traceId").GetString());
    }

    [Fact]
    public async Task CreateMeetingTypeMatchesOpenApiContract()
    {
        using var factory = new WebApplicationFactory<Program>();
        using var client = factory.CreateClient();

        using var response = await client.PostAsJsonAsync(
            AdminMeetingTypesPath,
            new { title = "Консультация", durationMinutes = 30 });

        var contractResponse = await AssertMatchesContractAsync(
            "post",
            AdminMeetingTypesPath,
            "201",
            response);

        Assert.True(contractResponse.Headers.TryGetValue("location", out var locationHeader));
        Assert.True(Assert.IsType<OpenApiHeader>(locationHeader).IsRequired);
        Assert.True(response.Headers.Contains("Location"));
        Assert.Equal(
            MeetingTypesPath,
            response.Headers.Location?.OriginalString);
    }

    [Fact]
    public async Task CreateMeetingTypeValidationErrorMatchesOpenApiContract()
    {
        using var factory = new WebApplicationFactory<Program>();
        using var client = factory.CreateClient();

        using var response = await client.PostAsJsonAsync(
            AdminMeetingTypesPath,
            new { title = "ab", durationMinutes = 20 });

        await AssertMatchesContractAsync("post", AdminMeetingTypesPath, "400", response);

        using var body = JsonDocument.Parse(await response.Content.ReadAsStringAsync());
        Assert.Equal("validation_failed", body.RootElement.GetProperty("code").GetString());
        AssertMatchesTraceId(body.RootElement.GetProperty("traceId").GetString());
        Assert.NotEmpty(body.RootElement.GetProperty("errors").EnumerateArray());
    }

    [Fact]
    public async Task CreateMeetingTypeDuplicateTitleMatchesOpenApiContract()
    {
        using var factory = new WebApplicationFactory<Program>();
        using var client = factory.CreateClient();

        using var created = await client.PostAsJsonAsync(
            AdminMeetingTypesPath,
            new { title = "Консультация", durationMinutes = 30 });
        Assert.Equal(HttpStatusCode.Created, created.StatusCode);

        using var response = await client.PostAsJsonAsync(
            AdminMeetingTypesPath,
            new { title = "  КОНСУЛЬТАЦИЯ  ", durationMinutes = 60 });

        await AssertMatchesContractAsync("post", AdminMeetingTypesPath, "409", response);

        using var body = JsonDocument.Parse(await response.Content.ReadAsStringAsync());
        Assert.Equal(
            "meeting_type_title_taken",
            body.RootElement.GetProperty("code").GetString());
        AssertMatchesTraceId(body.RootElement.GetProperty("traceId").GetString());
    }

    [Fact]
    public async Task CreateMeetingTypeInvalidRequestBodyMatchesOpenApiContract()
    {
        using var factory = new WebApplicationFactory<Program>();
        using var client = factory.CreateClient();
        using var content = new StringContent("{ not json", System.Text.Encoding.UTF8, "application/json");

        using var response = await client.PostAsync(AdminMeetingTypesPath, content);

        await AssertMatchesContractAsync("post", AdminMeetingTypesPath, "400", response);

        using var body = JsonDocument.Parse(await response.Content.ReadAsStringAsync());
        Assert.Equal("invalid_request", body.RootElement.GetProperty("code").GetString());
        AssertMatchesTraceId(body.RootElement.GetProperty("traceId").GetString());
    }

    [Fact]
    public async Task CreateMeetingTypeUnsupportedMediaTypeMatchesOpenApiContract()
    {
        using var factory = new WebApplicationFactory<Program>();
        using var client = factory.CreateClient();
        using var content = new StringContent("title=test", System.Text.Encoding.UTF8, "text/plain");

        using var response = await client.PostAsync(AdminMeetingTypesPath, content);

        await AssertMatchesContractAsync("post", AdminMeetingTypesPath, "415", response);

        using var body = JsonDocument.Parse(await response.Content.ReadAsStringAsync());
        Assert.Equal(
            "unsupported_media_type",
            body.RootElement.GetProperty("code").GetString());
        AssertMatchesTraceId(body.RootElement.GetProperty("traceId").GetString());
    }

    [Fact]
    public async Task CreateMeetingTypeUnexpectedErrorMatchesOpenApiContract()
    {
        using var factory = new ThrowingMeetingTypeServiceFactory();
        using var client = factory.CreateClient();

        using var response = await client.PostAsJsonAsync(
            AdminMeetingTypesPath,
            new { title = "Консультация", durationMinutes = 30 });

        await AssertMatchesContractAsync("post", AdminMeetingTypesPath, "500", response);

        using var body = JsonDocument.Parse(await response.Content.ReadAsStringAsync());
        Assert.Equal("internal_error", body.RootElement.GetProperty("code").GetString());
        AssertMatchesTraceId(body.RootElement.GetProperty("traceId").GetString());
    }

    [Fact]
    public async Task CreateBookingMatchesOpenApiContract()
    {
        using var factory = new FixedTimeFactory(AvailabilityClock);
        var repository = factory.Services.GetRequiredService<IMeetingTypeRepository>();
        var record = new MeetingTypeRecord(
            Guid.NewGuid(),
            "Консультация",
            null,
            30,
            true);
        repository.TryAdd(record);

        using var client = factory.CreateClient();
        using var response = await client.PostAsJsonAsync(
            BookingsPath,
            new
            {
                typeId = record.Id,
                start = "2026-12-14T07:00:00Z",
                name = "Иван",
                email = "ivan@example.com",
            });

        var contractResponse = await AssertMatchesContractAsync(
            "post",
            BookingsPath,
            "201",
            response);

        Assert.True(contractResponse.Headers.TryGetValue("location", out var locationHeader));
        Assert.True(Assert.IsType<OpenApiHeader>(locationHeader).IsRequired);
        Assert.Equal(BookingsPath, response.Headers.Location?.OriginalString);
    }

    [Fact]
    public async Task CreateBookingValidationErrorMatchesOpenApiContract()
    {
        using var factory = new FixedTimeFactory(AvailabilityClock);
        using var client = factory.CreateClient();

        using var response = await client.PostAsJsonAsync(
            BookingsPath,
            new
            {
                typeId = Guid.NewGuid(),
                start = "2026-12-14T10:00:00",
                name = "a",
                email = "ivan@example",
            });

        await AssertMatchesContractAsync("post", BookingsPath, "400", response);

        using var body = JsonDocument.Parse(await response.Content.ReadAsStringAsync());
        Assert.Equal("validation_failed", body.RootElement.GetProperty("code").GetString());
        AssertMatchesTraceId(body.RootElement.GetProperty("traceId").GetString());
        Assert.NotEmpty(body.RootElement.GetProperty("errors").EnumerateArray());
    }

    [Fact]
    public async Task CreateBookingInvalidRequestBodyMatchesOpenApiContract()
    {
        using var factory = new FixedTimeFactory(AvailabilityClock);
        using var client = factory.CreateClient();
        using var content = new StringContent("{ not json", System.Text.Encoding.UTF8, "application/json");

        using var response = await client.PostAsync(BookingsPath, content);

        await AssertMatchesContractAsync("post", BookingsPath, "400", response);

        using var body = JsonDocument.Parse(await response.Content.ReadAsStringAsync());
        Assert.Equal("invalid_request", body.RootElement.GetProperty("code").GetString());
        AssertMatchesTraceId(body.RootElement.GetProperty("traceId").GetString());
    }

    [Fact]
    public async Task CreateBookingDeletedMeetingTypeMatchesOpenApiContract()
    {
        using var factory = new FixedTimeFactory(AvailabilityClock);
        var repository = factory.Services.GetRequiredService<IMeetingTypeRepository>();
        var record = new MeetingTypeRecord(
            Guid.NewGuid(),
            "Консультация",
            null,
            30,
            false);
        repository.TryAdd(record);

        using var client = factory.CreateClient();
        using var response = await client.PostAsJsonAsync(
            BookingsPath,
            new
            {
                typeId = record.Id,
                start = "2026-12-14T07:00:00Z",
                name = "Иван",
                email = "ivan@example.com",
            });

        await AssertMatchesContractAsync("post", BookingsPath, "409", response);

        using var body = JsonDocument.Parse(await response.Content.ReadAsStringAsync());
        Assert.Equal(
            "meeting_type_deleted",
            body.RootElement.GetProperty("code").GetString());
        AssertMatchesTraceId(body.RootElement.GetProperty("traceId").GetString());
    }

    [Fact]
    public async Task CreateBookingSlotUnavailableMatchesOpenApiContract()
    {
        using var factory = new FixedTimeFactory(AvailabilityClock);
        var repository = factory.Services.GetRequiredService<IMeetingTypeRepository>();
        var record = new MeetingTypeRecord(
            Guid.NewGuid(),
            "Консультация",
            null,
            30,
            true);
        repository.TryAdd(record);

        using var client = factory.CreateClient();
        var body = new
        {
            typeId = record.Id,
            start = "2026-12-14T07:00:00Z",
            name = "Иван",
            email = "ivan@example.com",
        };

        using var created = await client.PostAsJsonAsync(BookingsPath, body);
        Assert.Equal(HttpStatusCode.Created, created.StatusCode);

        using var response = await client.PostAsJsonAsync(BookingsPath, body);

        await AssertMatchesContractAsync("post", BookingsPath, "409", response);

        using var problem = JsonDocument.Parse(await response.Content.ReadAsStringAsync());
        Assert.Equal(
            "slot_unavailable",
            problem.RootElement.GetProperty("code").GetString());
        AssertMatchesTraceId(problem.RootElement.GetProperty("traceId").GetString());
    }

    [Fact]
    public async Task CreateBookingUnsupportedMediaTypeMatchesOpenApiContract()
    {
        using var factory = new FixedTimeFactory(AvailabilityClock);
        using var client = factory.CreateClient();
        using var content = new StringContent("typeId=1", System.Text.Encoding.UTF8, "text/plain");

        using var response = await client.PostAsync(BookingsPath, content);

        await AssertMatchesContractAsync("post", BookingsPath, "415", response);

        using var body = JsonDocument.Parse(await response.Content.ReadAsStringAsync());
        Assert.Equal(
            "unsupported_media_type",
            body.RootElement.GetProperty("code").GetString());
        AssertMatchesTraceId(body.RootElement.GetProperty("traceId").GetString());
    }

    [Fact]
    public async Task CreateBookingUnexpectedErrorMatchesOpenApiContract()
    {
        using var factory = new ThrowingBookingServiceFactory();
        using var client = factory.CreateClient();

        using var response = await client.PostAsJsonAsync(
            BookingsPath,
            new
            {
                typeId = Guid.NewGuid(),
                start = "2026-12-14T07:00:00Z",
                name = "Иван",
                email = "ivan@example.com",
            });

        await AssertMatchesContractAsync("post", BookingsPath, "500", response);

        using var body = JsonDocument.Parse(await response.Content.ReadAsStringAsync());
        Assert.Equal("internal_error", body.RootElement.GetProperty("code").GetString());
        AssertMatchesTraceId(body.RootElement.GetProperty("traceId").GetString());
    }

    [Fact]
    public async Task ListAdminBookingsMatchesOpenApiContract()
    {
        using var factory = new WebApplicationFactory<Program>();
        var meetingTypes = factory.Services.GetRequiredService<IMeetingTypeRepository>();
        var bookings = factory.Services.GetRequiredService<IBookingRepository>();
        var record = new MeetingTypeRecord(
            Guid.NewGuid(),
            "Консультация",
            null,
            30,
            true);
        meetingTypes.TryAdd(record);
        bookings.Add(new BookingRecord(
            Guid.NewGuid(),
            record.Id,
            new DateTimeOffset(2026, 12, 14, 7, 0, 0, TimeSpan.Zero),
            "Иван",
            "ivan@example.com"));

        using var client = factory.CreateClient();
        using var response = await client.GetAsync(AdminBookingsPath);

        await AssertMatchesContractAsync("get", AdminBookingsPath, "200", response);
    }

    [Fact]
    public async Task ListAdminBookingsEmptyCollectionMatchesOpenApiContract()
    {
        using var factory = new WebApplicationFactory<Program>();
        using var client = factory.CreateClient();

        using var response = await client.GetAsync(AdminBookingsPath);

        await AssertMatchesContractAsync("get", AdminBookingsPath, "200", response);

        using var body = JsonDocument.Parse(await response.Content.ReadAsStringAsync());
        Assert.Equal(JsonValueKind.Array, body.RootElement.ValueKind);
        Assert.Empty(body.RootElement.EnumerateArray());
    }

    [Fact]
    public async Task ListAdminBookingsUnexpectedErrorMatchesOpenApiContract()
    {
        using var factory = new ThrowingBookingServiceFactory();
        using var client = factory.CreateClient();

        using var response = await client.GetAsync(AdminBookingsPath);

        await AssertMatchesContractAsync("get", AdminBookingsPath, "500", response);

        using var body = JsonDocument.Parse(await response.Content.ReadAsStringAsync());
        Assert.Equal("internal_error", body.RootElement.GetProperty("code").GetString());
        AssertMatchesTraceId(body.RootElement.GetProperty("traceId").GetString());
    }

    private static void AssertMatchesTraceId(string? traceId)
    {
        Assert.NotNull(traceId);
        Assert.Matches(new Regex("^[0-9a-f]{32}$", RegexOptions.CultureInvariant), traceId);
    }

    private static async Task<OpenApiResponse> AssertMatchesContractAsync(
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
        Assert.NotNull(contractResponse.Content);
        var contractMediaType = Assert.Single(contractResponse.Content);
        Assert.NotNull(contractMediaType.Value.Schema);

        Assert.Equal(
            contractMediaType.Key,
            response.Content.Headers.ContentType?.MediaType);

        var json = await response.Content.ReadAsStringAsync();
        var errors = contractMediaType.Value.Schema.Validate(json);

        Assert.True(
            errors.Count == 0,
            string.Join(Environment.NewLine, errors.Select(error => error.ToString())));

        return contractResponse;
    }
}
