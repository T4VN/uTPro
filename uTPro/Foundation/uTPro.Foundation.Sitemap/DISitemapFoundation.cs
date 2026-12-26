using Microsoft.Extensions.DependencyInjection;
using Umbraco.Cms.Core.Composing;
using Umbraco.Cms.Core.Notifications;

namespace uTPro.Foundation.Sitemap
{
    class DISitemapFoundation : IComposer
    {
        public void Compose(IUmbracoBuilder builder)
        {
            builder.Services.AddScoped<ISitemapFoundation, SitemapFoundation>();
            builder.AddNotificationAsyncHandler<ContentCacheRefresherNotification, SitemapCacheInvalidator>();
            builder.AddNotificationAsyncHandler<DomainCacheRefresherNotification, SitemapCacheInvalidator>();
        }
    }
}
