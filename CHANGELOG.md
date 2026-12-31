# Changelog

All notable changes to this project are documented in this file. The format is based on
[Keep a Changelog](https://keepachangelog.com/en/1.1.0/), and this project adheres to
[Semantic Versioning](https://semver.org/spec/v2.0.0.html).

## [Unreleased]

## [0.1.0-preview.4]

The first release. It has the version of the other Klyroo packages, and works with Klyroo.UI 0.1.0-preview.4.

### Added

- `Klyroo.Guides.Core`: guides and steps as typed records (`Guide`, `GuideStep`), the runner `GuideService` with automatic starts, conditions, versions and resuming, and the `IGuideProgressStore` contract with source-generated JSON. No UI dependency, NativeAOT compatible.
- `Klyroo.Guides`: `KlyGuideProvider`, which points at an element of the page marked with `data-guide`, keeps it in view when the window changes size, and keeps the keyboard and the focus in the guide, and `KlyGuideChecklist`, a getting started list with the progress of the user. `AddKlyrooGuides` registers them, and keeps the progress in the local storage of the browser unless the app registers its own store.
- Built-in texts for the twelve locales of Klyroo.UI. Only English is reviewed: the others are drafts.
- In Development, the log names a guide that starts without a `KlyGuideProvider` and a step whose target is not on the page.
