using System.Reflection;
using Klyroo.Guides.Maui.Internal;

namespace Klyroo.Guides.Maui.Tests;

internal static class TestSupport
{
    /// <summary>What a screen reader would have been told.</summary>
    public static List<string> Said { get; } = [];

    public static CancellationToken Ct => TestContext.Current.CancellationToken;

    /// <summary>A test has no UI thread, so the work runs where it is posted, and no platform that says its culture.</summary>
    public static void Install()
    {
        DispatcherProvider.SetCurrent(new InlineDispatcherProvider());
        System.Globalization.CultureInfo.CurrentUICulture = System.Globalization.CultureInfo.InvariantCulture;
        Said.Clear();
        GuidesSupport.Announcer = Said.Add;
    }

    public static IEnumerable<object> Walk(object root)
    {
        yield return root;
        IEnumerable<object?> kids = root switch
        {
            Layout layout => layout.Children.Cast<object?>(),
            Border border => [border.Content],
            ContentView content => [content.Content],
            ScrollView scroll => [scroll.Content],
            _ => [],
        };
        foreach (var kid in kids)
        {
            if (kid is null) continue;
            foreach (var descendant in Walk(kid)) yield return descendant;
        }
    }

    public static View? Named(object root, string id) => Walk(root).OfType<View>().FirstOrDefault(v => v.AutomationId == id);

    public static string? TextOf(object root, string id) => Named(root, id) switch
    {
        Label label => label.Text,
        Button button => button.Text,
        _ => null,
    };

    public static void Click(object root, string id)
    {
        var view = Named(root, id) ?? throw new InvalidOperationException($"No view is named '{id}'.");
        if (view is Button button) ((IButtonController)button).SendClicked();
        else Tap(view);
    }

    // TapGestureRecognizer.SendTapped is internal: this is what a platform tap calls.
    public static void Tap(View view)
    {
        var send = typeof(TapGestureRecognizer).GetMethod("SendTapped", BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public)!;
        foreach (var tap in view.GestureRecognizers.OfType<TapGestureRecognizer>().ToList())
        {
            send.Invoke(tap, [.. send.GetParameters().Select(p => p.ParameterType == typeof(View) ? view : (object?)null)]);
        }
    }

    /// <summary>Gives a view the place that a layout pass would give it.</summary>
    public static T At<T>(this T view, double x, double y, double width, double height) where T : View
    {
        view.Frame = new Rect(x, y, width, height);
        return view;
    }

    private sealed class InlineDispatcherProvider : IDispatcherProvider
    {
        private readonly InlineDispatcher _dispatcher = new();
        public IDispatcher GetForCurrentThread() => _dispatcher;
    }

    private sealed class InlineDispatcher : IDispatcher
    {
        public bool IsDispatchRequired => false;

        public bool Dispatch(Action action)
        {
            action();
            return true;
        }

        public bool DispatchDelayed(TimeSpan delay, Action action) => throw new NotSupportedException();

        public IDispatcherTimer CreateTimer() => throw new NotSupportedException();
    }
}

/// <summary>A clock whose timers fire when the test says so.</summary>
internal sealed class ManualTime : TimeProvider
{
    private readonly List<Timer> _timers = [];
    private DateTimeOffset _now = new(2027, 1, 15, 0, 0, 0, TimeSpan.Zero);

    public override DateTimeOffset GetUtcNow() => _now;

    public int Waiting => _timers.Count;

    public override ITimer CreateTimer(TimerCallback callback, object? state, TimeSpan dueTime, TimeSpan period)
    {
        var timer = new Timer(this, () => callback(state), _now + dueTime);
        _timers.Add(timer);
        return timer;
    }

    public void Pass(TimeSpan time)
    {
        _now += time;
        foreach (var timer in _timers.Where(t => t.Due <= _now).ToList())
        {
            _timers.Remove(timer);
            timer.Fire();
        }
    }

    private sealed class Timer(ManualTime owner, Action fire, DateTimeOffset due) : ITimer
    {
        public DateTimeOffset Due => due;
        public void Fire() => fire();
        public bool Change(TimeSpan dueTime, TimeSpan period) => throw new NotSupportedException();
        public void Dispose() => owner._timers.Remove(this);
        public ValueTask DisposeAsync()
        {
            Dispose();
            return ValueTask.CompletedTask;
        }
    }
}

/// <summary>A small app: pages of 400 by 800 with a guide overlay and beacons, and a Shell that is a string.</summary>
internal sealed class TestApp
{
    public TestApp(Action<KlyrooGuidesMauiOptions> configure, IGuideProgressStore? store = null)
    {
        TestSupport.Install();
        Options.CurrentRoute = () => Location;
        Options.Navigate = (route, _) =>
        {
            if (GuideRoutes.From(Location, route) is not null) Go(route);
            return Task.CompletedTask;
        };
        configure(Options);
        Store = store ?? new InMemoryGuideProgressStore();
        Guides = new GuideService(Options.Catalog, Store, Time) { Navigator = Options.Navigate };
    }

    public KlyrooGuidesMauiOptions Options { get; } = new();
    public ManualTime Time { get; } = new();
    public IGuideProgressStore Store { get; }
    public GuideService Guides { get; }
    public string Location { get; private set; } = "";
    public Dictionary<string, TestPage> Pages { get; } = [];
    public TestPage Page => Pages[Location];
    public GuideStage? Stage => Page.Overlay.Stage;

    public TestPage Add(string route, params View[] content) => Pages[route] = new TestPage(this, content);

    public void Go(string route)
    {
        if (Pages.TryGetValue(Location, out var left)) ((IPageController)left).SendDisappearing();
        Location = Pages.Keys.First(page => page == route || page.EndsWith("/" + route, StringComparison.Ordinal));
        Page.Appear();
    }

    public void Press(string id) => TestSupport.Click(Stage ?? throw new InvalidOperationException("No step is shown."), id);
}

internal sealed class TestPage : ContentPage
{
    public TestPage(TestApp app, View[] content)
    {
        var layout = new AbsoluteLayout();
        foreach (var view in content) layout.Add(view);
        Overlay = new KlyGuideOverlay { Guides = app.Guides, Options = app.Options, Time = app.Time };
        Beacons = new KlyGuideBeacons { Guides = app.Guides, Options = app.Options };
        layout.Add(Overlay);
        layout.Add(Beacons);
        Content = Host = new KlyOverlayHost { Content = layout };
        Host.At(0, 0, 400, 800);
        layout.At(0, 0, 400, 800);
    }

    // A page says that it appears only in the window of an app, and its views are loaded there.
    public void Appear()
    {
        if (Window is null) _ = new Window(this) { Parent = new Label() };
        ((IPageController)this).SendAppearing();
    }

    public KlyOverlayHost Host { get; }
    public KlyGuideOverlay Overlay { get; }
    public KlyGuideBeacons Beacons { get; }
}
