using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging;
using System.Globalization;
using Umbraco.Cms.Core.Routing;
using uTPro.Common.Constants;
using uTPro.Extension;
using uTPro.Extension.CurrentSite;

namespace uTPro.Foundation.Middleware
{
    internal class RequestLocalizationOptionMiddleware(RequestDelegate next)
    {
        private const string CookieCulture = ".uTPro.Culture";
        private const int CookieExpiryDays = 3;

        private static readonly Lazy<HashSet<string>> _wwwRootEntries = new(() =>
        {
            try
            {
                var result = new HashSet<string>(StringComparer.OrdinalIgnoreCase)
                {
                    "error", "robots", "robots.txt", "sitemap",
                    "sitemap.xml", "favicon", "favicon.ico"
                };
                var folderROOT = PathFolder.DirectoryWWWRoot;
                if (Directory.Exists(folderROOT))
                {
                    foreach (var item in Directory.GetDirectories(folderROOT).Concat(Directory.GetFiles(folderROOT)))
                    {
                        result.Add(Path.GetFileName(item));
                    }
                }
                return result;
            }
            catch
            {
                return new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            }
        });

        // Per-site cached exclude paths keyed by (siteName + backofficeFlag).
        private static readonly System.Collections.Concurrent.ConcurrentDictionary<string, HashSet<string>> _excludePathsCache = new(StringComparer.OrdinalIgnoreCase);

        private readonly RequestDelegate _next = next;

        public async Task InvokeAsync(HttpContext context, ICurrentSiteExtension currentSite, ILogger<RequestLocalizationOptionMiddleware> logger)
        {
            ArgumentNullException.ThrowIfNull(context);

            if (currentSite?.Configuration == null)
            {
                await _next.Invoke(context).ConfigureAwait(false);
                return;
            }

            try
            {
                _ = bool.TryParse(currentSite.Configuration.GetSection(ConfigSettingUTPro.Backoffice.Enabled)?.Value, out bool isEnableCheckBackoffice);

                string fullUrl = DetermineProviderCultureResult(context, currentSite, isEnableCheckBackoffice);
                if (!string.IsNullOrEmpty(fullUrl) && IsLocalUrl(fullUrl))
                {
                    context.Response.Redirect(fullUrl, true);
                    return;
                }
            }
            catch (Exception ex)
            {
                logger.LogError(ex, "Error in RequestLocalizationOptionMiddleware: {Message}", ex.Message);
            }

            await _next.Invoke(context).ConfigureAwait(false);
        }

        private static string DetermineProviderCultureResult(HttpContext context, ICurrentSiteExtension currentSite, bool isEnableCheckBackoffice)
        {
            if (IsExcludeHost(context, currentSite, isEnableCheckBackoffice))
                return string.Empty;

            string[] parts = (context.Request.Path.Value ?? string.Empty)
                .Split('/', StringSplitOptions.RemoveEmptyEntries);

            if (IsExcludePathUrl(parts, currentSite, isEnableCheckBackoffice))
                return string.Empty;

            if (currentSite.GetItem()?.FolderSettings?.RememberLanguageDisable == false)
            {
                var domains = currentSite.GetDomains(false);
                var (culture, prefixUrl, isRedirect) = GetUrlCulture(context, parts, domains, currentSite);

                if (SetGlobal(context, culture, currentSite))
                {
                    return GetSchemeRedirect(context, prefixUrl, isRedirect, domains);
                }
            }
            return string.Empty;
        }

        private static bool IsExcludeHost(HttpContext context, ICurrentSiteExtension currentSite, bool isEnableCheckBackoffice)
        {
            if (!context.Request.Host.HasValue)
                return false;

            if (!isEnableCheckBackoffice)
                return false;

            var lstUrl = currentSite.Configuration.GetSection(ConfigSettingUTPro.Backoffice.Domain)?.Value?
                .Split([",", ";"], StringSplitOptions.RemoveEmptyEntries);

            if (lstUrl == null || lstUrl.Length == 0)
                return false;

            var host = context.Request.Host.Host;
            return lstUrl.Any(x => x.Trim().Equals(host, StringComparison.OrdinalIgnoreCase));
        }

