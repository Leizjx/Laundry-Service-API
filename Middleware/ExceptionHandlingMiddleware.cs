namespace LaundryServiceAPI.Middleware
{
    public sealed class ExceptionHandlingMiddleware(
        RequestDelegate next, ILogger<ExceptionHandlingMiddleware> logger)
    {
        public async Task InvokeAsync(HttpContext context)
        {
            try
            {
                await next(context);
            }
            catch (OperationCanceledException) when (context.RequestAborted.IsCancellationRequested)
            {
                throw;
            }
            catch (Exception exception)
            {
                logger.LogError(exception, "Request failed. TraceId: {TraceId}", context.TraceIdentifier);
                if (context.Response.HasStarted) throw;

                context.Response.Clear();
                context.Response.StatusCode = StatusCodes.Status500InternalServerError;
                await context.Response.WriteAsJsonAsync(new
                {
                    message = "Đã xảy ra lỗi hệ thống. Vui lòng thử lại sau.",
                    traceId = context.TraceIdentifier
                }, context.RequestAborted);
            }
        }
    }
}
