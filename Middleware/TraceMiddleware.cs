namespace WebApplication1.Middleware
{
    public class TraceMiddleware
    {
        private readonly RequestDelegate _next;
        public TraceMiddleware(RequestDelegate next)
        {
            _next = next;
        }
        public async Task InvokeAsync(HttpContext context)
        {
            string traceId = context.TraceIdentifier;
                        context.Response.Headers.Add("X-Trace-Id", traceId);
            await _next(context);
        }
    }
}