        private static HashSet<string> GetExcludePaths(ICurrentSiteExtension currentSite, bool isEnableCheckBackoffice)
        {
            var siteKey = (currentSite.GetItem()?.Root?.Name ?? "_default") + "|" + (isEnableCheckBackoffice ? "1" : "0");

            return _excludePathsCache.GetOrAdd(siteKey, _ =>
            {
                var result = new HashSet<string>(_wwwRootEntries.Value, StringComparer.OrdinalIgnoreCase);

                if (!isEnableCheckBackoffice)
                {
                    result.Add("umbraco");
                    result.Add("app_plugins");
                }

                var configSection = currentSite.Configuration.GetSection(ConfigSettingUTPro.ListRememberLanguage.ListExludeRequestLanguage.Enabled);
                if (configSection != null && bool.TryParse(configSection.Value, out bool isEnabled) && isEnabled)
                {
                    var pathsSection = currentSite.Configuration.GetSection(ConfigSettingUTPro.ListRememberLanguage.ListExludeRequestLanguage.Paths);
                    var lstPaths = pathsSection?.Get<string[]>();
                    if (lstPaths != null)
                    {
                        foreach (var item in lstPaths)
                        {
                            if (!string.IsNullOrWhiteSpace(item))
                                result.Add(item.Trim().ToLowerInvariant());
                        }
                    }
                }

                return result;
            });
        }

        private static bool IsExcludePathUrl(string[] parts, ICurrentSiteExtension currentSite, bool isEnableCheckBackoffice)
        {
            if (parts.Length == 0) return false;
            return GetExcludePaths(currentSite, isEnableCheckBackoffice).Contains(parts[0]);
        }

        private static void StoreCookie(HttpContext httpContext, string culture)
        {
            if (string.Equals(httpContext.Request.Cookies[CookieCulture], culture, StringComparison.Ordinal))
                return;

            httpContext.Response.Cookies.Append(CookieCulture, culture, new CookieOptions
            {
                Expires = DateTimeOffset.UtcNow.AddDays(CookieExpiryDays),
                IsEssential = true,
                HttpOnly = true,
                Secure = httpContext.Request.IsHttps,
                SameSite = SameSiteMode.Lax,
                Path = "/"
            });
        }

        private static bool SetGlobal(HttpContext context, string culture, ICurrentSiteExtension currentSite)
        {
            if (string.IsNullOrEmpty(culture))
                return false;

            try
            {
                var cul = new CultureInfo(culture);
                currentSite.SetCurrentCulture(cul);
                Thread.CurrentThread.CurrentCulture = cul;
                Thread.CurrentThread.CurrentUICulture = cul;
                StoreCookie(context, culture);
                return true;
            }
            catch
            {
                return false;
            }
        }

        private static string GetLanguageDefault(IReadOnlyList<Umbraco.Cms.Core.Routing.Domain> domains, ICurrentSiteExtension currentSite)
        {
            Domain? langDefault = domains.FirstOrDefault(x => x.Name.EndsWith('/'));
            if (langDefault != null && !string.IsNullOrEmpty(langDefault.Culture))
                return langDefault.Culture;

            return currentSite.DefaultCulture;
        }

        /// <summary>
        /// Builds a same-host redirect path for the current request when a culture prefix is required.
        /// </summary>
        /// <param name="prefixUrl">The URL containing the desired culture prefix.</param>
        /// <param name="isRedirect">Indicates whether a redirect is required.</param>
        /// <param name="domains">The configured domains used to validate the target host.</param>
        /// <returns>The redirect path with the current query string, or an empty string when no redirect is required.</returns>
        private static string GetSchemeRedirect(HttpContext httpContext, string prefixUrl, bool isRedirect, IReadOnlyList<Umbraco.Cms.Core.Routing.Domain> domains)
        {
            if (!isRedirect) return string.Empty;

            string _prefixUrl = SchemeUrlHelper.AddScheme(prefixUrl);

            if (!string.IsNullOrEmpty(_prefixUrl) && Uri.TryCreate(_prefixUrl, UriKind.RelativeOrAbsolute, out var redirectUri))
            {
                foreach (var item in domains)
                {
                    if (Uri.TryCreate(SchemeUrlHelper.AddScheme(item.Name), UriKind.RelativeOrAbsolute, out var domainHost))
                    {
                        if (string.Equals(domainHost.Host, redirectUri.Host, StringComparison.OrdinalIgnoreCase))
                        {
                            var prefixPath = redirectUri.AbsolutePath ?? string.Empty;
                            if (prefixPath.Contains("://", StringComparison.Ordinal))
                                return string.Empty;

                            prefixPath = "/" + prefixPath.Trim('/');
                            if (prefixPath == "/")
                                prefixPath = string.Empty;

                            var currentPath = httpContext.Request.Path.Value ?? "/";
                            var query = httpContext.Request.QueryString.ToString();

                            // Build the target path, avoiding a double slash when the request
                            // is at the site root ("/") but a language prefix is being added.
                            string target;
                            if (string.IsNullOrEmpty(prefixPath))
                                target = currentPath + query;
                            else if (currentPath == "/")
                                target = prefixPath + query;
                            else
                                target = prefixPath + currentPath + query;

                            // Never redirect to the URL we are already on (prevents redirect loops,
                            // e.g. the default culture served at the site root).
                            if (string.Equals(target, currentPath + query, StringComparison.Ordinal))
                                return string.Empty;

                            return target;
                        }
                    }
                }
            }
            return string.Empty;
        }

