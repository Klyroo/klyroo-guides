using System.Globalization;
using System.Reflection;
using Bunit;
using Klyroo.Guides.Internal;
using Klyroo.UI;
using Klyroo.UI.Theming;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Microsoft.JSInterop;
using Xunit;

namespace Klyroo.Guides.Tests;

public sealed class OptionsTests
{
    private sealed class LogLines : ILoggerFactory, ILogger
    {
        public List<string> Lines { get; } = [];
        public void AddProvider(ILoggerProvider provider) { }
        public ILogger CreateLogger(string categoryName) => this;
        public void Dispose() { }
        public IDisposable? BeginScope<TState>(TState state) where TState : notnull => null;
        public bool IsEnabled(LogLevel logLevel) => true;
        public void Log<TState>(LogLevel logLevel, EventId eventId, TState state, Exception? exception, Func<TState, Exception?, string> formatter) =>
            Lines.Add($"{logLevel}: {formatter(state, exception)}");
    }

    [Fact]
    public void Every_locale_of_Klyroo_UI_has_a_complete_set()
    {
        Assert.Equal(KlyLocales.All.Select(l => l.Code).Order(StringComparer.OrdinalIgnoreCase), GuidesLocales.Tables.Keys.Order(StringComparer.OrdinalIgnoreCase));
        foreach (var (code, texts) in GuidesLocales.Tables)
        {
            foreach (var property in typeof(GuidesTexts).GetProperties(BindingFlags.Public | BindingFlags.Instance))
            {
                var shown = property.GetValue(texts) switch
                {
                    string s => s,
                    Func<int, int, string> f => f(2, 5),
                    Func<string, string> f => f("25"),
                    _ => throw new InvalidOperationException($"{property.Name} has an unexpected type."),
                };
                Assert.False(string.IsNullOrWhiteSpace(shown), $"{code}.{property.Name}");
                if (property.PropertyType != typeof(string)) Assert.True(shown.Contains('2') && shown.Contains('5'), $"{code}.{property.Name}: {shown}");
            }
            if (code != "en")
            {
                Assert.NotEqual(GuidesLocales.En.Next, texts.Next);
                Assert.NotEqual(GuidesLocales.En.GotIt, texts.GotIt);
                Assert.NotEqual(GuidesLocales.En.ShowMe, texts.ShowMe);
            }
        }
    }

    [Fact]
    public void An_assembly_compiled_when_the_texts_were_in_the_Blazor_package_still_finds_them()
    {
        Assert.Equal("Klyroo.Guides.Core", typeof(GuidesTexts).Assembly.GetName().Name);
        Assert.Same(typeof(GuidesTexts), typeof(KlyGuideProvider).Assembly.GetType("Klyroo.Guides.GuidesTexts"));
        Assert.Same(typeof(GuidesLocales), typeof(KlyGuideProvider).Assembly.GetType("Klyroo.Guides.GuidesLocales"));
    }

    [Theory]
    [InlineData("fr-CA", "fr")]
    [InlineData("pt-BR", "pt-BR")]
    [InlineData("pt-PT", "pt")]
    [InlineData("zh-CN", "zh-Hans")]
    [InlineData("tr", "en")]
    [InlineData("", "en")]
    public void A_culture_gets_the_texts_of_its_language(string culture, string code) =>
        Assert.Same(GuidesLocales.Tables[code], GuidesLocales.Resolve(CultureInfo.GetCultureInfo(culture)));

    [Fact]
    public void Guides_and_texts_add_up_over_several_calls()
    {
        var services = new ServiceCollection();
        services.AddKlyrooGuides(g => g.Add(new("a") { Title = "A", Steps = [new("1") { Title = "1" }] }));
        services.AddKlyrooGuides(g => g.Add(new("b") { Title = "B", Steps = [new("1") { Title = "1" }] }).Texts("en", t => t with { Done = "Got it" }));
        var options = services.BuildServiceProvider().GetRequiredService<KlyrooOptions>().Extension<KlyrooGuidesOptions>();
        Assert.Equal(["a", "b"], options.Catalog.All.Select(g => g.Id));
        Assert.Equal("Got it", options.ResolveTexts("en-GB").Done);
        Assert.Throws<InvalidOperationException>(() => options.Texts("en", t => t));
        Assert.Throws<ArgumentOutOfRangeException>(() => options.TargetTimeout = TimeSpan.FromSeconds(-1));
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public void The_store_of_the_app_wins_whichever_is_registered_first(bool before)
    {
        var services = new ServiceCollection();
        services.AddSingleton<IJSRuntime>(new BunitContext().JSInterop.JSRuntime);
        if (before) services.AddScoped<IGuideProgressStore, InMemoryGuideProgressStore>(_ => new InMemoryGuideProgressStore());
        services.AddKlyrooGuides();
        if (!before) services.AddScoped<IGuideProgressStore, InMemoryGuideProgressStore>(_ => new InMemoryGuideProgressStore());
        using var scope = services.BuildServiceProvider().CreateScope();
        Assert.IsType<InMemoryGuideProgressStore>(scope.ServiceProvider.GetRequiredService<IGuideProgressStore>());
    }

    [Fact]
    public async Task The_browser_store_reads_and_writes_under_its_key_and_says_once_that_the_browser_refused()
    {
        await using var context = new BunitContext();
        var log = new LogLines();
        context.Services.AddSingleton<ILoggerFactory>(log);
        context.Services.AddLogging();
        context.Services.AddKlyrooGuides(g => g.StorageKey = "my-app");
        var module = context.JSInterop.SetupModule(GuideScript.ModulePath);
        module.Setup<string?>("load", "my-app").SetResult("""[{"guideId":"a","version":1,"status":"Completed","updatedAt":"2026-12-30T00:00:00+00:00"}]""");
        module.Setup<bool>("save", _ => true).SetResult(false);
        module.Setup<bool>("remove", "my-app", "a").SetException(new JSException("denied"));
        var store = context.Services.GetRequiredService<IGuideProgressStore>();

        var token = Xunit.TestContext.Current.CancellationToken;
        var entry = Assert.Single(await store.LoadAsync(token));
        Assert.Equal(GuideStatus.Completed, entry.Status);
        await store.SaveAsync(entry, token);
        await store.RemoveAsync("a", token);
        Assert.Single(log.Lines, l => l.StartsWith("Warning: The browser did not store", StringComparison.Ordinal));
    }

    [Fact]
    public async Task In_Development_the_log_names_a_missing_provider_and_a_missing_target()
    {
        var log = new LogLines();
        var checks = new List<Action>();
        await using var context = new BunitContext();
        context.JSInterop.Mode = JSRuntimeMode.Loose;
        context.Services.AddSingleton(new GuidesWarnings(log, () => "Development", checks.Add));
        context.Services.AddSingleton<IGuideProgressStore>(new InMemoryGuideProgressStore());
        context.Services.AddKlyrooGuides(g => g.Add(new("a") { Title = "A", Steps = [new("1") { Title = "1", Target = "nowhere" }] }));
        var guides = context.Services.GetRequiredService<GuideService>();

        await guides.StartAsync("a");
        Assert.Single(checks)();
        Assert.Contains("<KlyGuideProvider @rendermode=\"InteractiveServer\" />", Assert.Single(log.Lines));
        await guides.ReportMissingTargetAsync("1");
        Assert.Contains("data-guide=\"nowhere\"", log.Lines[1]);

        checks.Clear();
        context.Render<KlyGuideProvider>();
        await guides.StartAsync("a");
        Assert.Single(checks)();
        Assert.Equal(2, log.Lines.Count);
    }
}
