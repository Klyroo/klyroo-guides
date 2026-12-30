# Guides

Recipes for the tasks that come after [Getting started](getting-started.md). Each one is independent.

- [Start a guide by itself](#start-a-guide-by-itself)
- [Start a guide from a button](#start-a-guide-from-a-button)
- [Guide the user across pages](#guide-the-user-across-pages)
- [Wait for the user to do something](#wait-for-the-user-to-do-something)
- [Show a getting started checklist](#show-a-getting-started-checklist)
- [Leave out a step or a guide](#leave-out-a-step-or-a-guide)
- [Show a guide again after a change](#show-a-guide-again-after-a-change)
- [Prepare the page for a step](#prepare-the-page-for-a-step)
- [Keep the progress with the account](#keep-the-progress-with-the-account)
- [Send events to your analytics](#send-events-to-your-analytics)
- [Add a picture to a step](#add-a-picture-to-a-step)
- [Choose where the card goes](#choose-where-the-card-goes)
- [Restyle a guide](#restyle-a-guide)
- [Translate a guide](#translate-a-guide)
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

## Show a getting started checklist

```razor
<KlyGuideChecklist Title="Set up your workspace" GuideIds="@(["first-customer", "first-invoice", "invite-team"])" HideWhenCompleted />
```

Without `GuideIds` it lists every guide of the app. Each line has the `Title` and `Description` of the guide and a button: Start, Continue or Show again. `HideWhenCompleted` takes the whole card away once everything is done.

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

When the target is in something closed, such as a menu or a tab, open it as the step comes. `Occurred` is raised before the provider looks for the target:

```razor
@implements IDisposable
@inject GuideService Guides

@code {
    private bool _menuOpen;

    protected override void OnInitialized() => Guides.Occurred += OnGuide;

    private void OnGuide(GuideEvent e)
    {
        if (e is { Kind: GuideEventKind.StepShown, Step.Id: "archive" })
        {
            _menuOpen = true;
            InvokeAsync(StateHasChanged);
        }
    }

    public void Dispose() => Guides.Occurred -= OnGuide;
}
```

A step waits five seconds for its target. For a page that takes longer to load its data, change it for the app: `AddKlyrooGuides(g => g.TargetTimeout = TimeSpan.FromSeconds(15))`.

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
        return [.. rows.Select(r => new GuideProgress(r.GuideId, r.Version, r.Status, r.StepId, r.UpdatedAt))];
    }

    public async Task SaveAsync(GuideProgress progress, CancellationToken cancellationToken = default)
    {
        var user = await UserIdAsync();
        await using var db = await databases.CreateDbContextAsync(cancellationToken);
        var row = await db.GuideProgress.FindAsync([user, progress.GuideId], cancellationToken);
        if (row is null) db.GuideProgress.Add(row = new GuideProgressRow { UserId = user, GuideId = progress.GuideId });
        (row.Version, row.Status, row.StepId, row.UpdatedAt) = (progress.Version, progress.Status, progress.StepId, progress.UpdatedAt);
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

`GuideProgressRow` is an entity of yours, with the user and the guide as its key. The user comes from the server, never from the browser: in a WebAssembly app, the store calls an endpoint of yours that reads the user from the request.

When a store fails, the guide goes on and the error is written to the log. To keep the progress as text in one column, use `GuideProgress.Serialize` and `GuideProgress.Deserialize`.

## Send events to your analytics

```csharp
Guides.Occurred += e =>
    logger.LogInformation("Guide {Guide}: {What} at {Step}", e.Guide.Id, e.Kind, e.Step?.Id);
```

Subscribe in a component that lives as long as the page, such as an interactive component of the layout, and unsubscribe when it goes. `Dismissed` with its step says where people give up, and `TargetMissing` that a step points at something that is not there.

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

Both components follow the [slots of Klyroo.UI](https://ui.klyroo.xyz/). For the whole app:

```csharp
builder.Services.AddKlyrooGuides(g =>
{
    g.Guide.Slot("mask", "bg-black/70").Slot("card", "w-96");
    g.Checklist.Slot("root", "shadow-lg");
});
```

For one instance, `Ui="@(new GuideUi { Card = "w-96" })"` or `GuideChecklistUi`. The slots of a guide are `root`, `mask`, `highlight`, `card`, `header`, `progress`, `close`, `title`, `text`, `body` and `footer`. Your app has to compile the classes you add: `klyroo-guides.css` only has the ones the library uses.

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
