# GuideProvider

Draws the step of the guide that runs: the page is dark except for the target, and a card explains it. Mount one in the layout, and start a guide with GuideService.

## Examples

### A tour

GuideService.StartAsync takes a guide of the catalog by its name, or a guide you build in the component as here. A step names its element with data-guide, on an HTML element or on a component.

```razor demo="GuideTourExample"
@inject GuideService Guides

@* The layout of this site mounts one KlyGuideProvider, which draws the steps. *@
<div class="grid w-full max-w-md gap-4">
    <div class="flex flex-wrap items-center justify-between gap-2">
        <h3 class="m-0 text-base font-semibold" data-guide="tour-title">Invoices</h3>
        <KlyButton Label="New invoice" data-guide="tour-new" />
    </div>
    <ul class="m-0 grid list-none gap-1 p-0 text-sm" data-guide="tour-list">
        <li>2026-041, paid</li>
        <li>2026-042, sent</li>
    </ul>
    <KlyButton Label="Show me around" Variant="KlyButtonVariant.Outline" OnClick="@(() => Guides.StartAsync(_tour))" />
</div>

@code {
    private static readonly Guide _tour = new("invoices-tour")
    {
        Title = "Your invoices",
        Steps =
        [
            new("welcome") { Title = "Welcome", Text = "A step without a target is shown in the middle of the page." },
            new("new") { Title = "Create an invoice", Text = "Everything starts with this button.", Target = "tour-new" },
            new("list") { Title = "Follow them here", Text = "The state changes when the customer pays.", Target = "tour-list", Placement = GuidePlacement.Top },
        ],
    };
}
```

### Learning by doing

Advance says what moves the guide on: the Next button, a click on the target (TargetClick) or a call to CompleteStepAsync from your code (App). The user can use the target of the last two while the step is shown.

```razor demo="GuideActionExample"
@inject GuideService Guides

<div class="grid w-full max-w-md gap-4">
    <KlyButton Label="@(_open ? "Close the form" : "New customer")" data-guide="action-open" OnClick="@(() => _open = !_open)" />
    @if (_open)
    {
        <form class="flex items-end gap-2" data-guide="action-form" @onsubmit="SaveAsync">
            <div class="min-w-0 flex-1"><KlyInput @bind-Value="_name" Placeholder="Name" aria-label="Name of the customer" /></div>
            <KlyButton Type="KlyButtonType.Submit" Label="Save" />
        </form>
    }
    @if (_saved is not null)
    {
        <p class="m-0 text-sm" role="status">@_saved is saved.</p>
    }
    <KlyButton Label="Teach me" Variant="KlyButtonVariant.Outline" OnClick="StartAsync" />
</div>

@code {
    private bool _open;
    private string _name = "";
    private string? _saved;

    private static readonly Guide _guide = new("first-customer")
    {
        Title = "Add your first customer",
        Steps =
        [
            // The click of the user moves the guide on: the card has no Next button.
            new("open") { Title = "Open the form", Target = "action-open", Advance = GuideAdvance.TargetClick },
            // The page says when this one is done.
            new("save") { Title = "Name the customer and save", Target = "action-form", Advance = GuideAdvance.App },
        ],
    };

    private Task StartAsync()
    {
        _open = false;
        return Guides.StartAsync(_guide);
    }

    private async Task SaveAsync()
    {
        if (string.IsNullOrWhiteSpace(_name)) return;
        (_saved, _name) = (_name, "");
        await Guides.CompleteStepAsync("first-customer", "save");
    }
}
```

### A question

Choices replaces the Next button with one button per answer, and each leads to a step. NextStepId of a step does the same for Next. Back returns to the step the user really saw, and the counter follows their path.

```razor demo="GuideBranchExample"
@inject GuideService Guides

<div class="grid w-full max-w-md gap-4">
    <div class="grid gap-2 sm:grid-cols-2">
        <KlyButton Label="Import a file" Variant="KlyButtonVariant.Outline" data-guide="branch-file" />
        <KlyButton Label="Connect a tool" Variant="KlyButtonVariant.Outline" data-guide="branch-tool" />
    </div>
    <ul class="m-0 grid list-none gap-1 p-0 text-sm" data-guide="branch-list">
        <li>Ada Lovelace</li>
        <li>Alan Turing</li>
    </ul>
    <KlyButton Label="Bring my contacts" OnClick="@(() => Guides.StartAsync(_guide))" />
</div>

@code {
    private static readonly Guide _guide = new("contacts-import")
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
                    new("tool") { Label = "In another tool", NextStepId = "connect" },
                    new("none") { Label = "I start from nothing", NextStepId = Guide.End },
                ],
            },
            // Next jumps over the other branch, and Back returns to the question.
            new("connect") { Title = "Choose the tool", Target = "branch-tool", NextStepId = "review" },
            new("upload") { Title = "Drop the file here", Target = "branch-file" },
            new("review") { Title = "Check the list", Target = "branch-list", Placement = GuidePlacement.Top },
        ],
    };
}
```

