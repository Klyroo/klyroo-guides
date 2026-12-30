# Klyroo.Guides API reference

> Generated from the compiled assemblies and their XML documentation. Do not edit by hand.

## Klyroo.Guides.Core

Classes (3) · Records (4) · Structs (1) · Interfaces (1) · Enums (4)

### Classes

#### `GuideCatalog`

`Klyroo.Guides` · class

The guides of the app, in the order they were added. Register one per app; it does not change once the app runs.

| Constructor | Description |
| :--- | :--- |
| `GuideCatalog()` | Creates an empty catalog. |

| Property | Type | Description |
| :--- | :--- | :--- |
| `All` | `IReadOnlyList<Guide>` | Every guide, in the order they were added. |

| Method | Returns | Description |
| :--- | :--- | :--- |
| `Add(Guide guide)` | `GuideCatalog` | Adds a guide. |
| `TryGet(string id, out Guide? guide)` | `bool` | Finds a guide by its name. |

#### `GuideService`

`Klyroo.Guides` · class

Runs the guides of the current user: starts them, moves from step to step, and keeps the progress in the `IGuideProgressStore`. Inject it to start a guide from a button or a menu; `KlyGuideProvider` draws the current step.

| Constructor | Description |
| :--- | :--- |
| `GuideService(GuideCatalog catalog, IGuideProgressStore store, TimeProvider? time = null)` | Creates the service of one user. |

| Property | Type | Description |
| :--- | :--- | :--- |
| `CanGoBack` | `bool` | Whether there is a step before the current one. |
| `Count` | `int` | The number of steps this user sees in the current guide. 0 when no guide runs. |
| `Current` | `Guide?` | The guide that runs, or `null`. |
| `Guides` | `IReadOnlyList<Guide>` | The guides of the app that are available to this user, in the order they were added. |
| `IsLastStep` | `bool` | Whether the current step is the last one this user sees. |
| `IsLoaded` | `bool` | Whether the stored progress was read. Before that, every guide looks not started. |
| `Position` | `int` | The position of the current step, from 1, among the steps this user sees. 0 when no guide runs. |
| `Step` | `GuideStep?` | The step to show, or `null` when no guide runs. |

| Event | Type | Description |
| :--- | :--- | :--- |
| `Changed` | `Action?` | Raised when the current step or the progress of a guide changes. |
| `Occurred` | `Action<GuideEvent>?` | Raised for each thing that happens in a guide: send it to your analytics, or prepare the page when a step comes (open the menu that holds its target). |

| Method | Returns | Description |
| :--- | :--- | :--- |
| `BackAsync()` | `Task` | Goes back to the previous step. Does nothing on the first one. |
| `CompleteStepAsync(string guideId, string stepId)` | `Task<bool>` | Says that the user did what a step asked, and goes to the next one. Call it where the thing happens, whether a guide runs or not: it does nothing unless this step is the current one. |
| `DismissAsync()` | `Task` | Closes the guide because the user does not want it: it does not start or resume by itself again. Does nothing when no guide runs. |
| `LoadAsync(CancellationToken cancellationToken = default)` | `Task` | Reads the stored progress, once. The methods that need it call it themselves; call it to show the status of the guides on a page of your own. |
| `NextAsync()` | `Task` | Goes to the next step, or completes the guide on the last one. Does nothing when no guide runs. |
| `OpenForPageAsync(string route)` | `Task<bool>` | Opens the guide that belongs to a page, when no guide runs: the one the user left in progress on it, or else the first guide with `Guide.AutoStart` that starts on it and that the user has not seen. `KlyGuideProvider` calls it on each page. |
| `Pause()` | `void` | Hides the guide and keeps it in progress: `GuideService.OpenForPageAsync` or a start with `resume` continues it. Does nothing when no guide runs. |
| `ProgressOf(string guideId)` | `GuideProgress?` | The stored progress of a guide, or `null` when the user has not seen it. It can be about an older version, see `GuideService.StatusOf`. |
| `ReportMissingTargetAsync(string stepId)` | `Task` | Says that the target of the current step is not on the page. The guide goes on in the direction it was moving. When there is nothing left to show it ends: as completed when the user saw at least one step, and otherwise as if it had never started. A guide that was just resumed is paused instead, since the user can be on another page than the step. |
| `ResetAsync(string guideId)` | `Task` | Forgets the progress of a guide, so that it counts as not started. A guide that runs is closed first. |
| `StartAsync(string guideId, bool resume = false)` | `Task<bool>` | Starts a guide of the catalog. The guide that runs, if any, is paused. |
| `StartAsync(Guide guide, bool resume = false)` | `Task<bool>` | Starts a guide, in the catalog or not. The guide that runs, if any, is paused. |
| `StatusOf(Guide guide)` | `GuideStatus` | How far the user is in a guide. Progress in an older `Guide.Version` counts as not started. |

