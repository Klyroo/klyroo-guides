# Changelog

All notable changes to this project are documented in this file. The format is based on
[Keep a Changelog](https://keepachangelog.com/en/1.1.0/), and this project adheres to
[Semantic Versioning](https://semver.org/spec/v2.0.0.html).

## [Unreleased]

## [0.2.0-preview.1]

### Added

- Guides with branches: `GuideStep.Choices` asks a question whose answers lead to different steps, `GuideStep.NextStepId` jumps to another step, and `Guide.End` ends the guide. `GuideService.ChooseAsync` gives an answer from code, and `GuideEventKind.ChoiceMade` reports it with `GuideEvent.Choice`. A guide that would go round without end is refused.
- `GuideStep.OnBeforeShowAsync` and `OnAfterLeaveAsync` prepare the page for a step and put it back: open a drawer, switch a tab, load a record. The first one is canceled when the guide leaves the step. `GuideService.IsPreparing` says that a step is not ready yet, and `GuideService.Navigator` lets another UI go to the page of a step before its hook. An exception in a hook is logged and raised as `GuideEventKind.Failed` with `GuideEvent.Exception`; the guide goes on.
- A step can point into an open modal dialog. The guide moves into the dialog that holds its target, and Escape closes the guide without closing the dialog.
- Beacons: `GuideBeacon` puts a dot on an element of the page that opens a short text, starts a guide, or both. `KlyGuideBeacons` shows them without dimming the page, and hides a dot whose target is covered or out of view. `AddBeacon` on the catalog and on the options, and `GuideService.BeaconsFor`, `GuideOf`, `DismissBeaconAsync` and `ResetBeaconAsync`. A dismissal is kept in the progress store under `beacon:` and the name of the beacon.
- New texts `GuidesTexts.Tip`, `GotIt` and `ShowMe` in the twelve languages. Only English is reviewed.
- `GuideProgress.Visited` keeps the path of the user in a guide with branches. A store that does not keep it still works.
- `GuideUi.Choices` and the `choices` slot style the answers of a step.
- `Klyroo.Guides.Maui`: the guides on native .NET MAUI pages, with no web view. `KlyGuide.Target` names a view, `KlyGuideOverlay` lights it and shows the card, `KlyGuideBeacons` and `KlyGuideChecklist` do what they do in Blazor, and `UseKlyrooGuides` registers them with navigation through Shell and the progress in the preferences of the app (`PreferencesGuideProgressStore`). It is built from source and is not on NuGet. It was never run on a device.

### Changed

- **Breaking:** Back returns to the step the user really saw. A step left out by `SkipWhen` that becomes available later is no longer inserted before the current one, and `GuideService.Position`, `Count` and `CanGoBack` follow the path of the user in place of the order of the list.
- `GuidesTexts` and `GuidesLocales` moved to `Klyroo.Guides.Core`, so that every UI over the core shares them. Their names are the same, and `Klyroo.Guides` forwards them: an app needs no change. `GuidesLocales.Resolve` gives the texts of a culture.
- The browser module no longer runs on each frame while a step is shown. It listens to scrolls, sizes, transitions and changes of the page, and follows a target that moves with an `IntersectionObserver`.
- A step whose target is behind the dialog of the step before it waits until the dialog closes.

### Fixed

- A step whose `Route` is `"./"` or starts with `./` shows. The address was taken for another page than the one it leads to, so the guide paused itself as soon as it got there.

## [0.1.0-preview.4]

The first release. It has the version of the other Klyroo packages, and works with Klyroo.UI 0.1.0-preview.4.

### Added

- `Klyroo.Guides.Core`: guides and steps as typed records (`Guide`, `GuideStep`), the runner `GuideService` with automatic starts, conditions, versions and resuming, and the `IGuideProgressStore` contract with source-generated JSON. No UI dependency, NativeAOT compatible.
- `Klyroo.Guides`: `KlyGuideProvider`, which points at an element of the page marked with `data-guide`, keeps it in view when the window changes size, and keeps the keyboard and the focus in the guide, and `KlyGuideChecklist`, a getting started list with the progress of the user. `AddKlyrooGuides` registers them, and keeps the progress in the local storage of the browser unless the app registers its own store.
- Built-in texts for the twelve locales of Klyroo.UI. Only English is reviewed: the others are drafts.
- In Development, the log names a guide that starts without a `KlyGuideProvider` and a step whose target is not on the page.
