using Umbraco.Cms.Core.Events;
using Umbraco.Cms.Core.Notifications;

namespace uTPro.Extension.UrlRouting;

/// <summary>
/// Invalidates the <see cref="CategoryUrlService"/> slug cache whenever the content cache refreshes.
/// Unlike <c>ContentPublishedNotification</c> this also covers unpublish, move and delete, and it is
/// raised on every server of a load-balanced setup, including Subscribers.
/// </summary>
internal sealed class CategorySlugCacheInvalidator(CategoryUrlService categoryUrlService)
    : INotificationHandler<ContentCacheRefresherNotification>
{
    /// <summary>
    /// Clears the category URL slug cache after the content cache is refreshed.
    /// </summary>
    /// <param name="notification">The content cache refresher notification.</param>
    public void Handle(ContentCacheRefresherNotification notification)
    {
        // Any content change could potentially affect category items or their parents,
        // so clear the entire slug cache. This is cheap (just clears a ConcurrentDictionary)
        // and the cache rebuilds lazily on next request.
        categoryUrlService.InvalidateCache();
    }
}
