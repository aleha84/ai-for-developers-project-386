namespace CallCalendar.Api;

/// <summary>Response returned by the health endpoint.</summary>
/// <param name="Status">Service status.</param>
public sealed record HealthResponse(string Status);
