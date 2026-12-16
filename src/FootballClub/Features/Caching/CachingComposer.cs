using Microsoft.AspNetCore.Antiforgery;
using Microsoft.AspNetCore.Builder;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;
using SixLabors.ImageSharp.Web.Middleware;
using Umbraco.Cms.Core.Composing;
using Umbraco.Cms.Core.DependencyInjection;

namespace FootballClub.Features.Caching;

public sealed class CachingComposer : IComposer
{
    public void Compose(IUmbracoBuilder builder)
    {
        builder.Services.AddSingleton<IPostConfigureOptions<StaticFileOptions>, StaticAssetCaching>();
        builder.Services.AddSingleton<IPostConfigureOptions<ImageSharpMiddlewareOptions>, ResizedImageCaching>();
        DecorateAntiforgery(builder.Services);
    }

    // MVC has registered IAntiforgery by the time composers run (Program.cs adds the backoffice and website first).
    private static void DecorateAntiforgery(IServiceCollection services)
    {
        ServiceDescriptor registered = services.LastOrDefault(d => d.ServiceType == typeof(IAntiforgery))
            ?? throw new InvalidOperationException("IAntiforgery is not registered yet, so forms could end up in the output cache.");

        services.Remove(registered);
        services.Add(ServiceDescriptor.Describe(
            typeof(IAntiforgery),
            provider => new OutputCacheAwareAntiforgery(Create(registered, provider)),
            registered.Lifetime));
    }

    private static IAntiforgery Create(ServiceDescriptor descriptor, IServiceProvider provider) =>
        (IAntiforgery)(descriptor.ImplementationInstance
            ?? descriptor.ImplementationFactory?.Invoke(provider)
            ?? ActivatorUtilities.CreateInstance(provider, descriptor.ImplementationType!));
}
