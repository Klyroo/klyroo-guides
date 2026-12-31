using System.Runtime.CompilerServices;
using Klyroo.Guides.Maui.Internal;

namespace Klyroo.Guides.Maui;

/// <summary>
/// Shows the guide that <see cref="GuideService"/> runs on a page: the page goes dark except for the target of the step, and a card beside it holds the text
/// and the buttons. Place one on each page of your guides, anywhere inside its <see cref="KlyOverlayHost"/>.
/// </summary>
/// <remarks>
/// <para>
/// The overlay also starts the guides with <see cref="Guide.AutoStart"/> when their page appears, pauses a guide when the user leaves its page, and continues
/// it when the user comes back.
/// </para>
/// <para>
/// The back button of Android closes the guide. A screen reader is moved to the title of each step and told its text. It cannot reach the page behind a step
/// whose target the user cannot use.
/// </para>
/// </remarks>
/// <example>
/// <code>
/// &lt;kly:KlyOverlayHost&gt;
///     &lt;Grid&gt;
///         &lt;kly:KlyButton Text="New invoice" guides:KlyGuide.Target="new-invoice" /&gt;
///         &lt;guides:KlyGuideOverlay /&gt;
///     &lt;/Grid&gt;
/// &lt;/kly:KlyOverlayHost&gt;
/// </code>
/// </example>
public class KlyGuideOverlay : KlyGuidePageView
{
    /// <summary>Identifies <see cref="Dismissible"/>.</summary>
    public static readonly BindableProperty DismissibleProperty = BindableProperty.Create(nameof(Dismissible), typeof(bool), typeof(KlyGuideOverlay), true);

    /// <summary>Identifies <see cref="StepContent"/>.</summary>
    public static readonly BindableProperty StepContentProperty = BindableProperty.Create(nameof(StepContent), typeof(Func<GuideStep, View?>), typeof(KlyGuideOverlay));

    // What the pages of the app share about the guide that runs: the step that was on the screen, and on which page.
    private static readonly ConditionalWeakTable<GuideService, Session> Sessions = [];

    private readonly GuideTracker _tracker;
    private GuideStep? _step;
    private GuideStage? _stage;
    private KlyOverlayLayer? _layer;
    private View? _target;
    private Action? _unhook;
    private ITimer? _timer;
    private bool _refreshing;
    private bool _pending;

    /// <summary>Creates the overlay.</summary>
    public KlyGuideOverlay()
    {
        _tracker = new GuideTracker(Schedule);
    }

    /// <summary>Shows the close button and lets the back button of Android close the guide. Turn it off only for a guide the user has to finish.</summary>
    public bool Dismissible { get => (bool)GetValue(DismissibleProperty); set => SetValue(DismissibleProperty, value); }

    /// <summary>Builds content for the card of a step, under its text: a picture, a list. It receives the step and returns <see langword="null"/> for none.</summary>
    public Func<GuideStep, View?>? StepContent { get => (Func<GuideStep, View?>?)GetValue(StepContentProperty); set => SetValue(StepContentProperty, value); }

    internal TimeProvider Time { get; set; } = TimeProvider.System;

    internal GuideStage? Stage => _stage;

    private Session State => Sessions.GetOrCreateValue(Service);

    private sealed class Session
    {
        public GuideStep? Seen { get; set; }
        public WeakReference<Page>? On { get; set; }
    }

    private protected override void OnEnter()
    {
        Service.AttachProvider();
        Service.Changed += Schedule;
        GuideTargets.Changed += Schedule;
        Host.LayersChanged += OnLayoutChanged;
        Host.SizeChanged += OnLayoutChanged;

        // The user went to another page than the one of the step. A step that waits for a click or an action can lead to it: that one stays.
        if (Service.Step is { Advance: GuideAdvance.Button } step && !Service.IsPreparing && ReferenceEquals(State.Seen, step) && !IsPageOfStep()) Service.Pause();
        OnNavigated();
        Refresh();
    }

    private protected override void OnNavigated()
    {
        // Asked each time, also while a guide runs: the answer for the next page depends on it.
        var located = IsLocated();
        if (located && Service.Step is null) _ = GuidesSupport.ActAsync(() => Service.OpenForPageAsync(PageRoute));
    }

    private bool IsPageOfStep() => State.On is { } on && on.TryGetTarget(out var page) && ReferenceEquals(page, CurrentPage);

    private protected override void OnLeave()
    {
        Service.Changed -= Schedule;
        GuideTargets.Changed -= Schedule;
        Host.LayersChanged -= OnLayoutChanged;
        Host.SizeChanged -= OnLayoutChanged;
        var pause = _step is { Advance: GuideAdvance.Button } step && _stage is not null && ReferenceEquals(Service.Step, step) && !Service.IsPreparing;
        Reset();
        if (pause) Service.Pause();
    }

