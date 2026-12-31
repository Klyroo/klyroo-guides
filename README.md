# Klyroo.Guides

In-app guides for Blazor: step-by-step tours that point at the buttons and fields of your app, across its pages, with beacons, a getting started checklist and the progress of each user.

[![CI](https://github.com/klyroo/klyroo-guides/actions/workflows/ci.yml/badge.svg)](https://github.com/klyroo/klyroo-guides/actions/workflows/ci.yml)
[![NuGet](https://img.shields.io/nuget/vpre/Klyroo.Guides.svg)](https://www.nuget.org/packages/Klyroo.Guides)
[![License: MIT](https://img.shields.io/badge/license-MIT-blue.svg)](https://github.com/klyroo/klyroo-guides/blob/main/LICENSE) [![Docs](https://img.shields.io/badge/docs-guides.klyroo.xyz-84cc16)](https://guides.klyroo.xyz/) [![Discord](https://img.shields.io/badge/discord-join%20the%20community-5865F2?logo=discord&logoColor=white)](https://klyroo.xyz/discord/) [![Good first issues](https://img.shields.io/github/issues/Klyroo/klyroo-guides/good%20first%20issue?label=good%20first%20issues&color=7057ff)](https://github.com/Klyroo/klyroo-guides/issues?q=is%3Aopen+label%3A%22good+first+issue%22)

**[Documentation](https://guides.klyroo.xyz/)** · **[Open the playground](https://klyroo.xyz/playground/guides/)** · [Getting started](docs/getting-started.md) · [Guides](docs/guides.md) · [Contributing](CONTRIBUTING.md) · **[Discord](https://klyroo.xyz/discord/)**

A guide is a list of steps written in C#. Each step has a text and, usually, the name of an element of the page: put `data-guide="new-invoice"` on a button, and the step darkens the page around it and shows a card beside it. Klyroo.Guides goes to the right page, waits for the element, remembers where the user stopped, and starts a guide by itself the first time a user reaches its page.

## Why Klyroo.Guides

A tour looks like a tooltip with a Next button. What makes it hard is everything around it:

- **Steps follow the user across pages.** A step has a `Route`, and the guide goes there before it shows the step. The step is stored before the page changes, so a full page load continues at the same place.
- **Nothing breaks when the page changes.** A step waits for its target, follows it when it moves, goes into the modal dialog that holds it, skips it when it does not come, and says so in the log in Development. A user who goes elsewhere pauses the guide, and finds it again on the way back.
- **A step can wait for the real action.** `GuideAdvance.TargetClick` moves on when the user clicks the target, and `GuideAdvance.App` when your code calls `CompleteStepAsync` after the record is saved, so a guide can teach by doing instead of by reading.
- **It works with a keyboard and a screen reader.** Each step is a named dialog that takes the focus, Tab stays in the card (and in the target when the step lets the user use it), Escape closes the guide, and the focus goes back to where it was.
- **The progress is yours.** It is kept in the browser by default. Implement the three methods of `IGuideProgressStore` over your database, and a guide completed on a laptop does not come back on a phone.
- **The logic runs without a page.** `GuideService` is in a core package with no UI dependency, so you test a guide, its conditions and its versions with plain xUnit.

## What you can build

| You want | Start with |
| :--- | :--- |
| A welcome tour the first time a user signs in | [Start a guide by itself](docs/guides.md#start-a-guide-by-itself) |
| A "Show me how" button next to a complex form | [Start a guide from a button](docs/guides.md#start-a-guide-from-a-button) |
| A guide that goes through several pages | [Guide the user across pages](docs/guides.md#guide-the-user-across-pages) |
| A tutorial where the user creates a real record | [Wait for the user to do something](docs/guides.md#wait-for-the-user-to-do-something) |
| A question that leads to different steps | [Ask the user where to go](docs/guides.md#ask-the-user-where-to-go) |
| A step in a drawer, a tab or a dialog | [Prepare the page for a step](docs/guides.md#prepare-the-page-for-a-step) |
| A getting started card on the home page | [Show a getting started checklist](docs/guides.md#show-a-getting-started-checklist) |
| A discreet dot on a new feature | [Point out something new with a beacon](docs/guides.md#point-out-something-new-with-a-beacon) |
| Steps that only administrators see | [Leave out a step or a guide](docs/guides.md#leave-out-a-step-or-a-guide) |
| Progress that follows the user from one device to another | [Keep the progress with the account](docs/guides.md#keep-the-progress-with-the-account) |
| Guides in a native .NET MAUI app | [Guide the user in a native MAUI app](docs/guides.md#guide-the-user-in-a-native-maui-app) |
| Numbers on where users give up | [Send events to your analytics](docs/guides.md#send-events-to-your-analytics) |

## Features

- **Step-by-step tours**: `KlyGuideProvider` darkens the page except for the target of the step, scrolls to it, and places a card on the side that has room, in left-to-right and right-to-left pages.
- **Pages and automatic starts**: a step goes to its `Route`, a guide with `AutoStart` opens once per user on the page of its first step, and a guide left in the middle continues where it stopped.
- **Learning by doing**: a step moves on with the Next button, a click on its target, or a call from your code when the work is done.
- **Branches**: a step can ask a question with `Choices`, or jump with `NextStepId`. Back returns to the step the user really saw.
- **Steps that prepare the page**: `OnBeforeShowAsync` opens a drawer or a tab and `OnAfterLeaveAsync` closes it, with cancellation when the user moves on.
- **Getting started checklist**: `KlyGuideChecklist` lists the guides with a progress bar, a check mark for each completed one, and a button to start, continue or see it again.
- **Beacons**: `KlyGuideBeacons` puts a dot on an element for something new. It opens a short text or starts a guide, does not dim the page, and stays away once it is dismissed.
- **Conditions and versions**: `SkipWhen` leaves out a step, `AvailableWhen` a whole guide, and a higher `Version` shows a guide again to the people who completed the old one.
- **Progress per user**: kept in the local storage of the browser, or in your database with an `IGuideProgressStore`. `GuideService.Occurred` reports each start, step, end and missing target.
- **Themeable like Klyroo.UI**: the components have slots with default classes that you extend in `AddKlyrooGuides`, and a typed `Ui` parameter for one instance. `StepContent` adds a picture or a video to a step.
- **Translated texts**: the buttons and counters follow the Klyroo.UI locale, in twelve languages (English reviewed, the others are drafts). Your own texts can be functions, read again for each user.

## Packages

| Package | Description |
| :--- | :--- |
| [`Klyroo.Guides.Core`](https://www.nuget.org/packages/Klyroo.Guides.Core) | `Guide`, `GuideStep`, `GuideBeacon`, `GuideService`, the `IGuideProgressStore` contract and the built-in texts. No UI dependency, NativeAOT compatible. |
| [`Klyroo.Guides`](https://www.nuget.org/packages/Klyroo.Guides) | `KlyGuideProvider`, `KlyGuideChecklist` and `KlyGuideBeacons` for Blazor. Builds on [Klyroo.UI](https://github.com/klyroo/klyroo-ui) and includes the Core package. |

For native .NET MAUI apps without a `BlazorWebView`, the repository also includes [`Klyroo.Guides.Maui`](src/Klyroo.Guides.Maui/README.md) (built from source over `Klyroo.Guides.Core` and `Klyroo.UI.Maui`).

## Prerequisites

- **The .NET 10 or .NET 11 SDK**, and an app that targets `net10.0` or `net11.0`. The packages are prereleases, so every `dotnet add package` command needs `--prerelease`.
- **A Blazor app** for `Klyroo.Guides`: a Blazor Web App or a .NET MAUI Blazor Hybrid app, with an interactive render mode for the provider, the checklist and the beacons. In a WebAssembly or Auto app, register the services in the server project and in the `.Client` project.
- **Klyroo.UI set up in the app.** `Klyroo.Guides` brings the Klyroo.UI package, and `AddKlyrooGuides()` registers its services, but the layout still needs the Klyroo.UI stylesheets in `<head>` and `<KlyApp>` around the body, as described in the [Klyroo.UI installation](https://github.com/klyroo/klyroo-ui#installation).
- **A browser with the native popover API**, which Klyroo.UI uses too: Chrome and Edge 114, Safari 17 or Firefox 125, or later. In a .NET MAUI app, that means iOS or Mac Catalyst 17, or an Android System WebView 114 or later.

To build this repository you need the .NET 11 SDK and a clone of `klyroo-ui` in the same parent folder. See [Contributing](https://github.com/klyroo/klyroo-guides/blob/main/CONTRIBUTING.md).

## Installation

```bash
dotnet add package Klyroo.Guides --prerelease
```

Load the stylesheet in `App.razor`, after the two of Klyroo.UI:

```razor
<link rel="stylesheet" href="@Assets["_content/Klyroo.UI/klyroo.preflight.css"]" />
<link rel="stylesheet" href="@Assets["_content/Klyroo.UI/klyroo.css"]" />
<link rel="stylesheet" href="@Assets["_content/Klyroo.Guides/klyroo-guides.css"]" />
```

Add `@using Klyroo.UI` and `@using Klyroo.Guides` to `_Imports.razor`.

## Quick start

Write a guide in `Program.cs`:

```csharp
using Klyroo.Guides;

builder.Services.AddKlyrooGuides(g => g.Add(new Guide("first-invoice")
{
    Title = "Send your first invoice",
    AutoStart = true,
    Steps =
    [
        new("welcome") { Title = "Welcome", Text = "Two steps, one minute." },
        new("create") { Title = "Create an invoice", Text = "Everything starts here.", Target = "new-invoice" },
    ],
}));
```

Name the element the second step points at. Klyroo components pass the attribute on to their element:

```razor
<KlyButton Label="New invoice" data-guide="new-invoice" />
```

Add the provider once, at the end of `MainLayout.razor`, with the render mode of your pages (none when the whole app is interactive):

```razor
<KlyGuideProvider @rendermode="InteractiveServer" />
```

The guide opens on the first visit and does not come back once it is completed or closed. To start it from a button, inject `GuideService` in an interactive page and call `await Guides.StartAsync("first-invoice")`.

## Documentation

| | |
| :--- | :--- |
| [Getting started](docs/getting-started.md) | A first guide over two pages, with a checklist |
| [Guides](docs/guides.md) | Recipes for starts, pages, actions, conditions, stores, analytics, looks and tests |
| [Concepts](docs/concepts.md) | How the runner, the provider and the store work together |
| [Platforms](docs/platforms.md) | Render modes, .NET MAUI, NativeAOT and known limitations |
| [API reference](docs/api-reference.md) | Every public type and member |
| [FAQ](docs/faq.md) | Troubleshooting by symptom |

## Compatibility

- .NET 10 and .NET 11, Blazor Web (Interactive Server, WebAssembly and Auto) and .NET MAUI Blazor Hybrid. Native .NET MAUI with `Klyroo.Guides.Maui`, built from source and not yet run on a device.
- Under static server rendering the components do nothing: a guide needs an interactive render mode.
- A guide hides while a modal dialog that does not hold its target is open, see [Known limitations](docs/platforms.md#known-limitations).

## Klyroo ecosystem

Klyroo is a family of independent .NET libraries that compose. Each one has its own repository, versions and releases.

| Library | Description |
| :--- | :--- |
| [Klyroo.UI](https://github.com/klyroo/klyroo-ui) | Accessible Blazor components for the web and .NET MAUI Blazor Hybrid, styled with Tailwind CSS v4 |
| [Klyroo.Query](https://github.com/klyroo/klyroo-query) | Typed query model, URL state sync, and IQueryable / EF Core execution |
| [Klyroo.Table](https://github.com/klyroo/klyroo-table) | Data lists with table and card-grid layouts, filters, selection and actions |
| [Klyroo.Form](https://github.com/klyroo/klyroo-form) | Schema-driven forms, validation and wizards |
| [Klyroo.Dashboard](https://github.com/klyroo/klyroo-dashboard) | Dashboard controller, filters and Blazor blocks: stats, gauges, charts, tables and feeds |
| [Klyroo.Display](https://github.com/klyroo/klyroo-display) | Code highlighting, secret and file list components, media player controls and file preview |
| [Klyroo.Spreadsheet](https://github.com/klyroo/klyroo-spreadsheet) | Import wizard for CSV, TSV, Excel and pasted data, with column and value mapping |
| **[Klyroo.Guides](https://github.com/klyroo/klyroo-guides)** | In-app guides: step-by-step tours across pages, a getting started checklist and progress per user |
| [Klyroo.Agent](https://github.com/klyroo/klyroo-agent) | Bridge that lets AI agents read and act on Klyroo forms, dashboards and imports |
| [Klyroo.Hotkey](https://github.com/klyroo/klyroo-hotkey) | Server-side .NET client for Hotkey cloud browsers, human handoffs and signed webhooks |
| [Klyroo.Stack](https://github.com/klyroo/klyroo-stack) | Meta-package, MCP documentation server and `dotnet new` templates |

## Contributing

Klyroo.Guides is built in the open, and a contribution of any size helps. A few places to start:

- **Review a translation.** Only the English texts are reviewed. A native speaker's review of one `src/Klyroo.Guides.Core/Localization/GuidesLocales.<Language>.cs` file is a complete pull request.
- **Pick a [good first issue](https://github.com/Klyroo/klyroo-guides/issues?q=is%3Aopen+label%3A%22good+first+issue%22).** Each one names the files to touch and how to check the result.
- **Report what surprised you**, with a minimal reproduction, or ask in [Discussions](https://github.com/Klyroo/klyroo-guides/discussions).
- **Join the community on [Discord](https://klyroo.xyz/discord/).** Ask for help, show what you build with Klyroo, and talk with the people who write it.

[CONTRIBUTING.md](https://github.com/klyroo/klyroo-guides/blob/main/CONTRIBUTING.md) walks you from a fresh clone to an open pull request. Please follow the [code of conduct](https://github.com/klyroo/klyroo-guides/blob/main/CODE_OF_CONDUCT.md), and report security issues privately as described in [SECURITY.md](https://github.com/klyroo/klyroo-guides/blob/main/SECURITY.md).

## License

MIT. See [LICENSE](LICENSE).
