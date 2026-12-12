namespace CallCalendar.Api.Models;

/// <summary>Error code definition: HTTP status, stable title and safe detail.</summary>
/// <param name="Status">HTTP status code.</param>
/// <param name="Title">Stable short title.</param>
/// <param name="Detail">Safe human-readable explanation.</param>
public sealed record ProblemDefinition(int Status, string Title, string Detail);
