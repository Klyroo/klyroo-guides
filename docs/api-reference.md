# Klyroo.Guides API reference

> Generated from the compiled assemblies and their XML documentation. Do not edit by hand.

## Klyroo.Guides.Core

Static classes and extensions (1) · Classes (4) · Records (7) · Structs (1) · Interfaces (1) · Enums (4)

### Static classes and extensions

#### `GuidesLocales`

`Klyroo.Guides` · service

The built-in texts of Klyroo.Guides, one set per locale of Klyroo.UI (`KlyLocales.All`) and keyed by the same codes. A Blazor component picks the set of its current `KlyLocale.Code`, so "pt-PT" gets "pt" and an unknown language gets English. Change a set with `KlyrooGuidesOptions.Texts`.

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

| Method | Returns | Description |
| :--- | :--- | :--- |
| `static Resolve(CultureInfo? culture = null)` | `GuidesTexts` | The set of a culture: its own, the one of the closest parent culture that has one ("fr-CA" gets "fr"), or English. For a UI that follows the culture of the app and not a locale of Klyroo.UI. |

### Classes

#### `GuideCatalog`

`Klyroo.Guides` · class

The guides and the beacons of the app, in the order they were added. Register one per app; it does not change once the app runs.

| Constructor | Description |
| :--- | :--- |
| `GuideCatalog()` | Creates an empty catalog. |

| Property | Type | Description |
| :--- | :--- | :--- |
| `All` | `IReadOnlyList<Guide>` | Every guide, in the order they were added. |
| `Beacons` | `IReadOnlyList<GuideBeacon>` | Every beacon, in the order they were added. |

| Method | Returns | Description |
| :--- | :--- | :--- |
| `Add(Guide guide)` | `GuideCatalog` | Adds a guide. |
| `AddBeacon(GuideBeacon beacon)` | `GuideCatalog` | Adds a beacon. |
| `TryGet(string id, out Guide? guide)` | `bool` | Finds a guide by its name. |

#### `GuideService`

`Klyroo.Guides` · class

Runs the guides of the current user: starts them, moves from step to step, and keeps the progress in the `IGuideProgressStore`. Inject it to start a guide from a button or a menu; `KlyGuideProvider` draws the current step.

| Constructor | Description |
| :--- | :--- |
| `GuideService(GuideCatalog catalog, IGuideProgressStore store, TimeProvider? time = null)` | Creates the service of one user. |
| `GuideService(GuideCatalog catalog, IGuideProgressStore store, TimeProvider? time, IServiceProvider? services)` | Creates the service of one user, and gives the services of this user to the hooks of the steps. |

| Property | Type | Description |
| :--- | :--- | :--- |
| `CanGoBack` | `bool` | Whether the user saw a step before the current one. |
| `Count` | `int` | The number of steps on the path of the user: the ones already seen, the current one, and the ones that follow when the user chooses nothing. It can change after a choice (`GuideStep.Choices`). 0 when no guide runs. |
| `Current` | `Guide?` | The guide that runs, or `null`. |
| `Guides` | `IReadOnlyList<Guide>` | The guides of the app that are available to this user, in the order they were added. |
| `IsLastStep` | `bool` | Whether nothing follows the current step, whatever the user chooses. |
| `IsLoaded` | `bool` | Whether the stored progress was read. Before that, every guide looks not started. |
| `IsPreparing` | `bool` | Whether the current step is not ready to be shown: the guide is on its way to the page of the step, or one of the hooks of the steps runs. A UI hides the step before it, and shows this one when `Changed` says that the value is `false` again. |
| `Navigator` (get, set) | `Func<string, CancellationToken, Task>?` | Goes to the page of a step. The UI that shows the guides sets it (`KlyGuideProvider` does): it receives the `GuideStep.Route` of each step that has one, once the progress is on its way to the store and before `GuideStep.OnBeforeShowAsync`, and returns when the page is there. It does nothing when the user is already on the page. Without it, a UI reads the route of `GuideService.Step` itself. |
| `Position` | `int` | The position of the current step on the path of the user, from 1. 0 when no guide runs. |
| `Step` | `GuideStep?` | The step to show, or `null` when no guide runs. |

| Event | Type | Description |
| :--- | :--- | :--- |
| `Changed` | `Action?` | Raised when the current step, the progress of a guide or a beacon changes. |
| `Occurred` | `Action<GuideEvent>?` | Raised for each thing that happens in a guide, to send it to your analytics. To prepare the page for a step, see `GuideStep.OnBeforeShowAsync`. |