        /// <summary>
        /// Validates that the redirect URL is a local URL (same-origin) to prevent
        /// open-redirect / phishing attacks (CWE-601). Rejects absolute URLs,
        /// protocol-relative URLs (e.g. "//evil.com"), backslash tricks, and any
        /// URL containing a scheme delimiter.
        /// </summary>
        private static bool IsLocalUrl(string url)
        {
            if (string.IsNullOrEmpty(url))
                return false;

            // Reject protocol-relative URLs: "//host" or "/\host"
            if (url.Length > 1 && (url[0] == '/' || url[0] == '\\')
                && (url[1] == '/' || url[1] == '\\'))
                return false;

            // Reject absolute URLs with a scheme (e.g. "http://", "javascript:")
            if (url.Contains("://", StringComparison.Ordinal))
                return false;

            // Must be rooted-relative (start with '/')
            if (url[0] != '/')
                return false;

            // Parse as relative URI to ensure no host component sneaks in
            if (!Uri.TryCreate(url, UriKind.Relative, out _))
                return false;

            return true;
        }

        private static (string culture, string prefixUrl, bool isRedirect) GetUrlCulture(
            HttpContext context, string[] parts,
            IReadOnlyList<Umbraco.Cms.Core.Routing.Domain> domains,
            ICurrentSiteExtension currentSite)
        {
            Umbraco.Cms.Core.Routing.Domain? cul = null;
            bool isRedirect = true;
            string culture = string.Empty;

            if (parts.Length > 0)
            {
                // Match on the domain's path only: a substring match let "/pro" hit the host "utpro.dev".
                cul = domains
                    .Select(x => (Domain: x, Path: GetDomainPathSegments(x)))
                    .Where(x => x.Path.Length > 0
                        && x.Path.Length <= parts.Length
                        && x.Path.SequenceEqual(parts.Take(x.Path.Length), StringComparer.OrdinalIgnoreCase))
                    .OrderByDescending(x => x.Path.Length)
                    .Select(x => x.Domain)
                    .FirstOrDefault();
                if (cul != null)
                    isRedirect = false;
            }
            else
            {
                // Root URL — try cookie first, then GeoLocation detection, then site default.
                culture = context.Request.Cookies[CookieCulture]?.ToString() ?? string.Empty;

                if (!string.IsNullOrWhiteSpace(culture) && !HasDomainForCulture(domains, culture))
                    culture = string.Empty;

                if (string.IsNullOrWhiteSpace(culture))
                {
                    // Only use GeoLocation culture if the site actually serves that language
                    // (i.e. a matching Umbraco domain exists). Otherwise fall through to default.
                    var geoCulture = GetGeoLocationCulture(context);
                    if (!string.IsNullOrEmpty(geoCulture) && HasDomainForCulture(domains, geoCulture))
                    {
                        culture = geoCulture;
                    }
                }
            }

            if (cul == null)
            {
                if (string.IsNullOrWhiteSpace(culture))
                    culture = GetLanguageDefault(domains, currentSite);

                cul = SelectDomainForCulture(domains, culture);
            }

            return (cul?.Culture ?? string.Empty, cul?.Name ?? string.Empty, isRedirect);
        }

