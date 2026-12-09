using PrintStudio.Application.Common;
using PrintStudio.Domain.Common;
namespace PrintStudio.WebApi.Endpoints;

public sealed class ErrorHandlingMiddleware(RequestDelegate next)
{
    public async Task InvokeAsync(HttpContext context)
    {
        try
        {
            await next(context);
        }
        catch (DomainException ex)
        {
            await Problem(context, StatusCodes.Status422UnprocessableEntity, "Порушено бізнес-правило", ex.Message);
        }
        catch (ConcurrencyConflictException ex)
        {
            await Problem(context, StatusCodes.Status409Conflict, "Конфлікт змін", ex.Message);
        }
        catch (NotFoundException ex)
        {
            await Problem(context, StatusCodes.Status404NotFound, "Не знайдено", ex.Message);
        }
    }

    private static Task Problem(HttpContext context, int status, string title, string detail) =>
        Results.Problem(detail: detail, statusCode: status, title: title).ExecuteAsync(context);
}