| Method | Returns | Description |
| :--- | :--- | :--- |
| `BackAsync()` | `Task` | Goes back to the step the user saw before this one. Does nothing when there is none. |
| `BeaconsFor(string route)` | `IReadOnlyList<GuideBeacon>` | The beacons to show on a page: available to this user, not dismissed, and whose guide, if they have one, still has something to teach. Empty while a guide runs, and until the stored progress was read (`GuideService.LoadAsync`). A target that is not on the page is for the UI to leave out. |
| `ChooseAsync(string choiceId)` | `Task<bool>` | Goes where a choice of the current step leads, or completes the guide when it leads to `Guide.End`. |
| `CompleteStepAsync(string guideId, string stepId)` | `Task<bool>` | Says that the user did what a step asked, and goes to the next one. Call it where the thing happens, whether a guide runs or not: it does nothing unless this step is the current one. |
| `DismissAsync()` | `Task` | Closes the guide because the user does not want it: it does not start or resume by itself again. Does nothing when no guide runs. |
| `DismissBeaconAsync(string beaconId)` | `Task` | Takes a beacon away for good: it does not come back unless its `GuideBeacon.Version` is raised. |
| `GuideOf(GuideBeacon beacon)` | `Guide?` | The guide a beacon starts, or `null` when it has none or this user cannot have it. |
| `LoadAsync(CancellationToken cancellationToken = default)` | `Task` | Reads the stored progress, once. The methods that need it call it themselves; call it to show the status of the guides on a page of your own. |
| `NextAsync()` | `Task` | Goes to the next step, or completes the guide on the last one. On a step with `GuideStep.Choices` it goes where the step leads without a choice. Does nothing when no guide runs. |
| `OpenForPageAsync(string route)` | `Task<bool>` | Opens the guide that belongs to a page, when no guide runs: the one the user left in progress on it, or else the first guide with `Guide.AutoStart` that starts on it and that the user has not seen. `KlyGuideProvider` calls it on each page. |
| `Pause()` | `void` | Hides the guide and keeps it in progress: `GuideService.OpenForPageAsync` or a start with `resume` continues it. It does not wait for the `GuideStep.OnAfterLeaveAsync` of the step. Does nothing when no guide runs. |
| `ProgressOf(string guideId)` | `GuideProgress?` | The stored progress of a guide, or `null` when the user has not seen it. It can be about an older version, see `GuideService.StatusOf`. |
| `ReportMissingTargetAsync(string stepId)` | `Task` | Says that the target of the current step is not on the page. The guide goes on in the direction it was moving. When there is nothing left to show it ends: as completed when the user saw at least one step, and otherwise as if it had never started. A guide that was just resumed is paused instead, since the user can be on another page than the step. |
| `ResetAsync(string guideId)` | `Task` | Forgets the progress of a guide, so that it counts as not started. A guide that runs is closed first. |
| `ResetBeaconAsync(string beaconId)` | `Task` | Forgets that the user dismissed a beacon, so that it shows again. |
| `StartAsync(string guideId, bool resume = false)` | `Task<bool>` | Starts a guide of the catalog. The guide that runs, if any, is paused. |
| `StartAsync(Guide guide, bool resume = false)` | `Task<bool>` | Starts a guide, in the catalog or not. The guide that runs, if any, is paused. |
| `StatusOf(Guide guide)` | `GuideStatus` | How far the user is in a guide. Progress in an older `Guide.Version` counts as not started. |

#### `GuideStepContext`

`Klyroo.Guides` · class

What the hooks of a step receive (`GuideStep.OnBeforeShowAsync` and `GuideStep.OnAfterLeaveAsync`).

| Property | Type | Description |
| :--- | :--- | :--- |
| `Guide` | `Guide` | The guide. |
| `Guides` | `GuideService` | The service that runs the guide of this user. |
| `Services` | `IServiceProvider?` | The services of this user, when the app registered the guides with `AddKlyrooGuides`. A guide of the catalog is shared by every user, so its hooks take what belongs to one user from here. `null` for a `GuideService` created without services. |
| `Step` | `GuideStep` | The step that comes or that was left. |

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