#### `InMemoryGuideProgressStore`

`Klyroo.Guides` · class

Keeps progress in memory: for tests, and for an app where guides start again with each session.

| Constructor | Description |
| :--- | :--- |
| `InMemoryGuideProgressStore(params IEnumerable<GuideProgress> progress)` | Creates a store with no progress, or with the given one. |

| Method | Returns | Description |
| :--- | :--- | :--- |
| `LoadAsync(CancellationToken cancellationToken = default)` | `Task<IReadOnlyList<GuideProgress>>` | Reads the progress of the current user, one entry per guide the user has seen. |
| `RemoveAsync(string guideId, CancellationToken cancellationToken = default)` | `Task` | Forgets the progress of a guide. Does nothing when there is none. |
| `SaveAsync(GuideProgress progress, CancellationToken cancellationToken = default)` | `Task` | Adds the progress of a guide, or replaces the entry this guide already has. |

### Records

#### `Guide`

`Klyroo.Guides` · record

A guide: an ordered list of steps that shows the user how to do one thing in the app.

| Constructor | Description |
| :--- | :--- |
| `Guide(string id)` | Creates a guide. |

| Property | Type | Description |
| :--- | :--- | :--- |
| `AutoStart` (init) | `bool` | Starts the guide by itself, once per user, when the user reaches the page of its first step (`GuideStep.Route`; any page when it has none). A guide the user finished or closed does not come back. |
| `AvailableWhen` (init) | `Func<bool>?` | Whether the guide exists for this user. A guide that is not available does not start and is left out of checklists. `null` is always available. |
| `Description` (init) | `GuideText` | One sentence under the title in a checklist. |
| `Id` | `string` | The name of the guide, unique in the app. |
| `IsAvailable` | `bool` | Whether `Guide.AvailableWhen` lets this user have the guide. |
| `Steps` (required init) | `IReadOnlyList<GuideStep>` | The steps, in order. |
| `Title` (required init) | `GuideText` | What the guide teaches, shown by a checklist. |
| `Version` (init) | `int` | The version of the content. Raise it when the guide changed enough that people who finished it should see it again: progress stored for an older version counts as not started. |

#### `GuideEvent`

`Klyroo.Guides` · record

Something that happened in a guide, for analytics or to prepare the page of a step.

| Constructor | Description |
| :--- | :--- |
| `GuideEvent(GuideEventKind Kind, Guide Guide, GuideStep? Step)` | Something that happened in a guide, for analytics or to prepare the page of a step. |

| Property | Type | Description |
| :--- | :--- | :--- |
| `Guide` (init) | `Guide` | The guide. |
| `Kind` (init) | `GuideEventKind` | What happened. |
| `Step` (init) | `GuideStep?` | The step concerned: the one shown, the one left out, or the one the user was on when the guide ended. |

#### `GuideProgress`

`Klyroo.Guides` · record

The progress of one user in one guide, as a store keeps it.

| Constructor | Description |
| :--- | :--- |
| `GuideProgress(string GuideId, int Version, GuideStatus Status, string? StepId, DateTimeOffset UpdatedAt)` | The progress of one user in one guide, as a store keeps it. |

| Property | Type | Description |
| :--- | :--- | :--- |
| `GuideId` (init) | `string` | The name of the guide. |
| `Status` (init) | `GuideStatus` | How far the user is. |
| `StepId` (init) | `string?` | The last step shown, or `null` when the guide was completed. |
| `UpdatedAt` (init) | `DateTimeOffset` | When the progress last changed. |
| `Version` (init) | `int` | The version of the guide the user saw. |

| Method | Returns | Description |
| :--- | :--- | :--- |
| `static Deserialize(string? json)` | `IReadOnlyList<GuideProgress>` | Reads what `GuideProgress.Serialize` wrote. Text that is not valid progress reads as no progress: a user can edit the storage of a browser, and a guide shown twice is better than a page that fails. |
| `static Serialize(IReadOnlyCollection<GuideProgress> progress)` | `string` | Writes progress as JSON, for a store that keeps text (a column, a cookie, the storage of the browser). |