    private void OnLayoutChanged(object? sender, EventArgs e) => Schedule();

    // Many things change at once when a page is laid out: one look after them is enough.
    private void Schedule()
    {
        if (_pending || _refreshing || !IsActive) return;
        _pending = true;
        GuidesSupport.Post(this, () =>
        {
            _pending = false;
            Refresh();
        });
    }

    private void Refresh()
    {
        if (!IsActive || _refreshing) return;
        _refreshing = true;
        try
        {
            Update();
        }
        finally
        {
            _refreshing = false;
        }
    }

    private void Update()
    {
        if (Service.Step is not { } step || Service.IsPreparing)
        {
            var last = Service.Step is null ? _target : null;
            Reset();
            // At the end, a screen reader continues from the last thing the guide showed.
            if (last is not null && GuideTargets.IsVisible(last)) GuidesSupport.FocusSemantics(last);
            return;
        }
        if (!ReferenceEquals(step, _step)) Reset();
        _step = step;

        View? target = null;
        if (step.Target is { } name)
        {
            var views = GuideTargets.In(Host, name);
            _tracker.Follow(views);
            target = _target is not null && views.Contains(_target) && GuideTargets.IsVisible(_target) ? _target : views.Find(GuideTargets.IsVisible);
            var modal = Host.Layers.LastOrDefault(l => l.Options.Modal && !ReferenceEquals(l, _layer));
            var covered = modal is not null && !(target is not null && GuideTargets.IsInside(target, modal.Content));
            if (target is null || covered)
            {
                Conceal();
                // Time does not count while a dialog covers the page: the user has to close it first.
                if (target is null && modal is null) Expect(step);
                else StopWaiting();
                return;
            }
            // The dialog of the target opened over the guide.
            if (_layer is not null && modal is not null && Above(modal)) Conceal();
        }
        StopWaiting();
        if (_stage is null || !ReferenceEquals(target, _target)) Present(step, target);
        else _stage.Arrange();
    }

    private bool Above(KlyOverlayLayer other)
    {
        foreach (var layer in Host.Layers)
        {
            if (ReferenceEquals(layer, other)) return false;
            if (ReferenceEquals(layer, _layer)) return true;
        }
        return false;
    }

    private void Present(GuideStep step, View? target)
    {
        var again = ReferenceEquals(State.Seen, step);
        Conceal();
        _target = target;
        var (card, title) = BuildCard(step);
        _stage = new GuideStage(Host, card, step.Placement, dim: true, step.IsTargetUsable) { Target = target };
        // Modal only when the page cannot be used: it hides the page from screen readers, and the target with it.
        _layer = Host.Show(_stage, new KlyOverlayLayerOptions { Modal = !step.IsTargetUsable, Dim = false, Dismissible = Dismissible, Transition = KlyOverlayTransition.None });
        _layer.Dismissed += (_, _) => _ = GuidesSupport.ActAsync(Service.DismissAsync);
        if (target is not null && step.Advance == GuideAdvance.TargetClick) _unhook = OnTapped(target, () => EndByTap(step));
        _stage.Arrange();
        (State.Seen, State.On) = (step, CurrentPage is { } page ? new(page) : null);
        if (again) return;
        if (target is not null) Reveal(target);
        Say(step, title);
    }

    private void EndByTap(GuideStep step)
    {
        if (ReferenceEquals(Service.Step, step)) _ = GuidesSupport.ActAsync(Service.NextAsync);
    }

    // The focus reads the title. The rest is announced after it, so that nothing is said twice.
    private void Say(GuideStep step, View title)
    {
        var texts = Settings.CurrentTexts;
        var position = Service.Count > 1 ? $"{texts.StepOf(Service.Position, Service.Count)}. " : "";
        var said = position + (title.Handler is null ? $"{step.Title.Value}. " : "") + step.Text.Value;
        GuidesSupport.FocusSemantics(title);
        GuidesSupport.Announcer(said.Trim());
    }

    private void Reveal(View target)
    {
        for (Element? element = target.Parent; element is not null && !ReferenceEquals(element, Host); element = element.Parent)
        {
            if (element is not ScrollView { Width: > 0 } scroll) continue;
            var (box, view) = (Host.BoundsOf(target), Host.BoundsOf(scroll));
            if (!view.Contains(box)) _ = scroll.ScrollToAsync(target, ScrollToPosition.Center, Handler is not null);
        }
    }

