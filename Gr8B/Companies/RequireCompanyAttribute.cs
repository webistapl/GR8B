using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Filters;

namespace Gr8B.Companies;

/// <summary>
/// Akcja działa wyłącznie w zweryfikowanym kontekście spółki. Odczyty (GET/HEAD) mogą użyć zapamiętanego
/// wyboru; zapisy wymagają jawnej spółki w żądaniu (pole __Company, nagłówek X-Company lub ?company=),
/// czyli tej, w której formularz został otwarty. Brak członkostwa = odmowa, bez spółki zastępczej.
/// </summary>
public sealed class RequireCompanyAttribute : TypeFilterAttribute
{
    public RequireCompanyAttribute() : base(typeof(RequireCompanyFilter)) { }
}

public sealed class RequireCompanyFilter : IAsyncActionFilter
{
    private readonly ICompanyContext _company;
    private readonly ILogger<RequireCompanyFilter> _logger;

    public RequireCompanyFilter(ICompanyContext company, ILogger<RequireCompanyFilter> logger)
    {
        _company = company;
        _logger = logger;
    }

    public async Task OnActionExecutionAsync(ActionExecutingContext context, ActionExecutionDelegate next)
    {
        var request = context.HttpContext.Request;
        var safe = HttpMethods.IsGet(request.Method) || HttpMethods.IsHead(request.Method);
        var result = await _company.ResolveAsync(allowRemembered: safe, context.HttpContext.RequestAborted);

        if (result.Resolved)
        {
            await next();
            return;
        }

        _logger.LogWarning("Odrzucono żądanie {Method} {Path}: kontekst spółki {Status} ({Source}, {Code})",
            request.Method, request.Path, result.Status, result.Source, result.RequestedCode);

        var selectable = result.Status == CompanyContextStatus.Missing
            || result.Source == CompanyContextSource.Remembered;
        if (safe && selectable)
        {
            context.Result = new RedirectToActionResult("Select", "Company",
                new { returnUrl = request.Path + request.QueryString });
        }
        else if (result.Status == CompanyContextStatus.Missing)
        {
            context.Result = new ContentResult
            {
                StatusCode = StatusCodes.Status400BadRequest,
                Content = "Brak kontekstu spółki. Odśwież stronę i wybierz spółkę."
            };
        }
        else
        {
            context.Result = new ContentResult
            {
                StatusCode = StatusCodes.Status403Forbidden,
                Content = "Brak dostępu do wskazanej spółki."
            };
        }
    }
}