#### `GuideStep`

`Klyroo.Guides` · record

One step of a `Guide`: a text, and usually the element of the page it is about.

| Constructor | Description |
| :--- | :--- |
| `GuideStep(string id)` | Creates a step. |

| Property | Type | Description |
| :--- | :--- | :--- |
| `Advance` (init) | `GuideAdvance` | What moves the guide to the next step. |
| `Id` | `string` | The name of the step, unique in its guide. |
| `Interactive` (init) | `bool` | Lets the user click and type in the target while the step is shown. A step that does not advance with the Next button always does. |
| `IsTargetUsable` | `bool` | Whether the user can use the target while the step is shown. |
| `Placement` (init) | `GuidePlacement` | The side of the target the card prefers. |
| `Route` (init) | `string?` | The page the step is on, relative to the base address of the app (`"invoices"`, `""` for the home page). The guide goes to it before it shows the step. `null` stays on the current page. |
| `SkipWhen` (init) | `Func<bool>?` | Leaves the step out when it returns `true`: a feature the user has no access to, something already done. It is called each time the guide looks for a step to show, in both directions. |
| `Target` (init) | `string?` | The element the step points at: the value of its `data-guide` attribute (`<KlyButton data-guide="new-invoice">`). `null` shows the card in the middle of the page, for a welcome or a closing message. |
| `Text` (init) | `GuideText` | The text of the card, under the title. |
| `Title` (required init) | `GuideText` | The title of the card. It also names the card for screen readers. |

### Structs

#### `GuideText`

`Klyroo.Guides` · struct

A text of a guide: a fixed string, or a function that is called each time the text is shown. A string converts to a text by itself. Use the function for a translated app, so that a guide registered once speaks the language of the current user: `Title = new(() => Strings.InvoicesTitle)`.

| Constructor | Description |
| :--- | :--- |
| `GuideText(string? value)` | Creates a fixed text. |
| `GuideText(Func<string?> read)` | Creates a text that is read each time it is shown. |

| Property | Type | Description |
| :--- | :--- | :--- |
| `IsEmpty` | `bool` | Whether there is nothing to show. |
| `Value` | `string` | The text to show now, or an empty string when there is none. |

| Method | Returns | Description |
| :--- | :--- | :--- |
| `ToString()` | `string` | The text to show now. |

| Operator | Returns | Description |
| :--- | :--- | :--- |
| `operator ==(GuideText left, GuideText right)` | `bool` | Whether two texts are the same string or the same function. |
| `implicit operator GuideText(string? value)` | `GuideText` | A fixed text. |
| `operator !=(GuideText left, GuideText right)` | `bool` | Whether two texts are different strings or different functions. |

### Interfaces

#### `IGuideProgressStore`

`Klyroo.Guides` · interface

Keeps the progress of the current user. Implement it over your database to make guides follow a user from one device to another; the Blazor package registers one that uses the local storage of the browser.

| Method | Returns | Description |
| :--- | :--- | :--- |
| `LoadAsync(CancellationToken cancellationToken = default)` | `Task<IReadOnlyList<GuideProgress>>` | Reads the progress of the current user, one entry per guide the user has seen. |
| `RemoveAsync(string guideId, CancellationToken cancellationToken = default)` | `Task` | Forgets the progress of a guide. Does nothing when there is none. |
| `SaveAsync(GuideProgress progress, CancellationToken cancellationToken = default)` | `Task` | Adds the progress of a guide, or replaces the entry this guide already has. |

### Enums

#### `GuideAdvance`

`Klyroo.Guides` · enum

What moves a guide from a step to the next one.

| Value | Description |
| :--- | :--- |
| `Button` | The Next button of the card. |
| `TargetClick` | A click on the target. The card has no Next button, and the target can be used while the step is shown. |
| `App` | A call to `GuideService.CompleteStepAsync` from the app, once the user has done what the step asks (a saved form, a created record). The card has no Next button, and the target can be used while the step is shown. |

#### `GuideEventKind`

`Klyroo.Guides` · enum

What happened in a guide.

| Value | Description |
| :--- | :--- |
| `Started` | The guide started, or started again. The first step follows with `GuideEventKind.StepShown`. |
| `StepShown` | A step became the current one. |
| `TargetMissing` | A step was left out because its target was not on the page. |
| `Completed` | The user reached the end. |
| `Dismissed` | The user closed the guide before the end. |

#### `GuidePlacement`

`Klyroo.Guides` · enum

