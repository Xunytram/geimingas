using System.Net;

namespace Geimingas.Api.Tests.Infrastructure;

public static class ProblemAssert
{
    /// <summary>Asserts the status code and that the body is an RFC 9457 problem document.</summary>
    public static void IsProblem(HttpResponseMessage response, HttpStatusCode expected)
    {
        Assert.Equal(expected, response.StatusCode);
        Assert.Equal("application/problem+json", response.Content.Headers.ContentType?.MediaType);
    }
}
