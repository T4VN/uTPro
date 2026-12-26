using Microsoft.AspNetCore.OutputCaching;
using Umbraco.Cms.Core.Events;
using Umbraco.Cms.Core.Notifications;

namespace uTPro.Foundation.Sitemap;

/// <summary>
/// Drops the cached sitemaps when published content or domains change. Cache refresher notifications
/// are raised on every server of a load-balanced setup, including Subscribers.
/// </summary>
internal sealed class SitemapCacheInvalidator(IOutputCacheStore? outputCache = null)
    : INotificationAsyncHandler<ContentCacheRefresherNotification>,
      INotificationAsyncHandler<DomainCacheRefresherNotification>
{
    // Must match the tag of the "Sitemap" output cache policy in PerformanceSetup.
    private const string OutputCacheTag = "sitemap";

    public Task HandleAsync(ContentCacheRefresherNotification notification, CancellationToken cancellationToken)
        => InvalidateAsync(cancellationToken);

    public Task HandleAsync(DomainCacheRefresherNotification notification, CancellationToken cancellationToken)
        => InvalidateAsync(cancellationToken);

    private async Task InvalidateAsync(CancellationToken cancellationToken)
    {
        SitemapFoundation.InvalidateCache();
        if (outputCache is not null)
            await outputCache.EvictByTagAsync(OutputCacheTag, cancellationToken);
    }
}