Where the card of a step goes, relative to its target. It moves to another side by itself when the preferred one has no room.

| Value | Description |
| :--- | :--- |
| `Bottom` | Below the target. |
| `Top` | Above the target. |
| `Start` | Before the target in the reading direction: on its left, or on its right in a right-to-left page. |
| `End` | After the target in the reading direction: on its right, or on its left in a right-to-left page. |

#### `GuideStatus`

`Klyroo.Guides` · enum

How far a user is in a guide.

| Value | Description |
| :--- | :--- |
| `NotStarted` | The user has not seen the guide, or only an older version of it. |
| `InProgress` | The guide was started and has not ended. |
| `Completed` | The user reached the end. |
| `Dismissed` | The user closed the guide before the end. |

## Klyroo.Guides

Components (2) · Static classes and extensions (2) · Classes (2) · Records (3)

### Components

#### `KlyGuideChecklist`

`Klyroo.Guides` · component · inherits `KlyComponentBase`

A list of guides with what the user has done and a button to start, continue or see each one again: the "getting started" card of a home page or a help menu. It shows nothing when no guide is available. A `KlyGuideProvider` has to be in the layout to show the guides it starts.

| Parameter | Type | Description |
| :--- | :--- | :--- |
| `GuideIds` | `IReadOnlyList<string>?` | The names of the guides to list, in this order. Every guide of the app when it is not set. A guide the user does not have is left out. |
| `HideWhenCompleted` | `bool` | Hides the list once every guide in it is completed. |
| `Title` | `string?` | The title of the list. "Getting started" in the language of the user when it is not set. |
| `Ui` | `GuideChecklistUi?` | Per-instance class overrides of the slots of the list, see `GuideChecklistUi`. They are merged after the theme, and `Class` wins on the root slot. |

Also accepts the parameters of `KlyComponentBase`.

#### `KlyGuideProvider`

`Klyroo.Guides` · component · inherits `KlyComponentBase`

Shows the guide that `GuideService` runs: the page goes dark except for the target of the step, and a card beside it holds the text and the buttons. Place one provider in your layout, once, with an interactive render mode.

| Parameter | Type | Description |
| :--- | :--- | :--- |
| `Dismissible` | `bool` | Shows the close button and lets Escape close the guide. Turn it off only for a guide the user has to finish. |
| `StepContent` | `RenderFragment<GuideStep>?` | Content added to the card of a step, under its text: a picture, a video, a list. It receives the step, so a `switch` on its `GuideStep.Id` picks the content. |
| `Ui` | `GuideUi?` | Per-instance class overrides of the slots of the guide, see `GuideUi`. They are merged after the theme, and `Class` wins on the root slot. |

Also accepts the parameters of `KlyComponentBase`.

### Static classes and extensions

#### `GuidesLocales`

`Klyroo.Guides` · service

The built-in texts of Klyroo.Guides, one set per locale of `KlyLocales.All` and keyed by the same codes. A component picks the set of its current `KlyLocale.Code` with `KlyLocales.ResolveCode`, so "pt-PT" gets "pt" and an unknown language gets English. Change a set with `KlyrooGuidesOptions.Texts`.

| Property | Type | Description |
| :--- | :--- | :--- |
| `static Ar` | `GuidesTexts` | العربية (ar). Draft. |
| `static De` | `GuidesTexts` | Deutsch (de). Draft. |
| `static En` | `GuidesTexts` | English. |
| `static Es` | `GuidesTexts` | Español (es). Draft. |
| `static Fr` | `GuidesTexts` | Français (fr). Draft. |
| `static It` | `GuidesTexts` | Italiano (it). Draft. |
| `static Ja` | `GuidesTexts` | 日本語 (ja). Draft. |
| `static Nl` | `GuidesTexts` | Nederlands (nl). Draft. |
| `static Pt` | `GuidesTexts` | Português (pt). Draft. |
| `static PtBr` | `GuidesTexts` | Português do Brasil (pt-BR). Draft. |
| `static ReviewedCodes` | `IReadOnlyList<string>` | The codes whose texts were reviewed by a native speaker. The other sets are drafts waiting for review. |
| `static Ru` | `GuidesTexts` | Русский (ru). Draft. |
| `static Tables` | `IReadOnlyDictionary<string, GuidesTexts>` | Every set by locale code: the codes of `KlyLocales.All`. |
| `static ZhCn` | `GuidesTexts` | 简体中文 (zh-Hans). Draft. |

#### `KlyrooGuidesServiceCollectionExtensions`

