namespace CustomerOrderApi.Middleware
{
    public class TimingMiddleware
    {
        private readonly RequestDelegate _next;

        public TimingMiddleware(RequestDelegate next) => _next = next;

        public async Task Invoke(HttpContext context)
        {
            var watch = System.Diagnostics.Stopwatch.StartNew();
            await _next(context);
            watch.Stop();
            Console.WriteLine($"[TIMING] {context.Request.Path} обработан за {watch.ElapsedMilliseconds} мс");
        }
    }
}
