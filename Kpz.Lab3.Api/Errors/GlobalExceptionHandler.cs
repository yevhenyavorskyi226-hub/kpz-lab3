using Microsoft.AspNetCore.Diagnostics;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;

namespace Kpz.Lab3.Api.Errors;

/// <summary>
/// Перетворює винятки на відповіді ProblemDetails (RFC 9457). Відомі винятки предметної
/// області отримують свій код стану, решта — 500. Текст винятку потрапляє у відповідь
/// лише в Development; стек викликів не передається ніколи.
/// </summary>
public sealed class GlobalExceptionHandler(
    IProblemDetailsService problemDetails,
    IHostEnvironment env,
    ILogger<GlobalExceptionHandler> logger) : IExceptionHandler
{
    public async ValueTask<bool> TryHandleAsync(HttpContext context, Exception exception, CancellationToken ct)
    {
        var (status, title, detail) = exception switch
        {
            ConflictException e => (StatusCodes.Status409Conflict, e.Title, e.Message),
            BusinessRuleException e => (StatusCodes.Status422UnprocessableEntity, e.Title, e.Message),
            DbUpdateConcurrencyException => (StatusCodes.Status409Conflict,
                "Конфлікт паралельного редагування", "Запис змінив інший користувач. Оновіть дані й повторіть запит."),
            // Запасний шлях для гонки двох запитів: сервіс перевіряє унікальність заздалегідь,
            // але між перевіркою й INSERT інший запит міг встигнути вставити такий самий рядок.
            DbUpdateException { InnerException: SqlException { Number: 2601 or 2627 } } =>
                (StatusCodes.Status409Conflict, "Порушено унікальність", "Запис із такими даними вже існує."),
            BadHttpRequestException e => (e.StatusCode, "Некоректний запит", e.Message),
            OperationCanceledException when context.RequestAborted.IsCancellationRequested =>
                (499, "Запит скасовано клієнтом", null),
            _ => (StatusCodes.Status500InternalServerError, "Внутрішня помилка сервера", null),
        };

        if (status >= 500)
            logger.LogError(exception, "Необроблений виняток під час {Method} {Path}", context.Request.Method, context.Request.Path);
        else
            logger.LogInformation("Запит {Path} завершено з кодом {Status}: {Title}", context.Request.Path, status, title);

        // Повідомлення відомих винятків писали ми самі для клієнта; текст невідомого винятку
        // може містити внутрішні деталі (SQL, шляхи), тому показуємо його лише в Development.
        detail ??= env.IsDevelopment() ? exception.Message : null;

        context.Response.StatusCode = status;
        return await problemDetails.TryWriteAsync(new ProblemDetailsContext
        {
            HttpContext = context,
            Exception = exception,
            ProblemDetails = { Status = status, Title = title, Detail = detail },
        });
    }
}