A guide: a list of steps that shows the user how to do one thing in the app. The steps follow each other in order, unless one names the step after it (`GuideStep.NextStepId`) or lets the user choose (`GuideStep.Choices`).

| Constructor | Description |
| :--- | :--- |
| `Guide(string id)` | Creates a guide. |

| Field | Type | Description |
| :--- | :--- | :--- |
| `const End = ""` | `string` | The end of the guide, for a `GuideStep.NextStepId` or a `GuideChoice.NextStepId` that completes the guide where other steps follow in the list. |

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

#### `GuideBeacon`

`Klyroo.Guides` · record

A beacon: a dot on an element of the page, for something the user can discover without being interrupted. The user opens it to read a short text, to start a guide, or both. It does not dim the page, and once the user dismisses it, it does not come back.

| Constructor | Description |
| :--- | :--- |
| `GuideBeacon(string id)` | Creates a beacon. |

| Property | Type | Description |
| :--- | :--- | :--- |
| `AvailableWhen` (init) | `Func<bool>?` | Whether the beacon exists for this user. `null` is always available. |
| `GuideId` (init) | `string?` | The name of a guide of the catalog that the beacon starts, or `null`. |
| `Id` | `string` | The name of the beacon, unique among the beacons of the app. |
| `IsAvailable` | `bool` | Whether `GuideBeacon.AvailableWhen` lets this user have the beacon. |
| `Placement` (init) | `GuidePlacement` | The side of the target the text goes to when there is room. |
| `Route` (init) | `string?` | The page of the beacon, relative to the base address of the app; `""` is the home page. By default it shows on every page that has its target. |
| `Target` (required init) | `string` | The name of the element that gets the dot, as for `GuideStep.Target`: the value of its `data-guide` attribute in a Blazor app. |
| `Text` (init) | `GuideText` | The text that opens. Without it, `GuideBeacon.GuideId` starts as soon as the user opens the beacon. |
| `Title` (required init) | `GuideText` | What the beacon is about, in a few words. It is the title of the text, and what a screen reader says for the dot. |
| `Version` (init) | `int` | The version of the content. Raise it to show the beacon again to the people who dismissed an older version. |

#### `GuideChoice`

`Klyroo.Guides` · record

One answer of a `GuideStep` that lets the user decide what comes next. The card shows a button for each choice, in place of the Next button.

| Constructor | Description |
| :--- | :--- |
| `GuideChoice(string id)` | Creates a choice. |

| Property | Type | Description |
| :--- | :--- | :--- |
| `Id` | `string` | The name of the choice, unique in its step. |
| `Label` (required init) | `GuideText` | The text of the button. |
| `NextStepId` (init) | `string?` | The step the choice leads to, which can be an earlier one, or `Guide.End` to complete the guide. `null` goes where the step goes without a choice: to its own `GuideStep.NextStepId`, or to the step below it. |

#### `GuideEvent`

`Klyroo.Guides` · record

Something that happened in a guide, for analytics or to prepare the page of a step.

| Constructor | Description |
| :--- | :--- |
| `GuideEvent(GuideEventKind Kind, Guide Guide, GuideStep? Step)` | Something that happened in a guide, for analytics or to prepare the page of a step. |

