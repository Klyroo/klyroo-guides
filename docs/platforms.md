# Platforms

What runs where, what each environment needs, and the limitations of this version.

## Packages at a glance

| | `Klyroo.Guides.Core` | `Klyroo.Guides` | `Klyroo.Guides.Maui` |
| :--- | :--- | :--- | :--- |
| Target frameworks | `net10.0`, `net11.0` | `net10.0`, `net11.0` | `net11.0`, plus its Android, iOS, Mac Catalyst and Windows targets |
| Depends on | nothing | `Klyroo.Guides.Core`, `Klyroo.UI` | `Klyroo.Guides.Core`, `Klyroo.UI.Maui` |
| `IsTrimmable` | yes | yes | not declared |
| `IsAotCompatible` | yes | not declared | not declared |
| Declared platforms | any | `browser`, `ios`, `android`, `maccatalyst`, `windows` | one target per platform |
| Static web assets | none | `klyroo-guides.css`, `klyroo-guides.js` | none |
| On NuGet | yes | yes | no, built from source |

## Render modes

| Render mode | What works |
| :--- | :--- |
| Static server rendering | No guide is shown. A checklist renders, with every guide as not started and buttons that do nothing; with `HideWhenCompleted` it renders nothing. No beacon is shown. |
| Interactive Server | Everything. `GuideService` is one instance per circuit. |
| Interactive WebAssembly | Everything. Call `AddKlyrooGuides` in the client project. |
| Interactive Auto | Everything. Call `AddKlyrooGuides` in both projects, with the same guides. The two sides have their own `GuideService` and share the progress through the store. |

- **The provider and the code that starts a guide must share a scope.** Put `<KlyGuideProvider @rendermode="InteractiveServer" />` in the layout, with the render mode of your pages, or `<KlyGuideProvider />` in the layout of an app with global interactivity.
- **Content security policy.** The scripts come from your own origin (`script-src 'self'`). The module sets positions through the style properties of the elements, which a policy without `unsafe-inline` allows.
- **Prerendering** shows no guide. The progress is read once the page is interactive.

## .NET MAUI Blazor Hybrid

`Klyroo.Guides` declares `browser`, `ios`, `android`, `maccatalyst` and `windows` with `SupportedPlatform`. In a Blazor Hybrid app:

1. Call `builder.Services.AddKlyrooGuides(...)` in `MauiProgram.cs`, after `AddMauiBlazorWebView()`.
2. Add the stylesheets to the `<head>` of `wwwroot/index.html`:

```html
<link rel="stylesheet" href="_content/Klyroo.UI/klyroo.preflight.css" />
<link rel="stylesheet" href="_content/Klyroo.UI/klyroo.css" />
<link rel="stylesheet" href="_content/Klyroo.Guides/klyroo-guides.css" />
```

A `BlazorWebView` renders interactively, so no render mode is needed.

3. On Android, a web view covers the whole screen by default: the page goes under the status bar, and the keyboard covers the fields at the bottom, with the step that points at them. Keep the page between the system bars in `MainPage.xaml`:

```xml
<ContentPage ... SafeAreaEdges="All">
```

and let the keyboard make it smaller in `App.xaml.cs`. A `WindowSoftInputMode` on `MainActivity` has no effect, because MAUI replaces it:

```csharp
using Microsoft.Maui.Controls.PlatformConfiguration.AndroidSpecific;
using AndroidPlatform = Microsoft.Maui.Controls.PlatformConfiguration.Android;

public partial class App : Microsoft.Maui.Controls.Application
{
    public App()
    {
        InitializeComponent();
        On<AndroidPlatform>().UseWindowSoftInputModeAdjust(WindowSoftInputModeAdjust.Resize);
    }
}
```

Guides were tried by hand in a .NET 11 app on an Android 16 emulator: steps, a change of page, the progress after a restart, the back button, the keyboard and rotation. iOS, Mac Catalyst, Windows and screen readers on a phone were not. The test suite does not run on a device or an emulator: test your guides on your target platforms.

## Native .NET MAUI

[`Klyroo.Guides.Maui`](../src/Klyroo.Guides.Maui/README.md) shows the guides, the checklist and the beacons on native pages, with no web view: a hole in a dark layer around the target, navigation through Shell, the progress in the preferences of the app, and announcements for a screen reader. See [Guide the user in a native MAUI app](guides.md#guide-the-user-in-a-native-maui-app).

Its tests run on the plain `net11.0` target, with a real Shell and no device. It compiles for Android, and was never run on a device or an emulator, with TalkBack or with VoiceOver. Its README lists what it does not do.

## NativeAOT and trimming

`Klyroo.Guides.Core` sets `IsAotCompatible` and `IsTrimmable`, and its JSON is source-generated. CI publishes `examples/GuidesCoreExample` with NativeAOT, with the whole library, and runs it:

```bash
dotnet publish examples/GuidesCoreExample -c Release -r linux-x64 -p:PublishAot=true
```

`Klyroo.Guides` sets `IsTrimmable`, but does not declare `IsAotCompatible`.

## Known limitations

- **A modal dialog that does not hold the target hides the guide.** The browser makes everything outside an open modal unavailable, the card included. The guide comes back when the dialog closes. A target inside the dialog works, see [Point into a dialog](guides.md#point-into-a-dialog).
- **A step points at one element.** To light a group, put `data-guide` on the element around it.
- **A target inside an `iframe` is not found.** Put the attribute on the `iframe`.
- **Automatic starts need the catalog.** A guide built in a component is started by that component.
- **The guides of the catalog are shared by all users**, so their conditions cannot read a scoped service, see [Leave out a step or a guide](guides.md#leave-out-a-step-or-a-guide).
- **A beacon points at one element too**, the first visible one with the name of its target.
- **Two tabs have two guides.** They share the stored progress, but a step passed in one does not move the other.
- **Only the English texts are reviewed.** The other eleven sets are drafts you can correct with `KlyrooGuidesOptions.Texts`.
