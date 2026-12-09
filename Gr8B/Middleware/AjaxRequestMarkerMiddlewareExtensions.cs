namespace Gr8B.Middleware
{
    using Microsoft.AspNetCore.Builder;

    namespace Gr8B.Middleware
    {
        public static class AjaxRequestMarkerMiddlewareExtensions
        {
            public static WebApplication UseAjaxRequestMarker(this WebApplication app)
            {
                app.UseMiddleware<AjaxRequestMarkerMiddleware>();
                return app;
            }
        }
    }

}
