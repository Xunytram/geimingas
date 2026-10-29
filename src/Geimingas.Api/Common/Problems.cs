using Microsoft.AspNetCore.Http.HttpResults;

namespace Geimingas.Api.Common;

/// <summary>Shortcuts for problem-details responses with a Lithuanian explanation.</summary>
public static class Problems
{
    public static ProblemHttpResult Unauthorized(string detail) => Create(StatusCodes.Status401Unauthorized, detail);

    public static ProblemHttpResult Forbidden(string detail) => Create(StatusCodes.Status403Forbidden, detail);

    public static ProblemHttpResult Conflict(string detail) => Create(StatusCodes.Status409Conflict, detail);

    private static ProblemHttpResult Create(int statusCode, string detail) =>
        TypedResults.Problem(statusCode: statusCode, detail: detail);
}
