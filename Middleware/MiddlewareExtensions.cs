using Serilog;

namespace LaundryServiceAPI.Middleware
{
    public static class MiddlewareExtensions
    {
        public static IApplicationBuilder UseExceptionHandling(this IApplicationBuilder app) =>
            app.UseMiddleware<ExceptionHandlingMiddleware>();

        public static IApplicationBuilder UseRequestLogging(this IApplicationBuilder app) =>
            app.UseSerilogRequestLogging(options =>
                options.Logger = app.ApplicationServices.GetRequiredService<Serilog.ILogger>());
    }
}