        /// <summary>
        /// Reads the culture name resolved by the uTPro.Feature.GeoLocation middleware
        /// (if installed and detected). The GeoLocation middleware stores its result in
        /// <c>HttpContext.Items["uTPro.GeoLocation.Result"]</c> before this middleware runs.
        /// Loose-coupled: Foundation does not reference the Feature package — reads via reflection-free
        /// duck-typing on the Items dictionary.
        /// </summary>
        private static string? GetGeoLocationCulture(HttpContext context)
        {
            const string GeoLocationItemKey = "uTPro.GeoLocation.Result";

            if (!context.Items.TryGetValue(GeoLocationItemKey, out var resultObj) || resultObj is null)
                return null;

            // The result object has a public CultureInfo? Culture property and a bool IsDetected property.
            // We access it via dynamic to avoid a hard reference to the Feature assembly.
            try
            {
                dynamic geoResult = resultObj;
                if (!(bool)geoResult.IsDetected)
                    return null;

                var culture = geoResult.Culture as CultureInfo;
                return culture?.Name;
            }
            catch
            {
                return null;
            }
        }

        /// <summary>
        /// Returns <c>true</c> if the site has at least one Umbraco domain configured for the given culture.
        /// Prevents GeoLocation from redirecting to a language the site does not serve.
        /// </summary>
        private static bool HasDomainForCulture(IReadOnlyList<Umbraco.Cms.Core.Routing.Domain> domains, string culture)
        {
            return domains.Any(d =>
                !string.IsNullOrEmpty(d.Culture) &&
                d.Culture.Equals(culture, StringComparison.OrdinalIgnoreCase));
        }

        private static Umbraco.Cms.Core.Routing.Domain? SelectDomainForCulture(
            IReadOnlyList<Umbraco.Cms.Core.Routing.Domain> domains, string culture)
        {
            if (string.IsNullOrEmpty(culture))
                return null;

            var candidates = domains
                .Where(x => x.Culture != null
                    && x.Culture.Equals(culture, StringComparison.OrdinalIgnoreCase))
                .ToList();

            if (candidates.Count == 0)
                return null;
            if (candidates.Count == 1)
                return candidates[0];

            var distinctHosts = candidates
                .Select(GetDomainHost)
                .Where(h => !string.IsNullOrEmpty(h))
                .Distinct(StringComparer.OrdinalIgnoreCase)
                .Count();

            // Same host across candidates → prefer the entry with a path segment (/vi).
            if (distinctHosts <= 1)
                return candidates.FirstOrDefault(HasPathSegment) ?? candidates[0];

            // Different hosts → keep the configured domain list order.
            return candidates[0];
        }

        /// <summary>
        /// Extracts the host name from a domain.
        /// </summary>
        /// <param name="domain">The domain whose host name is extracted.</param>
        /// <returns>The domain host name, or an empty string when the domain name is invalid.</returns>
        private static string GetDomainHost(Umbraco.Cms.Core.Routing.Domain domain)
        {
            if (Uri.TryCreate(SchemeUrlHelper.AddScheme(domain.Name), UriKind.RelativeOrAbsolute, out var uri)
                && uri.IsAbsoluteUri)
                return uri.Host;
            return string.Empty;
        }

        /// <summary>
        /// Gets the path segments of a domain name: "host/vi", "https://host/vi/" and "/vi" all give ["vi"].
        /// </summary>
        /// <param name="domain">The domain whose path is read.</param>
        /// <returns>The path segments, or an empty array when the domain is a bare host.</returns>
        private static string[] GetDomainPathSegments(Umbraco.Cms.Core.Routing.Domain domain)
        {
            var name = domain.Name;
            var schemeEnd = name.IndexOf("://", StringComparison.Ordinal);
            if (schemeEnd >= 0)
                name = name[(schemeEnd + 3)..];

            var pathStart = name.IndexOf('/', StringComparison.Ordinal);
            return pathStart < 0 ? [] : name[pathStart..].Split('/', StringSplitOptions.RemoveEmptyEntries);
        }

        /// <summary>
        /// Determines whether a domain contains a non-root path segment.
        /// </summary>
        /// <param name="domain">The domain to inspect.</param>
        /// <returns><c>true</c> if the domain contains a path segment, <c>false</c> otherwise.</returns>
        private static bool HasPathSegment(Umbraco.Cms.Core.Routing.Domain domain)
        {
            if (Uri.TryCreate(SchemeUrlHelper.AddScheme(domain.Name), UriKind.RelativeOrAbsolute, out var uri)
                && uri.IsAbsoluteUri)
                return !string.IsNullOrEmpty(uri.AbsolutePath.Trim('/'));

            return !string.IsNullOrEmpty(domain.Name.Trim('/'));
        }
    }
}