    // A button has its own gesture and says when it is clicked. A field is used when it takes the focus.
    private static Action OnTapped(View target, Action tapped)
    {
        EventHandler onClicked = (_, _) => tapped();
        switch (target)
        {
            case Button button:
                button.Clicked += onClicked;
                return () => button.Clicked -= onClicked;
            case ImageButton button:
                button.Clicked += onClicked;
                return () => button.Clicked -= onClicked;
            case InputView or Picker or DatePicker or TimePicker:
                EventHandler<FocusEventArgs> onFocused = (_, _) => tapped();
                target.Focused += onFocused;
                return () => target.Focused -= onFocused;
            default:
                var tap = new TapGestureRecognizer();
                tap.Tapped += (_, _) => tapped();
                target.GestureRecognizers.Add(tap);
                return () => target.GestureRecognizers.Remove(tap);
        }
    }

    private void Expect(GuideStep step)
    {
        if (_timer is not null) return;
        _timer = Time.CreateTimer(_ => GuidesSupport.Post(this, () => Expire(step)), null, Settings.TargetTimeout, Timeout.InfiniteTimeSpan);
    }

    private void Expire(GuideStep step)
    {
        if (!IsActive || _timer is null || _stage is not null || !ReferenceEquals(Service.Step, step)) return;
        StopWaiting();
        // It was there and left: the user is somewhere else in the app.
        if (ReferenceEquals(State.Seen, step)) Service.Pause();
        else _ = GuidesSupport.ActAsync(() => Service.ReportMissingTargetAsync(step.Id));
    }

    private void StopWaiting()
    {
        _timer?.Dispose();
        _timer = null;
    }

    private void Conceal()
    {
        _unhook?.Invoke();
        _unhook = null;
        if (_layer is { } layer)
        {
            _layer = null;
            Host.Hide(layer);
        }
        _stage = null;
        _target = null;
    }

    private void Reset()
    {
        StopWaiting();
        Conceal();
        _tracker.Stop();
        _step = null;
    }

    private (Border Card, Label Title) BuildCard(GuideStep step)
    {
        var texts = Settings.CurrentTexts;
        var title = GuidesSupport.Heading(step.Title.Value, 16, "guide-title");
        var body = new VerticalStackLayout { Spacing = 8 };
        if (Service.Count > 1 || Dismissible) body.Add(BuildHeader(texts));
        body.Add(title);
        if (!step.Text.IsEmpty)
        {
            var text = GuidesSupport.Text(step.Text.Value, 14, KlyMauiTheme.Text);
            text.AutomationId = "guide-text";
            body.Add(text);
        }
        if (StepContent?.Invoke(step) is { } content) body.Add(content);
        foreach (var choice in step.Choices)
        {
            var button = GuidesSupport.Button(choice.Label.Value, $"guide-choice-{choice.Id}", KlyButtonVariant.Outline, KlyColor.Neutral, () => _ = GuidesSupport.ActAsync(() => Service.ChooseAsync(choice.Id)));
            button.Block = true;
            body.Add(button);
        }

        var footer = new HorizontalStackLayout { Spacing = 8, HorizontalOptions = LayoutOptions.End, Margin = new Thickness(0, 8, 0, 0) };
        if (Service.CanGoBack) footer.Add(GuidesSupport.Button(texts.Back, "guide-back", KlyButtonVariant.Ghost, KlyColor.Neutral, () => _ = GuidesSupport.ActAsync(Service.BackAsync)));
        if (step.Advance == GuideAdvance.Button && step.Choices.Count == 0)
        {
            footer.Add(GuidesSupport.Button(Service.IsLastStep ? texts.Done : texts.Next, "guide-next", KlyButtonVariant.Solid, KlyColor.Primary, () => _ = GuidesSupport.ActAsync(Service.NextAsync)));
        }
        if (footer.Count > 0) body.Add(footer);
        var card = GuidesSupport.Card(new ScrollView { Content = body });
        card.AutomationId = "guide-card";
        return (card, title);
    }

    private Grid BuildHeader(GuidesTexts texts)
    {
        var header = new Grid { ColumnDefinitions = [new ColumnDefinition(GridLength.Star), new ColumnDefinition(GridLength.Auto)], MinimumHeightRequest = 24 };
        if (Service.Count > 1)
        {
            var progress = GuidesSupport.Text(texts.StepOf(Service.Position, Service.Count), 12, KlyMauiTheme.TextMuted);
            progress.AutomationId = "guide-progress";
            progress.VerticalOptions = LayoutOptions.Center;
            header.Add(progress);
        }
        if (Dismissible)
        {
            var close = GuidesSupport.CloseButton(texts.Close, "guide-close", () => _ = GuidesSupport.ActAsync(Service.DismissAsync));
            header.Add(close, 1);
        }
        return header;
    }
}
