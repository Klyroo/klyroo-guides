# Klyroo.Guides.Maui

Native .NET MAUI guides (no WebView, no Blazor) for [Klyroo.Guides](https://github.com/klyroo/klyroo-guides): the guides, the beacons and the progress of `Klyroo.Guides.Core`, drawn with the native controls and the design tokens of `Klyroo.UI.Maui` (light and dark follow the app theme). It is built from source and is not on NuGet, like the other native packages of Klyroo.

It compiles for Android and its tests pass without a device. **It was never run on a device or an emulator**, and never compiled for iOS, Mac Catalyst or Windows. Try your guides on your target platforms, with a screen reader too.

## Views

| Type | What it does |
| :--- | :--- |
| `KlyGuide.Target` | An attached property that names a view, as `data-guide` does in Blazor. |
| `KlyGuideOverlay` | Shows the guide that runs: a dark layer with a hole around the target, and a card with the text and the buttons. `Dismissible`, `StepContent`, `Route`. |
| `KlyGuideBeacons` | Puts a dot on each view that a beacon names. `Route`. |
| `KlyGuideChecklist` | The getting started list. `Title`, `GuideIds`, `HideWhenCompleted`. |
| `PreferencesGuideProgressStore` | The progress in the preferences of the app, as one JSON value. |

## Use

Reference the project next to a clone of `klyroo-ui`:

```xml
<ProjectReference Include="..\klyroo-guides\src\Klyroo.Guides.Maui\Klyroo.Guides.Maui.csproj" />
```

Register the guides in `MauiProgram.cs`:

```csharp
using Klyroo.Guides;
using Klyroo.Guides.Maui;

builder.UseMauiApp<App>().UseKlyrooGuides(g => g.Add(new Guide("first-invoice")
{
    Title = "Send your first invoice",
    AutoStart = true,
    Steps =
    [
        new("welcome") { Title = "Welcome", Text = "Two steps, one minute.", Route = "//main/invoices" },
        new("create") { Title = "Create it here", Target = "new-invoice", Route = "//main/invoices" },
        new("customer") { Title = "Choose the customer", Target = "customer", Route = "invoice" },
    ],
}));
```

On each page that has a step, name the views and add one overlay, anywhere inside a `KlyOverlayHost` that is the content of the page:

```xml
<kly:KlyOverlayHost>
    <Grid>
        <kly:KlyButton Text="New invoice" guides:KlyGuide.Target="new-invoice" />
        <guides:KlyGuideOverlay />
        <guides:KlyGuideBeacons />
    </Grid>
</kly:KlyOverlayHost>
```

with `xmlns:kly="clr-namespace:Klyroo.UI.Maui;assembly=Klyroo.UI.Maui"` and `xmlns:guides="clr-namespace:Klyroo.Guides.Maui;assembly=Klyroo.Guides.Maui"`.

`GuideService` is a singleton: inject it in a page or a view model to start a guide or to complete a step. To keep the progress with the account, register your own `IGuideProgressStore` as a singleton.

## Pages and routes

A `Route` is a route of Shell. Write `//main/invoices` for a page of the tab bar or the flyout, and the registered name (`invoice`) for a page that is pushed.

- The guide goes to the page with `Shell.Current.GoToAsync`. When the page is already open under the current one, it goes back to it instead of opening a second one.
- The page the user is on is found from the location of Shell: at `//main/invoices/invoice`, a step with the route `invoice` is there. Set `Route` on the overlay when two pages end with the same name.
- A page that needs a parameter can take it in the route: `invoice?id=demo`. The parameter does not count to find the page.

In an app without Shell, say how to change page and where the user is:

```csharp
builder.UseKlyrooGuides(g =>
{
    g.Navigate = (route, cancellationToken) => navigator.OpenAsync(route);
    g.CurrentRoute = () => navigator.Current;
});
```

## Accessibility

- The screen reader moves to the title of each step and is told its position and its text. When the user cannot use the page, it stays in the card.
- The card, its place and the dots follow the `FlowDirection` of the page.
- The built-in texts follow the language of the app, in the twelve languages of `GuidesLocales`. Only English is reviewed. `g.Texts("fr", t => t with { ... })` changes them.

## Differences with the Blazor components

| | Blazor | Native |
| :--- | :--- | :--- |
| Name of a target | `data-guide="..."` | `KlyGuide.Target="..."` |
| Where the component goes | once, in the layout | on each page, in its `KlyOverlayHost` |
| `GuideService` | one per user session | a singleton |
| Progress | local storage of the browser | `Preferences` |
| Closing with a key | Escape | the back button of Android. No Escape key on a desktop. |
| Styles | slots and `Ui` | the colors of `KlyTheme` |
| Target of `TargetClick` | any element | a button, an input when it takes the focus, or a view that sees the tap itself |

## Limits

- **The bars of Shell are not part of a page.** The title bar and the tab bar are not darkened, stay usable, and cannot be a target. Set `Shell.TabBarIsVisible="False"` on the page if that matters.
- **Rows of a `CollectionView`.** A view inside a row can be a target, but the hole does not follow it when the list scrolls, and the guide does not scroll the list to it. A `ScrollView` works.
- **A view that an animation moves** is followed when the animation changes `TranslationX` or `TranslationY`, not its `Scale` or `Rotation`.
- **A native dialog** (`DisplayAlert`, a picker that is open) covers the guide. A layer of `KlyOverlayHost` that holds the target works, and any other one hides the guide until it closes.
- **A step on the screen keeps its language** when the app changes it. The next step has the new one.

## Build

Not part of `Klyroo.Guides.slnx`: it needs the MAUI workload and the sibling checkout `klyroo-ui` (`..\..\..\klyroo-ui`). It targets `net11.0` (the unit tests run on it) and `net11.0-android`, plus iOS and Mac Catalyst outside Linux and Windows on Windows.

```bash
dotnet build src/Klyroo.Guides.Maui -f net11.0-android
dotnet test --project tests/Klyroo.Guides.Maui.Tests
```
