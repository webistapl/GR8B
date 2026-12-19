using System.Security.Claims;
using Gr8B.Companies;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Filters;

namespace Gr8B.Security;

/// <summary>
/// Akcja wymaga prawa operacji w zweryfikowanej spółce żądania (domyślnie odmowa; rola Admin nie jest obejściem).
/// Spółka jest rozpoznawana jak w [RequireCompany] (zapisy wymagają jawnej spółki). Prawo jest sprawdzane w bazie
/// przy każdym żądaniu, więc cofnięcie działa od następnej operacji. Kod spoza katalogu to błąd programisty.
/// </summary>
[AttributeUsage(AttributeTargets.Class | AttributeTargets.Method, AllowMultiple = true)]
public sealed class RequireOperationRightAttribute : TypeFilterAttribute
{
    public RequireOperationRightAttribute(string right) : base(typeof(RequireOperationRightFilter))
    {
        if (!OperationRights.IsKnown(right))
            throw new ArgumentException($"Nieznane prawo operacji: {right}", nameof(right));
        Arguments = new object[] { right };
    }
}

public sealed class RequireOperationRightFilter : IAsyncActionFilter
{
    private readonly string _right;
    private readonly ICompanyContext _company;
    private readonly IOperationRightService _rights;
    private readonly ILogger<RequireOperationRightFilter> _logger;

    public RequireOperationRightFilter(string right, ICompanyContext company, IOperationRightService rights, ILogger<RequireOperationRightFilter> logger)
    {
        _right = right;
        _company = company;
        _rights = rights;
        _logger = logger;
    }

    public async Task OnActionExecutionAsync(ActionExecutingContext context, ActionExecutionDelegate next)
    {
        var http = context.HttpContext;
        var safe = HttpMethods.IsGet(http.Request.Method) || HttpMethods.IsHead(http.Request.Method);
        var result = await _company.ResolveAsync(allowRemembered: safe, http.RequestAborted);
        if (!result.Resolved)
        {
            context.Result = new ContentResult
            {
                StatusCode = result.Status == CompanyContextStatus.Missing ? StatusCodes.Status400BadRequest : StatusCodes.Status403Forbidden,
                Content = result.Status == CompanyContextStatus.Missing
                    ? "Brak kontekstu spółki. Odśwież stronę i wybierz spółkę." : "Brak dostępu do wskazanej spółki."
            };
            return;
        }

        var account = http.User.FindFirstValue(ClaimTypes.NameIdentifier);
        if (!await _rights.HasAsync(account, result.Company!.DataAreaId, _right, http.RequestAborted))
        {
            _logger.LogWarning("Odmowa prawa {Right} w spółce {Code}: {Method} {Path}", _right, result.Company.DataAreaId,
                http.Request.Method, http.Request.Path);
            context.Result = new ContentResult { StatusCode = StatusCodes.Status403Forbidden, Content = "Brak uprawnienia do tej operacji w wybranej spółce." };
            return;
        }
        await next();
    }
}
