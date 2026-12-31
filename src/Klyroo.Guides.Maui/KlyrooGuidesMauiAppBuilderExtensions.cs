using Klyroo.Guides.Maui.Internal;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Microsoft.Extensions.Logging;

namespace Klyroo.Guides.Maui;

/// <summary>Registration of Klyroo.Guides in a native .NET MAUI app.</summary>
public static class KlyrooGuidesMauiAppBuilderExtensions
{
    /// <summary>
    /// Registers <see cref="GuideService"/> as a singleton, the guides you add, and a progress store over the preferences of the app
    /// (<see cref="PreferencesGuideProgressStore"/>). Call it in <c>MauiProgram.cs</c>. A second call adds to the first one.
    /// </summary>
    /// <param name="builder">The app builder.</param>
    /// <param name="configure">Adds the guides and changes the options.</param>
    /// <returns>The same builder, for chaining.</returns>
    /// <remarks>To keep the progress with the account of the user, register your own <see cref="IGuideProgressStore"/> as a singleton, before or after this call.</remarks>
    /// <exception cref="ArgumentNullException"><paramref name="builder"/> is <see langword="null"/>.</exception>
    /// <example>
    /// <code>
    /// builder.UseMauiApp&lt;App&gt;().UseKlyrooGuides(g =&gt; g.Add(new Guide("first-invoice")
    /// {
    ///     Title = "Send your first invoice",
    ///     AutoStart = true,
    ///     Steps = [new("create") { Title = "Create it here", Target = "new-invoice", Route = "//invoices" }],
    /// }));
    /// </code>
    /// </example>
    public static MauiAppBuilder UseKlyrooGuides(this MauiAppBuilder builder, Action<KlyrooGuidesMauiOptions>? configure = null)
    {
        ArgumentNullException.ThrowIfNull(builder);
        AddTo(builder.Services, configure);
        return builder;
    }

    internal static void AddTo(IServiceCollection services, Action<KlyrooGuidesMauiOptions>? configure)
    {
        if (services.LastOrDefault(s => s.ServiceType == typeof(KlyrooGuidesMauiOptions))?.ImplementationInstance is not KlyrooGuidesMauiOptions options)
        {
            services.AddSingleton(options = new KlyrooGuidesMauiOptions());
        }
        configure?.Invoke(options);
        services.TryAddSingleton<IGuideProgressStore>(_ => new PreferencesGuideProgressStore(Preferences.Default, options.StorageKey));
        services.TryAddSingleton(CreateService);
    }

    private static GuideService CreateService(IServiceProvider services)
    {
        var options = services.GetRequiredService<KlyrooGuidesMauiOptions>();
        var guides = new GuideService(options.Catalog, services.GetRequiredService<IGuideProgressStore>(), services.GetService<TimeProvider>(), services)
        {
            Navigator = (route, cancellationToken) => options.Navigate(route, cancellationToken),
        };
        guides.Occurred += happened =>
        {
            if (happened.Kind == GuideEventKind.Failed)
            {
                GuidesSupport.Log(services)?.LogError(happened.Exception, "A hook of the step '{Step}' of the guide '{Guide}' failed, or its page could not be opened. The guide goes on.", happened.Step?.Id, happened.Guide.Id);
            }
            else if (happened.Kind == GuideEventKind.TargetMissing)
            {
                GuidesSupport.Log(services)?.LogWarning("The step '{Step}' of the guide '{Guide}' was left out: no visible view of the page has KlyGuide.Target=\"{Target}\".", happened.Step?.Id, happened.Guide.Id, happened.Step?.Target);
            }
        };
        return guides;
    }
}
