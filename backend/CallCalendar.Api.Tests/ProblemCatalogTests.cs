using CallCalendar.Api.Problems;

using Microsoft.AspNetCore.Http;

namespace CallCalendar.Api.Tests;

public sealed class ProblemCatalogTests
{
    public static TheoryData<string, int> BllErrorCodes => new()
    {
        { "validation_failed", StatusCodes.Status400BadRequest },
        { "meeting_type_not_found", StatusCodes.Status404NotFound },
        { "meeting_type_title_taken", StatusCodes.Status409Conflict },
        { "meeting_type_deleted", StatusCodes.Status409Conflict },
        { "slot_unavailable", StatusCodes.Status409Conflict },
        { "internal_error", StatusCodes.Status500InternalServerError },
    };

    [Theory]
    [MemberData(nameof(BllErrorCodes))]
    public void CatalogRegistersEveryBllErrorCode(string code, int expectedStatus)
    {
        Assert.Equal(expectedStatus, ProblemCatalog.Get(code).Status);
    }

    [Theory]
    [InlineData(StatusCodes.Status400BadRequest, "invalid_request")]
    [InlineData(StatusCodes.Status404NotFound, "not_found")]
    [InlineData(StatusCodes.Status405MethodNotAllowed, "method_not_allowed")]
    [InlineData(StatusCodes.Status415UnsupportedMediaType, "unsupported_media_type")]
    [InlineData(StatusCodes.Status500InternalServerError, "internal_error")]
    public void CodeForStatusIsConsistentWithCatalogStatuses(int status, string expectedCode)
    {
        var code = ProblemCatalog.CodeForStatus(status);

        Assert.Equal(expectedCode, code);
        Assert.Equal(status, ProblemCatalog.Get(code).Status);
    }

    [Fact]
    public void GetThrowsForUnknownCode()
    {
        Assert.Throws<InvalidOperationException>(
            () => ProblemCatalog.Get("not_registered_code"));
    }
}