| Property | Type | Description |
| :--- | :--- | :--- |
| `Choice` (init) | `GuideChoice?` | What the user chose, for `GuideEventKind.ChoiceMade`. |
| `Exception` (init) | `Exception?` | What went wrong, for `GuideEventKind.Failed`. |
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
| `Visited` (init) | `IReadOnlyList<string>?` | The steps the user went through before `GuideProgress.StepId`, in order, so that Back returns to them after a reload. Only a guide in progress whose steps branch (`GuideStep.NextStepId`, `GuideStep.Choices`) has them. A store may leave them out: Back then follows the shortest way to the step. |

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
| `Choices` (init) | `IReadOnlyList<GuideChoice>` | Asks the user what comes next: the card shows these buttons in place of the Next button. Each one leads to a step of its own (`GuideChoice.NextStepId`), and Back returns here. Empty by default. |
| `Id` | `string` | The name of the step, unique in its guide. |
| `Interactive` (init) | `bool` | Lets the user click and type in the target while the step is shown. A step that does not advance with the Next button always does. |
| `IsTargetUsable` | `bool` | Whether the user can use the target while the step is shown. |
| `NextStepId` (init) | `string?` | The step that follows this one, when it is not the one below it in the list: the name of a step, or `Guide.End` to complete the guide here. A step that `GuideStep.SkipWhen` leaves out is passed over, and the guide goes where that step leads. |
| `OnAfterLeaveAsync` (init) | `Func<GuideStepContext, Task>?` | Puts the page back after the guide left the step, in any way: next, back, closed, paused, completed, or left out because its target was missing. The next step waits for the task to end. It runs for each step whose turn came, also when `GuideStep.OnBeforeShowAsync` failed or was canceled, so what one opened the other can close. |
| `OnBeforeShowAsync` (init) | `Func<GuideStepContext, CancellationToken, Task>?` | Prepares the page before the step shows: opens the drawer or the tab that holds its target, loads something. It runs once the guide is on the `GuideStep.Route` of the step, each time the step comes, in both directions. The guide shows nothing until the task ends. |
| `Placement` (init) | `GuidePlacement` | The side of the target the card prefers. |
| `Route` (init) | `string?` | The page the step is on, relative to the base address of the app (`"invoices"`, `""` for the home page). The guide goes to it before it shows the step. `null` stays on the current page. |
| `SkipWhen` (init) | `Func<bool>?` | Leaves the step out when it returns `true`: a feature the user has no access to, something already done. It is called each time the guide looks for a step to show, in both directions. |
| `Target` (init) | `string?` | The element the step points at: the value of its `data-guide` attribute (`<KlyButton data-guide="new-invoice">`). `null` shows the card in the middle of the page, for a welcome or a closing message. |
| `Text` (init) | `GuideText` | The text of the card, under the title. |
| `Title` (required init) | `GuideText` | The title of the card. It also names the card for screen readers. |

#### `GuidesTexts`

`Klyroo.Guides` · record

The built-in texts of the guides, the checklist and the beacons, in Blazor and in .NET MAUI: buttons, counters and accessible names. There is one set per locale of Klyroo.UI (`GuidesLocales`), and a component shows the set of its current locale. Change a set with `KlyrooGuidesOptions.Texts`.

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
| `GotIt` (init) | `string` | The button that dismisses a beacon (`"Got it"`). |
| `Next` (init) | `string` | The button that goes to the next step (`"Next"`). |
| `Replay` (init) | `string` | The button of a completed guide (`"Show again"`). |
| `ShowMe` (init) | `string` | The button of a beacon that starts a guide (`"Show me how"`). |
| `Start` (init) | `string` | The button of a guide that was not started, or that was closed at the start (`"Start"`). |
| `StepOf` (init) | `Func<int, int, string>` | The position in a guide, given the position of the step and the number of steps (`"Step 2 of 5"`). |
| `Tip` (init) | `Func<string, string>` | The accessible name of the dot of a beacon, given its title (`"Tip: Export to Excel"`). |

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
| `ChoiceMade` | The user chose one of the `GuideStep.Choices` of a step, see `GuideEvent.Choice`. The step it leads to follows with `GuideEventKind.StepShown`. |
| `Failed` | A hook of a step, or going to its page, threw `GuideEvent.Exception`. The guide goes on. |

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

Components (3) · Static classes and extensions (1) · Classes (2) · Records (3)

### Components

#### `KlyGuideBeacons`

`Klyroo.Guides` · component · inherits `KlyComponentBase`

Shows the beacons of the app: a dot on each element of the page that a `GuideBeacon` names, which opens a short text or starts a guide. Place it once in your layout, next to `KlyGuideProvider`, with the same render mode.

| Parameter | Type | Description |
| :--- | :--- | :--- |
| `Ui` | `GuideBeaconUi?` | Per-instance class overrides of the slots of the beacons, see `GuideBeaconUi`. They are merged after the theme, and `Class` wins on the root slot. |

Also accepts the parameters of `KlyComponentBase`.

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
| `Beacon` | `ComponentTheme` | The look of `KlyGuideBeacons`. Add classes in `AddKlyrooGuides`. |
| `Catalog` | `GuideCatalog` | The guides of the app. Add one with `KlyrooGuidesOptions.Add`. |
| `Checklist` | `ComponentTheme` | The look of `KlyGuideChecklist`. Add classes in `AddKlyrooGuides`. |
| `Guide` | `ComponentTheme` | The look of `KlyGuideProvider`: its slots (`mask`, `highlight`, `card`, `title`...) with their default classes. Add classes in `AddKlyrooGuides`. |
| `StorageKey` (get, set) | `string` | The key of the progress in the local storage of the browser. Change it when two apps share one origin. |
| `TargetTimeout` (get, set) | `TimeSpan` | How long a step waits for its target to come on the page (data that loads, a page that renders) before the guide goes on without it. 5 seconds by default. |