`Klyroo.Guides` · service

Service registration for Klyroo.Guides.

| Method | Returns | Description |
| :--- | :--- | :--- |
| `static AddKlyrooGuides(IServiceCollection services, Action<KlyrooGuidesOptions>? configure = null)` | `IServiceCollection` | Registers `GuideService` as a scoped service, the guides you add, and a progress store over the local storage of the browser. It calls `AddKlyrooUi()`, which Klyroo.Guides depends on. Call it once in `Program.cs`, and also in the client project of an Interactive WebAssembly or Auto app, with the same guides. |

### Classes

#### `BrowserGuideProgressStore`

`Klyroo.Guides` · class

Keeps progress in the local storage of the browser, under `KlyrooGuidesOptions.StorageKey`. It is the store `AddKlyrooGuides` registers: it needs no server, and each browser of a user has its own progress.

| Constructor | Description |
| :--- | :--- |
| `BrowserGuideProgressStore(IJSRuntime js, KlyrooOptions options, ILogger<BrowserGuideProgressStore>? logger = null)` | Creates the store. `AddKlyrooGuides` does it for each user. |

| Method | Returns | Description |
| :--- | :--- | :--- |
| `LoadAsync(CancellationToken cancellationToken = default)` | `Task<IReadOnlyList<GuideProgress>>` | Reads the progress of the current user, one entry per guide the user has seen. |
| `RemoveAsync(string guideId, CancellationToken cancellationToken = default)` | `Task` | Forgets the progress of a guide. Does nothing when there is none. |
| `SaveAsync(GuideProgress progress, CancellationToken cancellationToken = default)` | `Task` | Adds the progress of a guide, or replaces the entry this guide already has. |

#### `KlyrooGuidesOptions`

`Klyroo.Guides` · class

Configuration of Klyroo.Guides: the guides of the app, their look and the built-in texts of each locale. It is an extension of `KlyrooOptions` (`KlyrooOptions.Extension`). Configure it with `services.AddKlyrooGuides(g => ...)`, in code shared by the server and the WebAssembly client.

| Constructor | Description |
| :--- | :--- |
| `KlyrooGuidesOptions()` | Creates the options with no guide and the built-in texts of `GuidesLocales`. |

| Property | Type | Description |
| :--- | :--- | :--- |
| `Catalog` | `GuideCatalog` | The guides of the app. Add one with `KlyrooGuidesOptions.Add`. |
| `Checklist` | `ComponentTheme` | The look of `KlyGuideChecklist`. Add classes in `AddKlyrooGuides`. |
| `Guide` | `ComponentTheme` | The look of `KlyGuideProvider`: its slots (`mask`, `highlight`, `card`, `title`...) with their default classes. Add classes in `AddKlyrooGuides`. |
| `StorageKey` (get, set) | `string` | The key of the progress in the local storage of the browser. Change it when two apps share one origin. |
| `TargetTimeout` (get, set) | `TimeSpan` | How long a step waits for its target to come on the page (data that loads, a page that renders) before the guide goes on without it. 5 seconds by default. |

| Method | Returns | Description |
| :--- | :--- | :--- |
| `Add(Guide guide)` | `KlyrooGuidesOptions` | Adds a guide. |
| `Texts(string localeCode, Func<GuidesTexts, GuidesTexts> change)` | `KlyrooGuidesOptions` | Changes the texts of a locale, like `KlyLocales.Extend` does for Klyroo.UI: `change` receives the set the locale resolves to and returns the one to use, usually `t => t with { ... }`. `localeCode` is a code of `KlyLocales.All` ("fr"), or the code of a locale you added ("en-AU", "tlh"): a locale without a set of its own starts from the set `KlyLocales.ResolveCode` picks for it, then its changes apply. The texts become read-only the first time a component resolves one. |

### Records

#### `GuideChecklistUi`

`Klyroo.Guides` · record

Per-instance class overrides of `KlyGuideChecklist` slots.

