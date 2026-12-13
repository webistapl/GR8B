using Gr8B.Companies;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Filters;

namespace Gr8B.Infrastructure;

/// <summary>Dane spółkowe bez zweryfikowanego kontekstu: 400 (brak spółki) albo 403 (brak dostępu), bez danych.</summary>
public sealed class CompanyContextExceptionFilter : IExceptionFilter
{
    private readonly ILogger<CompanyContextExceptionFilter> _logger;

    public CompanyContextExceptionFilter(ILogger<CompanyContextExceptionFilter> logger) => _logger = logger;

    public void OnException(ExceptionContext context)
    {
        if (context.Exception is not CompanyContextRequiredException ex)
            return;

        _logger.LogWarning("Odrzucono dostęp do danych spółkowych {Method} {Path}: {Status}",
            context.HttpContext.Request.Method, context.HttpContext.Request.Path, ex.Status);
        context.Result = new ContentResult
        {
            StatusCode = ex.Status == CompanyContextStatus.Missing ? StatusCodes.Status400BadRequest : StatusCodes.Status403Forbidden,
            ContentType = "text/plain; charset=utf-8",
            Content = ex.Message
        };
        context.ExceptionHandled = true;
    }
}