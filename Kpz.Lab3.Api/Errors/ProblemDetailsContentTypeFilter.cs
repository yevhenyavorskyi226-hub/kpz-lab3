using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Filters;

namespace Kpz.Lab3.Api.Errors;

/// <summary>
/// [Produces("application/json")] на контролері перезаписує тип вмісту будь-якого ObjectResult,
/// зокрема Problem() і ValidationProblem(). Фільтр реєструється з Order = 1000, тож виконується
/// після [Produces] і повертає для ProblemDetails тип application/problem+json (RFC 9457).
/// </summary>
public sealed class ProblemDetailsContentTypeFilter : IResultFilter
{
    public void OnResultExecuting(ResultExecutingContext context)
    {
        if (context.Result is ObjectResult { Value: ProblemDetails } result)
        {
            result.ContentTypes.Clear();
            result.ContentTypes.Add("application/problem+json");
        }
    }

    public void OnResultExecuted(ResultExecutedContext context)
    {
    }
}
