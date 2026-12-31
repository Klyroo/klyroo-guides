using Klyroo.Guides.Internal;
using Klyroo.UI.Theming;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Microsoft.Extensions.Logging;

namespace Klyroo.Guides;

/// <summary>Service registration for Klyroo.Guides.</summary>
public static class KlyrooGuidesServiceCollectionExtensions
{
    /// <summary>
    /// Registers <see cref="GuideService"/> as a scoped service, the guides you add, and a progress store over the local storage of the browser. It
    /// calls <c>AddKlyrooUi()</c>, which Klyroo.Guides depends on. Call it once in <c>Program.cs</c>, and also in the client project of an
    /// Interactive WebAssembly or Auto app, with the same guides.
    /// </summary>
    /// <param name="services">The service collection.</param>
    /// <param name="configure">Adds the guides and changes the options. The options are stored with the Klyroo.UI options, so a second call changes the same instance.</param>
    /// <returns>The same collection, for chaining.</returns>
    /// <remarks>
    /// To keep the progress with the account of the user, register your own scoped <see cref="IGuideProgressStore"/>, before or after this call:
    /// <c>services.AddScoped&lt;IGuideProgressStore, MyStore&gt;()</c>.
    /// </remarks>
    /// <exception cref="ArgumentNullException"><paramref name="services"/> is <see langword="null"/>.</exception>
    public static IServiceCollection AddKlyrooGuides(this IServiceCollection services, Action<KlyrooGuidesOptions>? configure = null)
    {
        ArgumentNullException.ThrowIfNull(services);
        services.AddKlyrooUi(options => configure?.Invoke(options.Extension<KlyrooGuidesOptions>()));
        services.TryAddSingleton(GuidesWarnings.Create);
        services.TryAddScoped<IGuideProgressStore, BrowserGuideProgressStore>();
        services.TryAddScoped(CreateService);
        return services;
    }

    private static GuideService CreateService(IServiceProvider services)
    {
        var options = services.GetRequiredService<KlyrooOptions>().Extension<KlyrooGuidesOptions>();
        var guides = new GuideService(options.Catalog, services.GetRequiredService<IGuideProgressStore>(), services.GetService<TimeProvider>(), services);
        var log = services.GetService<ILoggerFactory>()?.CreateLogger("Klyroo.Guides");
        guides.Occurred += happened =>
        {
            if (happened.Kind == GuideEventKind.Failed)
            {
                log?.LogError(happened.Exception, "A hook of the step '{Step}' of the guide '{Guide}' failed, or its page could not be opened. The guide goes on.", happened.Step?.Id, happened.Guide.Id);
            }
        };
        if (services.GetRequiredService<GuidesWarnings>() is { Enabled: true } warnings)
        {
            guides.Occurred += happened =>
            {
                if (happened.Kind == GuideEventKind.Started)
                {
                    warnings.ExpectProvider(nameof(GuideService), nameof(KlyGuideProvider), $"the guide '{happened.Guide.Id}', which nothing shows", () => guides.IsUnseen);
                }
                else if (happened is { Kind: GuideEventKind.TargetMissing, Step: { } step })
                {
                    warnings.MissingTarget(happened.Guide.Id, step.Id, step.Target);
                }
            };
        }
        return guides;
    }
}
