using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Microsoft.Maui.Accessibility;
using Microsoft.Maui.ApplicationModel;
using Microsoft.Maui.Controls.Shapes;

namespace Klyroo.Guides.Maui.Internal;

/// <summary>Small helpers shared by the views of the package.</summary>
internal static class GuidesSupport
{
    /// <summary>What a screen reader is told. Replaced by the tests, which have none.</summary>
    internal static Action<string> Announcer { get; set; } = AnnounceNow;

    private static IServiceProvider? Services => IPlatformApplication.Current?.Services;

    public static GuideService RequireGuides(GuideService? own) => own ?? Services?.GetService<GuideService>() ?? throw new InvalidOperationException(
        "Klyroo.Guides is not registered. Call builder.UseKlyrooGuides() in MauiProgram.cs (using Klyroo.Guides.Maui), or set the Guides property of the view.");

    public static KlyrooGuidesMauiOptions Options(KlyrooGuidesMauiOptions? own) => own ?? Services?.GetService<KlyrooGuidesMauiOptions>() ?? Default;

    private static KlyrooGuidesMauiOptions Default { get; } = new();

    public static ILogger? Log(IServiceProvider? services = null) => (services ?? Services)?.GetService<ILoggerFactory>()?.CreateLogger("Klyroo.Guides");

    /// <summary>Runs an action of the user. A store that fails must not take the app down with it: the guide goes on, and the log says it.</summary>
    public static async Task ActAsync(Func<Task> act)
    {
        try
        {
            await act();
        }
        catch (Exception e)
        {
            Log()?.LogError(e, "The progress of the guides could not be read or stored.");
        }
    }

    /// <summary>Runs an action on the UI thread, after the events in progress; at once in a unit test, which has no UI thread.</summary>
    public static void Post(Element owner, Action action)
    {
        IDispatcher? dispatcher;
        try
        {
            dispatcher = owner.Dispatcher;
        }
        catch (InvalidOperationException)
        {
            // No app and no dispatcher on this thread: there is no UI thread to go to.
            dispatcher = null;
        }
        if (dispatcher is null || !dispatcher.Dispatch(action)) action();
    }

    private static void AnnounceNow(string text)
    {
        try
        {
            SemanticScreenReader.Default.Announce(text);
        }
        catch (NotImplementedException)
        {
            // The plain framework target has no screen reader.
        }
        catch (FeatureNotSupportedException)
        {
            // The platform has no announcement service.
        }
    }

    /// <summary>Moves the focus of the screen reader to a view that is on the screen.</summary>
    public static void FocusSemantics(View? view)
    {
        if (view?.Handler is not null) view.SetSemanticFocus();
    }

    public static bool IsRtl(VisualElement view) => ((IVisualElementController)view).EffectiveFlowDirection.HasFlag(EffectiveFlowDirection.RightToLeft);

    public static void SetThemeColor(this BindableObject target, BindableProperty property, KlyThemeColor color) => target.SetAppThemeColor(property, color.Light, color.Dark);

    public static void SetStroke(this Border border, KlyThemeColor color) =>
        border.SetAppTheme<Brush>(Border.StrokeProperty, new SolidColorBrush(color.Light), new SolidColorBrush(color.Dark));

    /// <summary>The surface of the cards: that of the menus and the dialogs of Klyroo.UI.Maui.</summary>
    public static Border Card(View content)
    {
        var card = new Border { StrokeThickness = 1, Padding = 16, StrokeShape = new RoundRectangle { CornerRadius = KlyMauiTheme.Radius }, Content = content };
        card.SetThemeColor(VisualElement.BackgroundColorProperty, KlyThemeColor.FromHex("#ffffff", "#121820"));
        card.SetStroke(KlyMauiTheme.Border);
        card.Shadow = new Shadow { Brush = new SolidColorBrush(Color.FromArgb("#09090b")), Offset = new Point(0, 4), Radius = 12, Opacity = 0.25f };
        return card;
    }

    public static Label Text(string text, double size, KlyThemeColor color, bool strong = false)
    {
        var label = new Label { Text = text, FontSize = size, LineBreakMode = LineBreakMode.WordWrap, FontAttributes = strong ? FontAttributes.Bold : FontAttributes.None };
        label.SetThemeColor(Label.TextColorProperty, color);
        return label;
    }

    public static Label Heading(string text, double size, string id)
    {
        var heading = Text(text, size, KlyMauiTheme.TextHighlighted, strong: true);
        heading.AutomationId = id;
        SemanticProperties.SetHeadingLevel(heading, SemanticHeadingLevel.Level2);
        return heading;
    }

    public static KlyButton Button(string text, string id, KlyButtonVariant variant, KlyColor color, Action clicked)
    {
        var button = new KlyButton { Text = text, AutomationId = id, Variant = variant, Color = color };
        button.Clicked += (_, _) => clicked();
        return button;
    }

    /// <summary>A cross in a 40 point touch target, named for a screen reader.</summary>
    public static Border CloseButton(string label, string id, Action clicked)
    {
        var button = new Border
        {
            StrokeThickness = 0, Padding = 10, MinimumWidthRequest = 40, MinimumHeightRequest = 40, AutomationId = id, BackgroundColor = Colors.Transparent,
            StrokeShape = new RoundRectangle { CornerRadius = KlyMauiTheme.Radius }, HorizontalOptions = LayoutOptions.End,
            Content = new KlyIcon { Name = KlyIconNames.Close, Size = KlySize.Md, IconColor = KlyMauiTheme.TextMuted, HorizontalOptions = LayoutOptions.Center, VerticalOptions = LayoutOptions.Center },
        };
        SemanticProperties.SetDescription(button, label);
        var tap = new TapGestureRecognizer();
        tap.Tapped += (_, _) => clicked();
        button.GestureRecognizers.Add(tap);
        return button;
    }
}
