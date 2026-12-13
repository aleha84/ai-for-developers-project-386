namespace CallCalendar.Api.Models;

/// <summary>Request body for creating a booking.</summary>
/// <remarks>
/// Fields are nullable on purpose: a missing value must produce a field-level
/// <c>400 validation_failed</c> instead of an unreadable request. <c>start</c> stays a
/// string because <see cref="DateTimeOffset"/> binding would silently treat a moment
/// without an offset as the local time of the server.
/// </remarks>
/// <param name="TypeId">Selected meeting type identifier.</param>
/// <param name="Start">Booking start moment with an explicit offset.</param>
/// <param name="Name">Guest name.</param>
/// <param name="Email">Guest email.</param>
public sealed record CreateBookingRequest(
    string? TypeId,
    string? Start,
    string? Name,
    string? Email);
