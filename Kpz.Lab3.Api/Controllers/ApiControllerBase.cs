using Microsoft.AspNetCore.Mvc;

namespace Kpz.Lab3.Api.Controllers;

/// <summary>
/// Спільні налаштування контролерів: JSON, ProblemDetails і коди 401/403/500,
/// які може повернути будь-яка захищена дія.
/// </summary>
[ApiController]
[Route("api/v1/[controller]")]
[Produces("application/json")]
[ProducesResponseType<ProblemDetails>(StatusCodes.Status401Unauthorized, "application/problem+json")]
[ProducesResponseType<ProblemDetails>(StatusCodes.Status403Forbidden, "application/problem+json")]
[ProducesResponseType<ProblemDetails>(StatusCodes.Status500InternalServerError, "application/problem+json")]
public abstract class ApiControllerBase : ControllerBase
{
    protected ObjectResult NotFoundProblem(string detail)
        => Problem(statusCode: StatusCodes.Status404NotFound, title: "Ресурс не знайдено", detail: detail);
}
