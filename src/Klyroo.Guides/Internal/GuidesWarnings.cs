using System.Collections.Concurrent;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;

namespace Klyroo.Guides.Internal;

/// <summary>Says in the log, in Development and once per mistake, what makes a guide show nothing without an error, and how to fix it.</summary>
internal sealed class GuidesWarnings(ILoggerFactory? loggers, Func<string?> environment, Action<Action>? later = null)
{
    private readonly ConcurrentDictionary<string, byte> _said = new(StringComparer.Ordinal);

    /// <summary>Only in Development: elsewhere nothing is checked.</summary>
    public bool Enabled { get; } = loggers is not null && string.Equals(environment(), "Development", StringComparison.OrdinalIgnoreCase);

    public static GuidesWarnings Create(IServiceProvider services) => new(
        services.GetService<ILoggerFactory>(),
        () => Environment.GetEnvironmentVariable("ASPNETCORE_ENVIRONMENT") ?? Environment.GetEnvironmentVariable("DOTNET_ENVIRONMENT"));

    /// <summary>A guide was started: says so when, a moment later, it still runs and nothing has ever been there to show it. A provider that renders after the page that started it has the time to come.</summary>
    public void ExpectProvider(string service, string provider, string consequence, Func<bool> unseen)
    {
        if (!Enabled) return;
        if (later is null) _ = LaterAsync(Check);
        else later(Check);

        void Check()
        {
            if (!unseen()) return;
            Say($"provider|{service}",
                $"{service} started {consequence}, because no {provider} shares its services. Add <{provider} @rendermode=\"InteractiveServer\" /> to the layout, next to @Body, with the render mode of your pages, "
                + $"or <{provider} /> to the page that starts it. A provider without a render mode in a static layout has its own services.");
        }
    }

    /// <summary>A step was left out: the name of its target is wrong, or the element is not on this page.</summary>
    public void MissingTarget(string guide, string step, string? target)
    {
        if (!Enabled) return;
        Say($"target|{guide}|{step}",
            $"The step '{step}' of the guide '{guide}' was left out: no visible element has data-guide=\"{target}\". Add the attribute to the element, set the Route of the step when "
            + "it is on another page, use SkipWhen when some users do not have it, or raise TargetTimeout in AddKlyrooGuides when it takes longer to load.");
    }

    private static async Task LaterAsync(Action check)
    {
        await Task.Delay(TimeSpan.FromSeconds(1)).ConfigureAwait(false);
        check();
    }

    // Once per mistake, and never more than a page of them.
    private void Say(string key, string message)
    {
        if (_said.Count >= 50 || !_said.TryAdd(key, 0)) return;
        loggers!.CreateLogger("Klyroo.Guides").LogWarning("{Message}", message);
    }
}
