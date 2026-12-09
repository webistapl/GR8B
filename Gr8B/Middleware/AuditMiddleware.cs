namespace Gr8B.Middleware
{
    using Microsoft.AspNetCore.Http;
    using System.Security.Claims;

    namespace Gr8B.Middleware
    {
        public class AuditContext
        {
            public long? CurrentUserId { get; set; }
            public DateTime Now => DateTime.UtcNow;
        }

        public class AuditMiddleware
        {
            private readonly RequestDelegate _next;

            public AuditMiddleware(RequestDelegate next)
            {
                _next = next;
            }

            public async Task InvokeAsync(HttpContext context)
            {
                var audit = new AuditContext();

                if (context.User.Identity?.IsAuthenticated == true)
                {
                    var userIdString = context.User.FindFirst(ClaimTypes.NameIdentifier)?.Value;
                    if (long.TryParse(userIdString, out var userId))
                    {
                        audit.CurrentUserId = userId;
                    }
                }

                context.Items["AuditContext"] = audit;
                await _next(context);
            }
        }
    }

}
