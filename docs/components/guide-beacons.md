# GuideBeacons

A dot on what is new, that opens a text or starts a guide. Mount one in the layout.

## Examples

### Two beacons

AddBeacon registers a dot with the data-guide name of its target. Got it dismisses it for good, in the store of the progress; Escape only closes the card.

```razor demo="GuideBeaconExample"
@inject GuideService Guides

@* The layout of this site mounts one KlyGuideBeacons, and the beacons are added in AddKlyrooGuides:

   .AddBeacon(new("example-export") { Target = "beacon-export", Title = "New: export to Excel", Text = "The file keeps your filters." })
   .AddBeacon(new("example-share") { Target = "beacon-share", Title = "Share a list", Text = "A link opens the list as you see it." }) *@
<div class="grid w-full max-w-md gap-4">
    <div class="flex flex-wrap gap-6">
        <KlyButton Label="Export" Variant="KlyButtonVariant.Outline" data-guide="beacon-export" />
        <KlyButton Label="Share" Variant="KlyButtonVariant.Outline" data-guide="beacon-share" />
    </div>
    <KlyButton Label="Show the beacons again" Variant="KlyButtonVariant.Ghost" OnClick="ResetAsync" />
</div>

@code {
    private async Task ResetAsync()
    {
        await Guides.ResetBeaconAsync("example-export");
        await Guides.ResetBeaconAsync("example-share");
    }
}
```

## API

### `KlyGuideBeacons`

Shows the beacons of the app: a dot on each element of the page that a GuideBeacon names, which opens a short text or starts a guide. Place it once in your layout, next to KlyGuideProvider , with the same render mode.

#### Parameters

| Name | Type | Description |
| :--- | :--- | :--- |
| `Class` | `string` | Classes added to the root element, merged last so they win over the theme. |
| `Ui` | `GuideBeaconUi` | Per-instance class overrides of the slots of the beacons, see GuideBeaconUi . They are merged after the theme, and Class wins on the root slot. |

#### Ui slots

`Ui` takes a `GuideBeaconUi` with one class string per slot, merged after the theme.

| Slot | Styles |
| :--- | :--- |
| `Root` | Classes merged into the root slot of KlyGuideBeacons , after the theme and the app configuration. |
| `Beacon` | Classes merged into the beacon slot of KlyGuideBeacons , after the theme and the app configuration. |
| `Pulse` | Classes merged into the pulse slot of KlyGuideBeacons , after the theme and the app configuration. |
| `Dot` | Classes merged into the dot slot of KlyGuideBeacons , after the theme and the app configuration. |
| `Card` | Classes merged into the card slot of KlyGuideBeacons , after the theme and the app configuration. |
| `Title` | Classes merged into the title slot of KlyGuideBeacons , after the theme and the app configuration. |
| `Text` | Classes merged into the text slot of KlyGuideBeacons , after the theme and the app configuration. |
| `Footer` | Classes merged into the footer slot of KlyGuideBeacons , after the theme and the app configuration. |