### Inside a dialog

OnBeforeShowAsync opens the dialog before its step shows, and the card goes above it. Escape closes the guide and leaves the dialog open.

```razor demo="GuideDialogExample"
@inject GuideService Guides

<div class="grid w-full max-w-md gap-4">
    <KlyButton Label="Show me how to add a customer" OnClick="@(() => Guides.StartAsync(_guide))" />
    <KlyModal @bind-Open="_open" Title="New customer">
        <Body>
            <div data-guide="dialog-name"><KlyInput Placeholder="Name" aria-label="Name of the customer" /></div>
        </Body>
        <Footer>
            <KlyButton Label="Save" data-guide="dialog-save" OnClick="@(() => _open = false)" />
        </Footer>
    </KlyModal>
</div>

@code {
    private bool _open;
    private Guide _guide = default!;

    protected override void OnInitialized() => _guide = new("dialog-tour")
    {
        Title = "Add a customer",
        Steps =
        [
            new("name")
            {
                Title = "Start with the name",
                Target = "dialog-name",
                Interactive = true,
                // Runs before the step shows, also when the user comes back to it.
                OnBeforeShowAsync = async (_, _) => await InvokeAsync(() => { _open = true; StateHasChanged(); }),
            },
            new("save") { Title = "Then save", Target = "dialog-save", Advance = GuideAdvance.TargetClick },
        ],
    };
}
```

## API

### `KlyGuideProvider`

Shows the guide that GuideService runs: the page goes dark except for the target of the step, and a card beside it holds the text and the buttons. Place one provider in your layout, once, with an interactive render mode.

#### Parameters

| Name | Type | Default | Description |
| :--- | :--- | :--- | :--- |
| `Class` | `string` |  | Classes added to the root element, merged last so they win over the theme. |
| `Dismissible` | `bool` | `true` | Shows the close button and lets Escape close the guide. Turn it off only for a guide the user has to finish. |
| `Ui` | `GuideUi` |  | Per-instance class overrides of the slots of the guide, see GuideUi . They are merged after the theme, and Class wins on the root slot. |

#### Slots

| Name | Type | Description |
| :--- | :--- | :--- |
| `StepContent` | `RenderFragment<GuideStep>` | Content added to the card of a step, under its text: a picture, a video, a list. It receives the step, so a switch on its Id picks the content. |

#### Ui slots

`Ui` takes a `GuideUi` with one class string per slot, merged after the theme.

| Slot | Styles |
| :--- | :--- |
| `Root` | Classes merged into the root slot of KlyGuideProvider , after the theme and the app configuration. |
| `Mask` | Classes merged into the mask slot of KlyGuideProvider , after the theme and the app configuration. |
| `Highlight` | Classes merged into the highlight slot of KlyGuideProvider , after the theme and the app configuration. |
| `Card` | Classes merged into the card slot of KlyGuideProvider , after the theme and the app configuration. |
| `Header` | Classes merged into the header slot of KlyGuideProvider , after the theme and the app configuration. |
| `Progress` | Classes merged into the progress slot of KlyGuideProvider , after the theme and the app configuration. |
| `Close` | Classes merged into the close slot of KlyGuideProvider , after the theme and the app configuration. |
| `Title` | Classes merged into the title slot of KlyGuideProvider , after the theme and the app configuration. |
| `Text` | Classes merged into the text slot of KlyGuideProvider , after the theme and the app configuration. |
| `Body` | Classes merged into the body slot of KlyGuideProvider , after the theme and the app configuration. |
| `Choices` | Classes merged into the choices slot of KlyGuideProvider , after the theme and the app configuration. |
| `Footer` | Classes merged into the footer slot of KlyGuideProvider , after the theme and the app configuration. |
