using uTPro.Feature.GeoLocation.Extensions;
using uTPro.Foundation.Middleware;
using WebMarkupMin.AspNetCoreLatest;

namespace uTPro.Project.Web.Startup;

/// <summary>
/// Middleware pipeline configuration: frontend caching, static files, compression,
/// Umbraco routing. Security headers (incl. HSTS and cross-domain backoffice preview)
/// are owned by <see cref="SecurityHeadersMiddleware"/>, self-registered via its composer
/// and driven per-site by the GlobalSecurityHeadersSettings node (appsettings fallback).
/// </summary>
public static class PipelineSetup
{
    public static WebApplication ConfigurePipeline(this WebApplication app)
    {
        // Must run first: rewrites RemoteIpAddress/scheme from X-Forwarded-* so everything
        // downstream (HTTPS redirect, rate limiting, logging) sees the real client.
        app.UseForwardedHeadersIfEnabled();

        app.UseFrontendCaching();
        app.UseHttpsRedirection();

        app.UseStatusCodePagesWithReExecute("/error/{0}");
        app.UseAssetCaching();
        app.UseWebOptimizer();
        app.UseStaticFilesWithCaching();
        app.UseWebMarkupMin();
        app.UseOutputCache();
        app.UseCookiePolicy();
        app.UseGeoLocationDetection();
        app.UseInitMiddleware();
        app.ConfigureUmbracoPipeline();
        app.MapControllers();

        return app;
    }

    // Browser cache hint for rendered HTML pages (not backoffice, not static files).
    // Security headers themselves are handled by SecurityHeadersMiddleware.
    private static void UseFrontendCaching(this WebApplication app)
    {
        app.Use(async (context, next) =>
        {
            var path = context.Request.Path.Value ?? string.Empty;
            var isWebsitePage = context.Request.Method == "GET"
                && !path.StartsWith("/umbraco", StringComparison.OrdinalIgnoreCase)
                && !path.StartsWith("/app_plugins", StringComparison.OrdinalIgnoreCase)
                && !path.Contains('.');
            var isRootPage = string.IsNullOrEmpty(path) || path == "/";

            if (isWebsitePage)
            {
                context.Response.OnStarting(() =>
                {
                    if (context.Response.StatusCode == 200)
                    {
                        if (isRootPage)
                        {
                            context.Response.Headers.CacheControl = "private, no-store";
                        }
                        else if (!context.Response.Headers.ContainsKey("Cache-Control")
                            && context.Response.ContentType?.StartsWith("text/html", StringComparison.OrdinalIgnoreCase) == true)
                        {
                            // Never let a shared cache/CDN hand one visitor's page to another.
                            context.Response.Headers.CacheControl = IsPersonalised(context)
                                ? "private, no-store"
                                : "public, max-age=120, stale-while-revalidate=60";
                        }
                    }
                    return Task.CompletedTask;
                });
            }

            await next();
        });
    }

    // Signed-in visitors, content previews and responses that set cookies are per-visitor.
    private static bool IsPersonalised(HttpContext context)
        => context.User.Identities.Any(x => x.IsAuthenticated)
            || context.Request.Cookies.ContainsKey(Umbraco.Cms.Core.Constants.Web.PreviewCookieName)
            || context.Response.Headers.ContainsKey("Set-Cookie");

    // Runs before WebOptimizer, which serves CSS/JS itself and never reaches the static file handler.
    private static void UseAssetCaching(this WebApplication app)
    {
        app.Use(async (context, next) =>
        {
            var path = context.Request.Path.Value ?? string.Empty;
            if (path.StartsWith("/assets/", StringComparison.OrdinalIgnoreCase)
                || path.StartsWith("/css/", StringComparison.OrdinalIgnoreCase)
                || path.StartsWith("/scripts/", StringComparison.OrdinalIgnoreCase)
                || path.StartsWith("/js/", StringComparison.OrdinalIgnoreCase))
            {
                context.Response.OnStarting(() =>
                {
                    if (context.Response.StatusCode is 200 or 206 or 304)
                        context.Response.Headers.CacheControl = GetAssetCacheControl(context.Request, path);
                    return Task.CompletedTask;
                });
            }

            await next();
        });
    }

    private static void UseStaticFilesWithCaching(this WebApplication app)
    {
        app.UseStaticFiles(new StaticFileOptions
        {
            OnPrepareResponse = ctx =>
            {
                var path = ctx.Context.Request.Path.Value ?? string.Empty;
                if (path.StartsWith("/uploads/", StringComparison.OrdinalIgnoreCase)
                    || path.StartsWith("/media/", StringComparison.OrdinalIgnoreCase))
                {
                    // CMS media uploads: 7 days cache. Files have unique GUID-based
                    // names so re-uploads get new URLs automatically.
                    ctx.Context.Response.Headers.CacheControl = "public,max-age=604800,stale-while-revalidate=86400";
                }
            }
        });
    }

    private static string GetAssetCacheControl(HttpRequest request, string path)
    {
        // Only URLs carrying a content hash (asp-append-version) may be cached forever.
        if (request.Query.ContainsKey("v"))
            return "public,max-age=31536000,immutable";

        // Unversioned CSS/JS revalidates (cheap 304) so a deploy is visible at once.
        if (path.EndsWith(".css", StringComparison.OrdinalIgnoreCase)
            || path.EndsWith(".js", StringComparison.OrdinalIgnoreCase))
            return "public,no-cache";

        // Unversioned images and fonts change rarely.
        return "public,max-age=86400,stale-while-revalidate=604800";
    }

    private static void ConfigureUmbracoPipeline(this WebApplication app)
    {
        app.UseUmbraco()
            .WithMiddleware(u =>
            {
                u.UseBackOffice();
                u.UseWebsite();
            })
            .WithEndpoints(u =>
            {
                u.EndpointRouteBuilder.MapControllers();
                u.UseBackOfficeEndpoints();
                u.UseWebsiteEndpoints();
            });
    }
}
