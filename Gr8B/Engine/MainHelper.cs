namespace Gr8B.Engine
{
    public class MainHelper
    {
        public class ExceptionMiddleware
        {
            private readonly RequestDelegate _next;
            private readonly ILogger<ExceptionMiddleware> _logger;
            private readonly IHostEnvironment _env;

            public ExceptionMiddleware(RequestDelegate next, ILogger<ExceptionMiddleware> logger, IHostEnvironment env)
            {
                _next = next;
                _logger = logger;
                _env = env;
            }

            public async Task InvokeAsync(HttpContext context)
            {
                try
                {
                    await _next(context); // Przejdź dalej
                }
                catch (Exception ex)
                {
                    _logger.LogError(ex, "Nieobsłużony wyjątek.");
                    context.Response.Redirect("/Home/Error");
                }
            }
        }

    }
}
