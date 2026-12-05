using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Options;
using Tasked.Domain.Common;

namespace Tasked.Api.Http;

/// <summary>The <c>Result</c> → <c>IActionResult</c> mapper (TR-55).</summary>
internal static class ProblemResults
{
    public static IActionResult Problem(this ControllerBase controller, Error error) =>
        Problem(controller.HttpContext, Problems.From(error));

    public static IActionResult Problem(this ControllerBase controller, int status, string code, string detail) =>
        Problem(controller.HttpContext, Problems.Create(status, code, detail));

    public static ObjectResult Problem(HttpContext http, ProblemDetails problem)
    {
        var status = problem.Status ?? StatusCodes.Status500InternalServerError;
        var mapping = http.RequestServices.GetRequiredService<IOptions<ApiBehaviorOptions>>().Value.ClientErrorMapping;
        if (mapping.TryGetValue(status, out var data))
        {
            problem.Type ??= data.Link;
            problem.Title ??= data.Title;
        }

        Problems.Complete(new ProblemDetailsContext { HttpContext = http, ProblemDetails = problem });
        return new ObjectResult(problem)
        {
            StatusCode = status,
            ContentTypes = { Problems.ContentType },
        };
    }
}
