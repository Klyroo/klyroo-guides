using static Klyroo.Guides.Maui.Tests.TestSupport;

namespace Klyroo.Guides.Maui.Tests;

/// <summary>The same guides in a real Shell, without a platform under it.</summary>
public sealed class ShellTests : IDisposable
{
    private sealed class ShellApp(Shell shell) : Application
    {
        protected override Window CreateWindow(IActivationState? activationState) => new(shell);
    }

    private readonly KlyrooGuidesMauiOptions _options = new();
    private readonly GuideService _guides;
    private readonly List<ContentPage> _details = [];
    private readonly ContentPage _invoices, _customers;
    private readonly Shell _shell = new();

    public ShellTests()
    {
        Install();
        _options.Add(new Guide("tour")
        {
            Title = "Tour",
            AutoStart = true,
            Steps =
            [
                new("list") { Title = "List", Route = "invoices" },
                new("detail") { Title = "Detail", Route = "details" },
                new("again") { Title = "Again", Route = "invoices" },
                new("other") { Title = "Other", Route = "//main/customers" },
            ],
        });
        _options.Add(new Guide("details-only") { Title = "Details", AutoStart = true, Steps = [new("one") { Title = "One", Route = "details" }] });
        _guides = new GuideService(_options.Catalog, new InMemoryGuideProgressStore()) { Navigator = _options.Navigate };
        (_invoices, _customers) = (NewPage(), NewPage());
        Routing.RegisterRoute("details", new Factory(() =>
        {
            _details.Add(NewPage());
            return _details[^1];
        }));
        var tabs = new TabBar { Route = "main" };
        tabs.Items.Add(new ShellContent { Route = "invoices", Content = _invoices });
        tabs.Items.Add(new ShellContent { Route = "customers", Content = _customers });
        _shell.Items.Add(tabs);
    }

    public void Dispose()
    {
        Routing.UnRegisterRoute("details");
        Application.Current = null;
    }

    private sealed class Factory(Func<Element> create) : RouteFactory
    {
        public override Element GetOrCreate() => create();
        public override Element GetOrCreate(IServiceProvider services) => create();
    }

    private ContentPage NewPage()
    {
        var page = new ContentPage { Content = new KlyOverlayHost { Content = new Grid { Children = { new KlyGuideOverlay { Guides = _guides, Options = _options } } } } };
        ((View)page.Content).At(0, 0, 400, 800);
        return page;
    }

    private static bool Shows(ContentPage page) => ((KlyOverlayHost)page.Content).Layers.Count > 0;

    [Fact]
    public async Task A_guide_opens_the_pages_of_shell_and_goes_back_to_the_ones_that_are_open()
    {
        ((IApplication)new ShellApp(_shell)).CreateWindow(null);
        Assert.Equal("list", _guides.Step?.Id);
        Assert.True(Shows(_invoices));

        await _guides.NextAsync();
        Assert.Equal("//main/invoices/details", _shell.CurrentState.Location.OriginalString);
        Assert.True(Shows(Assert.Single(_details)));
        Assert.False(Shows(_invoices));

        await _guides.NextAsync();
        Assert.Equal("//main/invoices", _shell.CurrentState.Location.OriginalString);
        Assert.Equal("again", _guides.Step?.Id);
        Assert.True(Shows(_invoices));

        await _guides.NextAsync();
        Assert.Equal("//main/customers", _shell.CurrentState.Location.OriginalString);
        Assert.True(Shows(_customers));

        // The user leaves by the tab bar.
        await _shell.GoToAsync("//main/invoices");
        Assert.Null(_guides.Current);
        await _shell.GoToAsync("//main/customers");
        Assert.Equal("other", _guides.Step?.Id);
    }

    [Fact]
    public async Task A_target_that_opens_the_page_of_the_next_step_opens_it_once()
    {
        var button = new KlyButton { Text = "Open" };
        KlyGuide.SetTarget(button, "open");
        button.Clicked += async (_, _) => await _shell.GoToAsync("details");
        ((Grid)((KlyOverlayHost)_invoices.Content).Content!).Add(button);
        button.At(0, 0, 100, 40);
        ((IApplication)new ShellApp(_shell)).CreateWindow(null);
        await _guides.DismissAsync();
        // Shell takes its time, as with an animation or a page that is slow to build.
        _shell.Navigating += async (_, e) =>
        {
            var deferral = e.GetDeferral();
            await Task.Delay(50);
            deferral.Complete();
        };
        await _guides.StartAsync(new Guide("tap")
        {
            Title = "Tap",
            Steps = [new("open") { Title = "Open", Target = "open", Advance = GuideAdvance.TargetClick }, new("there") { Title = "There", Route = "details" }],
        });
        ((IButtonController)button).SendClicked();
        for (var i = 0; i < 100 && (_guides.IsPreparing || _guides.Step?.Id != "there" || _details.Count == 0 || !Shows(_details[0])); i++) await Task.Delay(20, Ct);
        Assert.True(Shows(Assert.Single(_details)));
        Assert.Equal("//main/invoices/details", _shell.CurrentState.Location.OriginalString);
    }

    [Fact]
    public async Task A_guide_starts_by_itself_on_a_page_that_shell_shows_before_it_says_its_location()
    {
        ((IApplication)new ShellApp(_shell)).CreateWindow(null);
        await _guides.DismissAsync();
        await _shell.GoToAsync("details");
        Assert.Equal("details-only", _guides.Current?.Id);
        Assert.True(Shows(_details[0]));
    }
}
