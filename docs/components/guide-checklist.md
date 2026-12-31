# GuideChecklist

A getting started card: the guides of the app with what is done, a progress bar and a button to start, continue or see each one again.

## Examples

### Two guides

The list shows the guides added in AddKlyrooGuides, or the ones GuideIds names. The progress is kept in the browser, so it is still there after a reload.

```razor demo="GuideChecklistExample"
@inject GuideService Guides

@* The guides are registered in Program.cs: AddKlyrooGuides(g => g.Add(new Guide("example-profile") { ... })) *@
<div class="grid w-full max-w-xl gap-6">
    <KlyGuideChecklist Title="Set up your account" GuideIds="GuideDemo.Ids" />

    <div class="grid gap-3">
        <div data-guide="example-name"><KlyInput @bind-Value="_name" Placeholder="Your name" aria-label="Your name" /></div>
        <div data-guide="example-notifications"><KlySwitch @bind-Value="_summary" Label="Daily summary by email" /></div>
        <KlyButton Label="Save" data-guide="example-save" />
    </div>

    <KlyButton Label="Forget the progress" Variant="KlyButtonVariant.Ghost" Size="KlySize.Sm" OnClick="ForgetAsync" />
</div>

@code {
    private string _name = "";
    private bool _summary = true;

    private async Task ForgetAsync()
    {
        foreach (var id in GuideDemo.Ids) await Guides.ResetAsync(id);
    }
}
```

## API

### `KlyGuideChecklist`

A list of guides with what the user has done and a button to start, continue or see each one again: the "getting started" card of a home page or a help menu. It shows nothing when no guide is available. A KlyGuideProvider has to be in the layout to show the guides it starts.

#### Parameters

| Name | Type | Default | Description |
| :--- | :--- | :--- | :--- |
| `Class` | `string` |  | Classes added to the root element, merged last so they win over the theme. |
| `GuideIds` | `IReadOnlyList<string>` |  | The names of the guides to list, in this order. Every guide of the app when it is not set. A guide the user does not have is left out. |
| `HideWhenCompleted` | `bool` | `false` | Hides the list once every guide in it is completed. |
| `Title` | `string` |  | The title of the list. "Getting started" in the language of the user when it is not set. |
| `Ui` | `GuideChecklistUi` |  | Per-instance class overrides of the slots of the list, see GuideChecklistUi . They are merged after the theme, and Class wins on the root slot. |

#### Ui slots

`Ui` takes a `GuideChecklistUi` with one class string per slot, merged after the theme.

| Slot | Styles |
| :--- | :--- |
| `Root` | Classes merged into the root slot of KlyGuideChecklist , after the theme and the app configuration. |
| `Header` | Classes merged into the header slot of KlyGuideChecklist , after the theme and the app configuration. |
| `Title` | Classes merged into the title slot of KlyGuideChecklist , after the theme and the app configuration. |
| `Progress` | Classes merged into the progress slot of KlyGuideChecklist , after the theme and the app configuration. |
| `Meter` | Classes merged into the meter slot of KlyGuideChecklist , after the theme and the app configuration. |
| `List` | Classes merged into the list slot of KlyGuideChecklist , after the theme and the app configuration. |
| `Item` | Classes merged into the item slot of KlyGuideChecklist , after the theme and the app configuration. |
| `Status` | Classes merged into the status slot of KlyGuideChecklist , after the theme and the app configuration. |
| `StatusIcon` | Classes merged into the statusIcon slot of KlyGuideChecklist , after the theme and the app configuration. |
| `Body` | Classes merged into the body slot of KlyGuideChecklist , after the theme and the app configuration. |
| `Name` | Classes merged into the name slot of KlyGuideChecklist , after the theme and the app configuration. |
| `Description` | Classes merged into the description slot of KlyGuideChecklist , after the theme and the app configuration. |
