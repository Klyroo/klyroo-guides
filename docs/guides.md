# Guides

Recipes for the tasks that come after [Getting started](getting-started.md). Each one is independent.

- [Start a guide by itself](#start-a-guide-by-itself)
- [Start a guide from a button](#start-a-guide-from-a-button)
- [Guide the user across pages](#guide-the-user-across-pages)
- [Wait for the user to do something](#wait-for-the-user-to-do-something)
- [Ask the user where to go](#ask-the-user-where-to-go)
- [Show a getting started checklist](#show-a-getting-started-checklist)
- [Point out something new with a beacon](#point-out-something-new-with-a-beacon)
- [Leave out a step or a guide](#leave-out-a-step-or-a-guide)
- [Show a guide again after a change](#show-a-guide-again-after-a-change)
- [Prepare the page for a step](#prepare-the-page-for-a-step)
- [Point into a dialog](#point-into-a-dialog)
- [Keep the progress with the account](#keep-the-progress-with-the-account)
- [Send events to your analytics](#send-events-to-your-analytics)
- [Add a picture to a step](#add-a-picture-to-a-step)
- [Choose where the card goes](#choose-where-the-card-goes)
- [Restyle a guide](#restyle-a-guide)
- [Translate a guide](#translate-a-guide)
- [Guide the user in a native MAUI app](#guide-the-user-in-a-native-maui-app)
- [Test your guides](#test-your-guides)

## Start a guide by itself

Set `AutoStart`, and give the first step the `Route` of the page the guide is about:

```csharp
builder.Services.AddKlyrooGuides(g => g.Add(new Guide("reports-tour")
{
    Title = "Read a report",
    AutoStart = true,
    Steps = [new("filters") { Title = "Start with the period", Target = "report-filters", Route = "reports" }],
}));
```

The guide opens the first time a user reaches `/reports`. The query string does not count, so `/reports?year=2026` is the same page. Once the user completes or closes it, it does not come back. Without a `Route` it opens on the first page the user sees.

When two guides could open on a page, the first one added wins, and the other opens on the next visit.

## Start a guide from a button

Inject `GuideService` in an interactive component:

```razor
@inject GuideService Guides

<KlyButton Label="Show me how" OnClick="@(() => Guides.StartAsync("reports-tour"))" />
```

It starts at the first step, whether the user has seen the guide or not. `StartAsync("reports-tour", resume: true)` continues at the step the user had reached.

The button and the provider need the same services. With a provider in the layout that has the render mode of your pages, they have.

## Guide the user across pages

Give a `Route` to each step that is on another page than the one before it:

```csharp
Steps =
[
    new("list") { Title = "Your customers", Target = "customer-list", Route = "customers" },
    new("import") { Title = "Bring them from a file", Target = "import-button" },
    new("billing") { Title = "Then set how they pay", Target = "billing-form", Route = "settings/billing" },
]
```

A route is relative to the base address of the app, and `""` is the home page. The guide goes to the page, waits for the target, and shows the step. Back returns to the page of the previous step.

When the user leaves the page by another way, the guide pauses. It continues when the user comes back to the page of the step.

## Wait for the user to do something

A step with `GuideAdvance.TargetClick` has no Next button. A click on its target moves on:

```csharp
new("open") { Title = "Open the menu", Target = "account-menu", Advance = GuideAdvance.TargetClick }
```

For anything longer than a click, use `GuideAdvance.App` and say when it is done:

```csharp
new("save") { Title = "Fill in the form", Text = "The guide goes on when the customer is saved.", Target = "customer-form", Advance = GuideAdvance.App }
```

```csharp
private async Task SaveAsync()
{
    await Customers.AddAsync(_customer);
    await Guides.CompleteStepAsync("first-customer", "save");
}
```

`CompleteStepAsync` does nothing unless this step is the current one, so the page calls it every time without asking whether a guide runs.

In both cases the user can use the target while the step is shown, and the rest of the page stays dark. To let the user try the target of a step that has a Next button, set `Interactive = true`.

## Ask the user where to go

A step can ask a question. Each answer is a `GuideChoice`: a button that leads to a step.

```csharp
new Guide("contacts")
{
    Title = "Bring your contacts",
    Steps =
    [
        new("source")
        {
            Title = "Where are your contacts?",
            Choices =
            [
                new("file") { Label = "In a spreadsheet", NextStepId = "upload" },
                new("crm") { Label = "In another tool", NextStepId = "connect" },
                new("none") { Label = "I start from nothing", NextStepId = Guide.End },
            ],
        },
        new("connect") { Title = "Choose the tool", Target = "connectors", NextStepId = "review" },
        new("upload") { Title = "Drop the file here", Target = "upload" },
        new("review") { Title = "Check the list, and import", Target = "contact-list" },
    ],
}
```

- A choice without `NextStepId` goes to the next step of the list, and `Guide.End` completes the guide.
- `NextStepId` on a step does the same for its Next button. Here `connect` jumps over `upload`.
- Back returns to the step the user really saw, whatever the order of the list.
- The counter follows the path of the user: it says "of 3" here, since nobody sees both `connect` and `upload`.

A guide that could turn forever, or that names a step it does not have, is refused when you add it. A choice can still go back to an earlier step, since it is the user who asks for it.

`GuideEventKind.ChoiceMade` tells your analytics which answer was given, in `GuideEvent.Choice`. From your own code, `await Guides.ChooseAsync("file")` gives the answer.

## Show a getting started checklist

```razor
<KlyGuideChecklist Title="Set up your workspace" GuideIds="@(["first-customer", "first-invoice", "invite-team"])" HideWhenCompleted />
```

Without `GuideIds` it lists every guide of the app. Each line has the `Title` and `Description` of the guide and a button: Start, Continue or Show again. `HideWhenCompleted` takes the whole card away once everything is done.

## Point out something new with a beacon

A guide takes the screen. A beacon is a dot on one element, and the user opens it or not. Add the beacons next to the guides:

```csharp
builder.Services.AddKlyrooGuides(g => g
    .Add(new Guide("reports-tour") { Title = "Read a report", Steps = [new("filters") { Title = "Start with the period", Target = "report-filters", Route = "reports" }] })
    .AddBeacon(new("export")
    {
        Target = "export-button",
        Title = "New: export to Excel",
        Text = "The file keeps your filters and the order of the columns.",
        Route = "invoices",
    })
    .AddBeacon(new("reports") { Target = "reports-link", Title = "Learn to read a report", GuideId = "reports-tour" }));
```

And the component once, next to the provider, with the same render mode:

```razor
<KlyGuideProvider @rendermode="InteractiveServer" />
<KlyGuideBeacons @rendermode="InteractiveServer" />
```

- `Target` is a `data-guide` name, as for a step. A dot whose target is not on the page, or that the user cannot see, does not show.
- With a `Text`, the dot opens a small card. "Got it" dismisses the beacon for good. Escape or a click elsewhere only closes the card.
- With a `GuideId` and no `Text`, the dot starts the guide. With both, the card has a "Show me how" button. The beacon goes away once the guide is completed or closed.
- Without a `Route`, the beacon shows on every page that has its target.
- `Version` and `AvailableWhen` work as they do for a guide.

The dismissal goes to the same `IGuideProgressStore` as the progress of the guides, under `beacon:export`. `await Guides.ResetBeaconAsync("export")` shows the beacon again.

One or two beacons on a page are discovered. Ten are ignored: remove the ones of the last release when you add new ones.

## Leave out a step or a guide

`SkipWhen` is called each time the guide looks for a step, and `AvailableWhen` when it looks for a guide:

```csharp
new Guide("team")
{
    Title = "Work as a team",
    AvailableWhen = () => features.IsEnabled("teams"),
    Steps =
    [
        new("invite") { Title = "Invite someone", Target = "invite", Route = "team" },
        new("roles") { Title = "Choose what they can do", Target = "roles", SkipWhen = () => !features.IsEnabled("roles") },
    ],
}
```

The counter of the card ("Step 2 of 4") counts only the steps this user sees.

The guides are registered once for the whole app, so these functions cannot read a scoped service such as the current user. When the answer depends on the user, build the guide in a component, where you have the user, and start it with `StartAsync(guide)`: a guide does not have to be in the catalog. Only the guides of the catalog open by themselves and are listed by the checklist.

A condition is not a protection. It hides a step; your pages and endpoints still have to check what a user may do.

## Show a guide again after a change

Raise `Version` when the guide changed enough to be worth a second look:

```csharp
new Guide("reports-tour") { Title = "Read a report", Version = 2, AutoStart = true, Steps = [/* ... */] }
```

Progress stored for version 1 then counts as not started. Leave the version alone for a reworded text or a moved step: the progress is stored by the id of the step, so a user in the middle of the guide continues at the right one. `await Guides.ResetAsync("reports-tour")` forgets the progress of the current user only.

## Prepare the page for a step

When the target is in something closed, such as a drawer, a tab or a dialog, open it as the step comes. `OnBeforeShowAsync` runs before the guide looks for the target, and `OnAfterLeaveAsync` once the guide has left the step, by any way: Next, Back, a choice, Escape, or a user who changes page.

The guides are shared by all users, so a hook reaches the page through a scoped service of yours:

```csharp
public sealed class PageState
{
    public bool FiltersOpen { get; private set; }

    public event Action? Changed;

    public void ShowFilters(bool open)
    {
        FiltersOpen = open;
        Changed?.Invoke();
    }
}
```

```csharp
builder.Services.AddScoped<PageState>();
builder.Services.AddKlyrooGuides(g => g.Add(new Guide("filters")
{
    Title = "Find a customer",
    Steps =
    [
        new("country")
        {
            Title = "Choose a country",
            Target = "country",
            Route = "customers",
            OnBeforeShowAsync = (context, cancellationToken) => ShowFilters(context, true),
            OnAfterLeaveAsync = context => ShowFilters(context, false),
        },
    ],
}));

static Task ShowFilters(GuideStepContext context, bool open)
{
    context.Services!.GetRequiredService<PageState>().ShowFilters(open);
    return Task.CompletedTask;
}
```

The page listens to the service:

```razor
@implements IDisposable
@inject PageState State

<KlyDrawer Title="Filters" Open="State.FiltersOpen" OpenChanged="State.ShowFilters">
    <Body><KlyInput data-guide="country" Placeholder="Country" /></Body>
</KlyDrawer>

@code {
    protected override void OnInitialized() => State.Changed += OnChanged;

    private void OnChanged() => InvokeAsync(StateHasChanged);

    public void Dispose() => State.Changed -= OnChanged;
}
```

What to expect from a hook:

- **It can take time.** After a moment the guide goes away, and it comes back when the task ends. The five seconds a step waits for its target start after it. For a page that takes longer to load its data, change them for the app: `AddKlyrooGuides(g => g.TargetTimeout = TimeSpan.FromSeconds(15))`.
- **It can be canceled.** The token is canceled when the guide leaves the step before the task ends. Pass it on to what you wait for. The next step waits until the hook has stopped, so two hooks never run at once.
- **It can fail.** The step shows anyway, or is left out when its target is not there. The exception is in the log and in `GuideEventKind.Failed`. It never reaches the code that moved the guide.
- **The second hook runs whenever the first one started**, even when the first one failed or was canceled. It is the place to close what the first one opened.

In a component, a guide you start with `StartAsync(guide)` can use the fields of the component in its hooks.

## Point into a dialog

The guide follows its target into a modal dialog: a `<dialog>` opened with `showModal()`, a `KlyModal` or a `KlyDrawer`. There is nothing to set. Open the dialog with [a hook](#prepare-the-page-for-a-step), or let the user open it:

```csharp
Steps =
[
    new("open") { Title = "Add a customer", Target = "new-customer", Advance = GuideAdvance.TargetClick },
    new("name") { Title = "Start with the name", Target = "customer-name", Interactive = true },
    new("save") { Title = "Then save", Target = "customer-save", Advance = GuideAdvance.App },
    new("list") { Title = "Here it is", Target = "customer-list" },
]
```

A step without a target stays above the dialog of the step before it. A step whose target is behind the dialog, such as `list`, waits until the dialog closes. Escape closes the guide and leaves the dialog open.

## Keep the progress with the account

The default store is the local storage of the browser: each browser has its own progress. To keep it with the user, implement `IGuideProgressStore` and register it as a scoped service:

```csharp
builder.Services.AddKlyrooGuides(g => { /* the guides */ });
builder.Services.AddScoped<IGuideProgressStore, DatabaseGuideProgressStore>();
```

```csharp
public sealed class DatabaseGuideProgressStore(IDbContextFactory<AppDb> databases, AuthenticationStateProvider users) : IGuideProgressStore
{
    public async Task<IReadOnlyList<GuideProgress>> LoadAsync(CancellationToken cancellationToken = default)
    {
        var user = await UserIdAsync();
        await using var db = await databases.CreateDbContextAsync(cancellationToken);
        var rows = await db.GuideProgress.Where(r => r.UserId == user).ToListAsync(cancellationToken);
        return [.. rows.Select(r => new GuideProgress(r.GuideId, r.Version, r.Status, r.StepId, r.UpdatedAt) { Visited = r.Visited })];
    }

    public async Task SaveAsync(GuideProgress progress, CancellationToken cancellationToken = default)
    {
        var user = await UserIdAsync();
        await using var db = await databases.CreateDbContextAsync(cancellationToken);
        var row = await db.GuideProgress.FindAsync([user, progress.GuideId], cancellationToken);
        if (row is null) db.GuideProgress.Add(row = new GuideProgressRow { UserId = user, GuideId = progress.GuideId });
        (row.Version, row.Status, row.StepId, row.UpdatedAt) = (progress.Version, progress.Status, progress.StepId, progress.UpdatedAt);
        row.Visited = progress.Visited?.ToList();
        await db.SaveChangesAsync(cancellationToken);
    }

    public async Task RemoveAsync(string guideId, CancellationToken cancellationToken = default)
    {
        var user = await UserIdAsync();
        await using var db = await databases.CreateDbContextAsync(cancellationToken);
        await db.GuideProgress.Where(r => r.UserId == user && r.GuideId == guideId).ExecuteDeleteAsync(cancellationToken);
    }

    private async Task<string> UserIdAsync() =>
        (await users.GetAuthenticationStateAsync()).User.FindFirstValue(ClaimTypes.NameIdentifier)
        ?? throw new InvalidOperationException("Guides are for signed-in users.");
}
```

`GuideProgressRow` is an entity of yours, with the user and the guide as its key. `Visited` is a `List<string>?`: the steps before the current one, for Back in a guide with [choices](#ask-the-user-where-to-go). A store that does not keep it still works: Back then follows the shortest path to the step. The user comes from the server, never from the browser: in a WebAssembly app, the store calls an endpoint of yours that reads the user from the request.

When a store fails, the guide goes on and the error is written to the log. To keep the progress as text in one column, use `GuideProgress.Serialize` and `GuideProgress.Deserialize`.

## Send events to your analytics

```csharp
Guides.Occurred += e =>
    logger.LogInformation("Guide {Guide}: {What} at {Step}", e.Guide.Id, e.Kind, e.Step?.Id);
```

Subscribe in a component that lives as long as the page, such as an interactive component of the layout, and unsubscribe when it goes. `Dismissed` with its step says where people give up, `TargetMissing` that a step points at something that is not there, and `Failed` that a hook threw, with its `Exception`.

## Add a picture to a step

`StepContent` adds content under the text. It receives the step:

```razor
<KlyGuideProvider>
    <StepContent>
        @if (context.Id == "welcome")
        {
            <img src="images/welcome.png" alt="The dashboard of a new workspace" class="mt-2 rounded" />
        }
    </StepContent>
</KlyGuideProvider>
```

A component with content cannot have a render mode of its own. In an app whose layout is static, wrap the provider in a small component of yours and give the render mode to that one.

## Choose where the card goes

The card sits below its target. Set `Placement` on the `GuideStep` to prefer another side:

```csharp
new("export") { Title = "Take it with you", Target = "export-button", Placement = GuidePlacement.Start }
```

`GuidePlacement` has `Bottom`, `Top`, `Start` and `End`. `Start` is the left of the target, or its right in a right-to-left page. When the side you ask for has no room, the card takes another one.

## Restyle a guide

The components follow the [slots of Klyroo.UI](https://ui.klyroo.xyz/). For the whole app:

```csharp
builder.Services.AddKlyrooGuides(g =>
{
    g.Guide.Slot("mask", "bg-black/70").Slot("card", "w-96");
    g.Checklist.Slot("root", "shadow-lg");
    g.Beacon.Slot("dot", "bg-(--klyroo-info)").Slot("pulse", "hidden");
});
```

For one instance, `Ui="@(new GuideUi { Card = "w-96" })"` or `GuideChecklistUi` and `GuideBeaconUi`. The slots of a guide are `root`, `mask`, `highlight`, `card`, `header`, `progress`, `close`, `title`, `text`, `body`, `choices` and `footer`. Those of the beacons are `root`, `beacon` (the button), `pulse`, `dot`, `card`, `title`, `text` and `footer`. Your app has to compile the classes you add: `klyroo-guides.css` only has the ones the library uses.

`Dismissible="false"` on the provider removes the close button and Escape. Keep it for a guide the user has to finish, such as a safety instruction.

## Translate a guide

The buttons and counters follow the locale of Klyroo.UI. Your own texts are yours to translate. They are of type `GuideText`, which takes a string or a function. Give a function, and it is called each time the text is shown:

```csharp
new Guide("first-invoice")
{
    Title = new(() => Strings.FirstInvoiceTitle),
    Steps = [new("welcome") { Title = new(() => Strings.Welcome), Text = new(() => Strings.WelcomeText) }],
}
```

Change a built-in text with `AddKlyrooGuides(g => g.Texts("fr", t => t with { Done = "Compris" }))`.

The built-in texts are one `GuidesTexts` record per language. `GuidesLocales.Tables` lists them by language code, so you can see what there is to change.

## Guide the user in a native MAUI app

`Klyroo.Guides.Maui` shows the same guides on native .NET MAUI pages, with no web view. It is built from source, see [its README](../src/Klyroo.Guides.Maui/README.md) for the setup and the limits. Register the guides in `MauiProgram.cs`. A `Route` is a route of your Shell:

```csharp
builder.UseMauiApp<App>().UseKlyrooGuides(g => g
    .Add(new Guide("first-invoice")
    {
        Title = "Send your first invoice",
        AutoStart = true,
        Steps =
        [
            new("create") { Title = "Create it here", Text = "Tap the button to go on.", Target = "new-invoice", Route = "//main/invoices", Advance = GuideAdvance.TargetClick },
            new("customer") { Title = "Choose the customer", Target = "customer", Route = "invoice", Interactive = true },
        ],
    })
    .AddBeacon(new GuideBeacon("export") { Title = "New: export", Text = "Get the list as a file.", Target = "export", Route = "//main/invoices" }));
```

Name the views with `KlyGuide.Target`, and put a `KlyGuideOverlay` on each page that has a step, inside a `KlyOverlayHost`:

```xml
<ContentPage xmlns="http://schemas.microsoft.com/dotnet/2021/maui"
             xmlns:x="http://schemas.microsoft.com/winfx/2009/xaml"
             xmlns:kly="clr-namespace:Klyroo.UI.Maui;assembly=Klyroo.UI.Maui"
             xmlns:guides="clr-namespace:Klyroo.Guides.Maui;assembly=Klyroo.Guides.Maui"
             x:Class="MyApp.InvoicesPage">
    <kly:KlyOverlayHost>
        <Grid RowDefinitions="Auto,*" Padding="16">
            <HorizontalStackLayout Spacing="8">
                <kly:KlyButton Text="New invoice" guides:KlyGuide.Target="new-invoice" />
                <kly:KlyButton Text="Export" guides:KlyGuide.Target="export" />
            </HorizontalStackLayout>
            <guides:KlyGuideChecklist Grid.Row="1" VerticalOptions="Start" />
            <guides:KlyGuideOverlay />
            <guides:KlyGuideBeacons />
        </Grid>
    </kly:KlyOverlayHost>
</ContentPage>
```

Branches, hooks, conditions, versions and `CompleteStepAsync` work as in the recipes above. Inject `GuideService` in a page or a view model to start a guide: it is a singleton in a native app.

## Test your guides

`GuideService` needs no page, so test the logic of a guide with plain xUnit:

```csharp
using Klyroo.Guides;
using Xunit;

public sealed class FirstInvoiceTests
{
    [Fact]
    public async Task The_guide_opens_on_the_home_page_and_ends_after_two_steps()
    {
        var catalog = new GuideCatalog().Add(new Guide("first-invoice")
        {
            Title = "Send your first invoice",
            AutoStart = true,
            Steps = [new("welcome") { Title = "Welcome", Route = "" }, new("create") { Title = "Create", Target = "new-invoice" }],
        });
        var guides = new GuideService(catalog, new InMemoryGuideProgressStore());

        Assert.False(await guides.OpenForPageAsync("settings"));
        Assert.True(await guides.OpenForPageAsync(""));
        await guides.NextAsync();
        await guides.NextAsync();

        Assert.Equal(GuideStatus.Completed, guides.StatusOf(catalog.All[0]));
    }
}
```

In your [bUnit](https://bunit.dev) tests, register an `InMemoryGuideProgressStore` as the `IGuideProgressStore`, and set `JSInterop.Mode = JSRuntimeMode.Loose` for the browser module.

In end-to-end tests a guide with `AutoStart` covers the page. Turn the guides off there with `AvailableWhen`, or store them as completed before the test. A test that opens each page and looks for the `data-guide` values of the catalog finds a renamed target before your users do.
