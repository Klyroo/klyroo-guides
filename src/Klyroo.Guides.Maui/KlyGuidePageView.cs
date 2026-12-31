using Klyroo.Guides.Maui.Internal;

namespace Klyroo.Guides.Maui;

/// <summary>
/// The base of the views that follow the page they are on: <see cref="KlyGuideOverlay"/> and <see cref="KlyGuideBeacons"/>. They take no room, and draw in the
/// <see cref="KlyOverlayHost"/> around them while the page is the one the user sees.
/// </summary>
public abstract class KlyGuidePageView : ContentView
{
    /// <summary>Identifies <see cref="Route"/>.</summary>
    public static readonly BindableProperty RouteProperty = BindableProperty.Create(nameof(Route), typeof(string), typeof(KlyGuidePageView));

    // The last page that was found in a Shell, and where Shell said it was.
    private static WeakReference<Page>? LastPage { get; set; }
    private static string? LastLocation { get; set; }

    private Page? _page;
    private Shell? _shell;

    private protected KlyGuidePageView()
    {
        InputTransparent = true;
        (WidthRequest, HeightRequest) = (0, 0);
        HorizontalOptions = LayoutOptions.Start;
        VerticalOptions = LayoutOptions.Start;
        AutomationProperties.SetIsInAccessibleTree(this, false);
        Loaded += (_, _) => Follow(true);
        Unloaded += (_, _) => Follow(false);
    }

    /// <summary>The route of the page this view is on, as the guides write it. By default it is found from the location of Shell, see <see cref="KlyrooGuidesMauiOptions.CurrentRoute"/>.</summary>
    public string? Route { get => (string?)GetValue(RouteProperty); set => SetValue(RouteProperty, value); }

    /// <summary>The guides to show. By default they are the ones of <c>UseKlyrooGuides</c>. Set it before the page appears.</summary>
    public GuideService? Guides { get; set; }

    internal KlyrooGuidesMauiOptions? Options { get; set; }

    private protected GuideService Service => field ??= GuidesSupport.RequireGuides(Guides);

    private protected KlyrooGuidesMauiOptions Settings => GuidesSupport.Options(Options);

    private protected bool IsActive { get; private set; }

    private protected KlyOverlayHost Host { get; private set; } = null!;

    private protected Page? CurrentPage => _page;

    /// <summary>The route of this page, by the name the guides give it.</summary>
    private protected string PageRoute => Route ?? (Settings.CurrentRoute() is { } location ? GuideRoutes.NameOf(location, Settings.Catalog) : "");

    /// <summary>
    /// Shell can show a page before it says its location: until then it is still that of the page before, and <see cref="OnNavigated"/> follows.
    /// </summary>
    private protected bool IsLocated()
    {
        if (Route is not null || _shell is null || _page is null) return true;
        var location = Settings.CurrentRoute();
        if (location == LastLocation && LastPage is { } last && last.TryGetTarget(out var page) && !ReferenceEquals(page, _page)) return false;
        (LastPage, LastLocation) = (new(_page), location);
        return true;
    }

    /// <summary>The view is on a page or left it. Called by the platform, and by the tests, which have none.</summary>
    internal void Follow(bool loaded)
    {
        var page = loaded ? PageOf(this) : null;
        if (!ReferenceEquals(page, _page))
        {
            if (_page is not null)
            {
                _page.Appearing -= OnAppearing;
                _page.Disappearing -= OnDisappearing;
            }
            _page = page;
            if (page is not null)
            {
                page.Appearing += OnAppearing;
                page.Disappearing += OnDisappearing;
            }
            if (_shell is not null)
            {
                _shell.Navigating -= GuideRoutes.OnNavigating;
                _shell.Navigated -= OnShellNavigated;
            }
            _shell = page is null ? null : ShellOf(page);
            if (_shell is not null)
            {
                _shell.Navigating += GuideRoutes.OnNavigating;
                _shell.Navigated += OnShellNavigated;
            }
        }
        // The page appeared before its content was loaded, unless it is a tab prepared behind the current one.
        if (page is null) Leave();
        else if (IsShown(page)) Enter();
    }

    private void OnAppearing(object? sender, EventArgs e) => EnterOrMove();

    private void OnDisappearing(object? sender, EventArgs e) => Leave();

    private void OnShellNavigated(object? sender, ShellNavigatedEventArgs e)
    {
        GuideRoutes.OnNavigated();
        if (_page is not null && IsShown(_page)) EnterOrMove();
    }

    private void EnterOrMove()
    {
        if (IsActive) OnNavigated();
        else Enter();
    }

    private void Enter()
    {
        if (IsActive) return;
        Host = KlyOverlayHost.Find(this);
        IsActive = true;
        OnEnter();
    }

    private void Leave()
    {
        if (!IsActive) return;
        IsActive = false;
        OnLeave();
    }

    private protected abstract void OnEnter();

    private protected abstract void OnLeave();

    /// <summary>The page was there before the app said its location, and it can have said it since.</summary>
    private protected abstract void OnNavigated();

    private static Page? PageOf(Element element)
    {
        for (Element? current = element; current is not null; current = current.Parent)
        {
            if (current is Page page) return page;
        }
        return null;
    }

    // The first page is loaded before its Shell is the current one of the app. A modal page is not inside the Shell.
    private static Shell? ShellOf(Page page)
    {
        for (Element? current = page; current is not null; current = current.Parent)
        {
            if (current is Shell shell) return shell;
        }
        return Shell.Current;
    }

    private bool IsShown(Page page)
    {
        if (_shell is { CurrentPage: { } current }) return ReferenceEquals(current, page) || page.Navigation.ModalStack.Contains(page);
        return page.Parent is not TabbedPage tabs || ReferenceEquals(tabs.CurrentPage, page);
    }
}
