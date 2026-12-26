using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Configuration;
using System.Collections.Concurrent;
using System.Text.RegularExpressions;
using uTPro.Common.Constants;

namespace uTPro.Project.Web.Configure
{
    internal class CheckPolicy(IConfiguration configuration) : ICheckPolicy
    {
        private struct Policy
        {
            internal const bool isCheck = true;
            internal static readonly DateTime exp_Date = DateTime.MaxValue;
        }

        // Cache compiled regex patterns to avoid recompilation on every request
        private static readonly ConcurrentDictionary<string, Regex> _compiledPatterns = new(StringComparer.OrdinalIgnoreCase);

        public string Check(HttpContext httpContext)
        {
            if (Policy.isCheck)
            {
                return checkExp()
                    ?? checkDomain(httpContext)
                    ?? string.Empty;
            }
            //return string.Empty;
        }

        string? checkExp()
        {
            bool check = Policy.exp_Date <= DateTime.UtcNow;
            return check ? $"Your web page has been expired ({Policy.exp_Date})!" : null;
        }

        string? checkDomain(HttpContext httpContext)
        {
            // No configured domains = no restriction, so a fresh install works on any host.
            var allowedDomains = (configuration.GetSection(ConfigSettingUTPro.DomainPolicy.AllowedDomains).Get<string[]>() ?? [])
                .Where(x => !string.IsNullOrWhiteSpace(x))
                .ToArray();
            if (allowedDomains.Length == 0) return null;

            var host = httpContext.Request.Host.Host;
            bool check = allowedDomains.Any(x => _compiledPatterns.GetOrAdd(x.Trim(), LikeExpressionToRegex).IsMatch(host));
            return !check ? $"Your domain name has been blocked ({host})" : null;
        }

        private static Regex LikeExpressionToRegex(string likePattern)
        {
            // Escape all regex special characters first, then apply wildcard conversions.
            string result = Regex.Escape(likePattern);

            // Convert SQL LIKE-style wildcards:
            //   *  → .*  (zero or more characters, like shell glob)
            //   %  → .*  (zero or more characters)
            //   _  → .   (single character)
            result = result
                .Replace(@"\*", ".*")
                .Replace(@"\%", ".*")
                .Replace(@"\_", ".");

            return new Regex("^" + result + "$", RegexOptions.IgnoreCase | RegexOptions.Compiled);
        }
    }

}
