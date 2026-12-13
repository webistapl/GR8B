using Gr8B.Engine;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Filters;

namespace Gr8B.Infrastructure
{
    /// <summary>Brak konta lub powiązania z pracownikiem kończy się czytelną odmową 403, bez zapisu i bez wartości zastępczych.</summary>
    public sealed class ActorRequirementExceptionFilter : IExceptionFilter
    {
        private readonly ILogger<ActorRequirementExceptionFilter> _logger;

        public ActorRequirementExceptionFilter(ILogger<ActorRequirementExceptionFilter> logger) => _logger = logger;

        public void OnException(ExceptionContext context)
        {
            if (context.Exception is not ActorRequirementException ex)
                return;

            _logger.LogWarning("Odmowa operacji {Method} {Path}: {Reason}",
                context.HttpContext.Request.Method, context.HttpContext.Request.Path, ex.Message);

            var request = context.HttpContext.Request;
            var wantsJson = request.Headers.XRequestedWith == "XMLHttpRequest"
                || request.Headers.Accept.ToString().Contains("json", StringComparison.OrdinalIgnoreCase);
            context.Result = wantsJson
                ? new ObjectResult(new { error = ex.Message }) { StatusCode = StatusCodes.Status403Forbidden }
                : new ContentResult
                {
                    StatusCode = StatusCodes.Status403Forbidden,
                    ContentType = "text/plain; charset=utf-8",
                    Content = ex.Message
                };
            context.ExceptionHandled = true;
        }
    }
}