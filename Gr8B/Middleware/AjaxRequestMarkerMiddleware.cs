using Microsoft.AspNetCore.Http;
using System.Threading.Tasks;
using Microsoft.Extensions.Logging;
using Gr8B.Extensions;

namespace Gr8B.Middleware
{
    public class AjaxRequestMarkerMiddleware
    {
        private readonly RequestDelegate _next;
        private readonly ILogger<AjaxRequestMarkerMiddleware> _logger;

        public AjaxRequestMarkerMiddleware(RequestDelegate next, ILogger<AjaxRequestMarkerMiddleware> logger)
        {
            _next = next;
            _logger = logger;
        }

        public async Task InvokeAsync(HttpContext context)
        {
            if (context.Request.IsAjaxRequest())
            {
                context.Items["IsAjax"] = true;
                _logger.LogInformation("📡 AJAX request: {Path}", context.Request.Path);
            }

            await _next(context);
        }
    }
}