| Method | Returns | Description |
| :--- | :--- | :--- |
| `Add(Guide guide)` | `KlyrooGuidesOptions` | Adds a guide. |
| `AddBeacon(GuideBeacon beacon)` | `KlyrooGuidesOptions` | Adds a beacon: a dot on an element of the page, shown by `KlyGuideBeacons`. |
| `Texts(string localeCode, Func<GuidesTexts, GuidesTexts> change)` | `KlyrooGuidesOptions` | Changes the texts of a locale, like `KlyLocales.Extend` does for Klyroo.UI: `change` receives the set the locale resolves to and returns the one to use, usually `t => t with { ... }`. `localeCode` is a code of `KlyLocales.All` ("fr"), or the code of a locale you added ("en-AU", "tlh"): a locale without a set of its own starts from the set `KlyLocales.ResolveCode` picks for it, then its changes apply. The texts become read-only the first time a component resolves one. |

### Records

#### `GuideBeaconUi`

`Klyroo.Guides` · record

Per-instance class overrides of `KlyGuideBeacons` slots.

| Property | Type | Description |
| :--- | :--- | :--- |
| `Beacon` (init) | `string?` | Classes merged into the `beacon` slot of `KlyGuideBeacons`, after the theme and the app configuration. |
| `Card` (init) | `string?` | Classes merged into the `card` slot of `KlyGuideBeacons`, after the theme and the app configuration. |
| `Dot` (init) | `string?` | Classes merged into the `dot` slot of `KlyGuideBeacons`, after the theme and the app configuration. |
| `Footer` (init) | `string?` | Classes merged into the `footer` slot of `KlyGuideBeacons`, after the theme and the app configuration. |
| `Pulse` (init) | `string?` | Classes merged into the `pulse` slot of `KlyGuideBeacons`, after the theme and the app configuration. |
| `Root` (init) | `string?` | Classes merged into the `root` slot of `KlyGuideBeacons`, after the theme and the app configuration. |
| `Text` (init) | `string?` | Classes merged into the `text` slot of `KlyGuideBeacons`, after the theme and the app configuration. |
| `Title` (init) | `string?` | Classes merged into the `title` slot of `KlyGuideBeacons`, after the theme and the app configuration. |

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

#### `GuideUi`

`Klyroo.Guides` · record

Per-instance class overrides of `KlyGuideProvider` slots.

| Property | Type | Description |
| :--- | :--- | :--- |
| `Body` (init) | `string?` | Classes merged into the `body` slot of `KlyGuideProvider`, after the theme and the app configuration. |
| `Card` (init) | `string?` | Classes merged into the `card` slot of `KlyGuideProvider`, after the theme and the app configuration. |
| `Choices` (init) | `string?` | Classes merged into the `choices` slot of `KlyGuideProvider`, after the theme and the app configuration. |
| `Close` (init) | `string?` | Classes merged into the `close` slot of `KlyGuideProvider`, after the theme and the app configuration. |
| `Footer` (init) | `string?` | Classes merged into the `footer` slot of `KlyGuideProvider`, after the theme and the app configuration. |
| `Header` (init) | `string?` | Classes merged into the `header` slot of `KlyGuideProvider`, after the theme and the app configuration. |
| `Highlight` (init) | `string?` | Classes merged into the `highlight` slot of `KlyGuideProvider`, after the theme and the app configuration. |
| `Mask` (init) | `string?` | Classes merged into the `mask` slot of `KlyGuideProvider`, after the theme and the app configuration. |
| `Progress` (init) | `string?` | Classes merged into the `progress` slot of `KlyGuideProvider`, after the theme and the app configuration. |
| `Root` (init) | `string?` | Classes merged into the `root` slot of `KlyGuideProvider`, after the theme and the app configuration. |
| `Text` (init) | `string?` | Classes merged into the `text` slot of `KlyGuideProvider`, after the theme and the app configuration. |
| `Title` (init) | `string?` | Classes merged into the `title` slot of `KlyGuideProvider`, after the theme and the app configuration. |
