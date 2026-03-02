using Microsoft.AspNetCore.Builder;

namespace DotWatch.AspNetCore;

public static class ApplicationBuilderExtensions
{
    public static IApplicationBuilder UseDotWatch(this IApplicationBuilder app)
    {
        return app.UseMiddleware<DotWatchMiddleware>();
    }
}