| Property | Type | Description |
| :--- | :--- | :--- |
| `Body` (init) | `string?` | Classes merged into the `body` slot of `KlyGuideChecklist`, after the theme and the app configuration. |
| `Description` (init) | `string?` | Classes merged into the `description` slot of `KlyGuideChecklist`, after the theme and the app configuration. |
| `Header` (init) | `string?` | Classes merged into the `header` slot of `KlyGuideChecklist`, after the theme and the app configuration. |
| `Item` (init) | `string?` | Classes merged into the `item` slot of `KlyGuideChecklist`, after the theme and the app configuration. |
| `List` (init) | `string?` | Classes merged into the `list` slot of `KlyGuideChecklist`, after the theme and the app configuration. |
| `Meter` (init) | `string?` | Classes merged into the `meter` slot of `KlyGuideChecklist`, after the theme and the app configuration. |
| `Name` (init) | `string?` | Classes merged into the `name` slot of `KlyGuideChecklist`, after the theme and the app configuration. |
| `Progress` (init) | `string?` | Classes merged into the `progress` slot of `KlyGuideChecklist`, after the theme and the app configuration. |
| `Root` (init) | `string?` | Classes merged into the `root` slot of `KlyGuideChecklist`, after the theme and the app configuration. |
| `Status` (init) | `string?` | Classes merged into the `status` slot of `KlyGuideChecklist`, after the theme and the app configuration. |
| `StatusIcon` (init) | `string?` | Classes merged into the `statusIcon` slot of `KlyGuideChecklist`, after the theme and the app configuration. |
| `Title` (init) | `string?` | Classes merged into the `title` slot of `KlyGuideChecklist`, after the theme and the app configuration. |

#### `GuidesTexts`

`Klyroo.Guides` · record

The built-in texts of `KlyGuideProvider` and `KlyGuideChecklist`: buttons, counters and accessible names. There is one set per locale of Klyroo.UI (`GuidesLocales`), and a component shows the set of its current locale. Change a set with `KlyrooGuidesOptions.Texts`.

| Constructor | Description |
| :--- | :--- |
| `GuidesTexts()` | Creates the texts with their English defaults. |

| Property | Type | Description |
| :--- | :--- | :--- |
| `Back` (init) | `string` | The button that goes to the previous step (`"Back"`). |
| `Checklist` (init) | `string` | The title of a checklist without a title (`"Getting started"`). |
| `Close` (init) | `string` | The accessible name of the button that closes a guide (`"Close the guide"`). |
| `Completed` (init) | `string` | What a screen reader says for the check mark of a completed guide (`"Completed"`). |
| `CompletedOf` (init) | `Func<int, int, string>` | The progress of a checklist, given the number of completed guides and the number of guides (`"2 of 4 completed"`). |
| `Continue` (init) | `string` | The button of a guide in progress (`"Continue"`). |
| `Done` (init) | `string` | The button of the last step (`"Done"`). |
| `Next` (init) | `string` | The button that goes to the next step (`"Next"`). |
| `Replay` (init) | `string` | The button of a completed guide (`"Show again"`). |
| `Start` (init) | `string` | The button of a guide that was not started, or that was closed at the start (`"Start"`). |
| `StepOf` (init) | `Func<int, int, string>` | The position in a guide, given the position of the step and the number of steps (`"Step 2 of 5"`). |

#### `GuideUi`

`Klyroo.Guides` · record

Per-instance class overrides of `KlyGuideProvider` slots.

| Property | Type | Description |
| :--- | :--- | :--- |
| `Body` (init) | `string?` | Classes merged into the `body` slot of `KlyGuideProvider`, after the theme and the app configuration. |
| `Card` (init) | `string?` | Classes merged into the `card` slot of `KlyGuideProvider`, after the theme and the app configuration. |
| `Close` (init) | `string?` | Classes merged into the `close` slot of `KlyGuideProvider`, after the theme and the app configuration. |
| `Footer` (init) | `string?` | Classes merged into the `footer` slot of `KlyGuideProvider`, after the theme and the app configuration. |
| `Header` (init) | `string?` | Classes merged into the `header` slot of `KlyGuideProvider`, after the theme and the app configuration. |
| `Highlight` (init) | `string?` | Classes merged into the `highlight` slot of `KlyGuideProvider`, after the theme and the app configuration. |
| `Mask` (init) | `string?` | Classes merged into the `mask` slot of `KlyGuideProvider`, after the theme and the app configuration. |
| `Progress` (init) | `string?` | Classes merged into the `progress` slot of `KlyGuideProvider`, after the theme and the app configuration. |
| `Root` (init) | `string?` | Classes merged into the `root` slot of `KlyGuideProvider`, after the theme and the app configuration. |
| `Text` (init) | `string?` | Classes merged into the `text` slot of `KlyGuideProvider`, after the theme and the app configuration. |
| `Title` (init) | `string?` | Classes merged into the `title` slot of `KlyGuideProvider`, after the theme and the app configuration. |
