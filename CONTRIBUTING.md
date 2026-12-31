# Contributing to klyroo-guides

Thanks for helping build Klyroo. This guide takes you from a fresh clone to a merged pull request: what kind of help is most useful, how to get a working build, where the code lives, and what a reviewer looks for. Klyroo is a family of independent repositories, each with its own issues, tests, versions and releases, so a change usually belongs to exactly one of them. This one is **Klyroo.Guides**: guides over the pages of an app: the runner, the provider that draws the steps, and the getting started checklist.

## Ways to contribute

You do not need to write C# to make a difference here, and none of these needs permission first:

| Contribution | Where to start | Good to know |
| :--- | :--- | :--- |
| Fix a small, well-scoped problem | Issues labelled [good first issue](https://github.com/Klyroo/klyroo-guides/issues?q=is%3Aopen+label%3A%22good+first+issue%22) | Each one names the files involved and how to check the result. Comment on it to say you are taking it. |
| Review a translation | `src/Klyroo.Guides.Core/Localization` | Only `en` is listed in `GuidesLocales.ReviewedCodes`; the other sets are drafts. A native speaker's review of one `GuidesLocales.<Language>.cs` file, and adding its code to that list, is a complete pull request. |
| Improve the docs | `README.md` and `docs/` | Every page of [guides.klyroo.xyz](https://guides.klyroo.xyz/) links to its source with "Edit this page". A clearer sentence, a missing step or a fixed example all count. |
| Add a test | `tests/Klyroo.Guides.Tests` (bUnit and xUnit), `tests/js` (the browser module) and `tests/Klyroo.Guides.Maui.Tests` | A test that pins down a behavior the docs promise but no test checks is always welcome. |
| Try the native views on a device | `src/Klyroo.Guides.Maui` | They compile and their tests pass without a device, but nobody has run them on one yet. A report with the device, the version and what you saw is worth a lot. |
| Help someone else | [Discord](https://klyroo.xyz/discord/), [Discussions](https://github.com/Klyroo/klyroo-guides/discussions) and open issues | Reproducing a reported bug, or answering a question you know the answer to, saves a maintainer time. |

For anything larger than a bug fix (a new component, a new parameter, a new language for the highlighter, a change of behavior), open an issue or a discussion first so the design is agreed before you write code. That conversation avoids a pull request that cannot be merged as written.

## Your first pull request

1. **Clone the repository next to its siblings.** Projects reference other Klyroo repositories by relative path (`../klyroo-ui`), and CI checks out the siblings the same way, so the simplest setup is the whole family in one folder:

   ```bash
   mkdir klyroo && cd klyroo
   for r in ui query db table form dashboard display spreadsheet guides agent hotkey stack; do
     git clone https://github.com/klyroo/klyroo-$r.git
   done
   cd klyroo-guides
   ```

   Only `klyroo-ui` is needed to build this repository, and `klyroo-stack` to preview the documentation site. Fork `klyroo-guides` on GitHub first if you do not have write access, and clone your fork in its place.

2. **Install the .NET 11 SDK.** `global.json` pins 11.0.100 and rolls forward to a newer major. Install it from [dot.net](https://dot.net). The libraries also target `net10.0`, and CI installs the .NET 10 SDK next to it.

3. **Build and run the tests** to confirm your setup before you change anything:

   ```bash
   dotnet build Klyroo.Guides.slnx -c Release
   dotnet test Klyroo.Guides.slnx -c Release --no-build
   ```

4. **Branch, change, test.** Name the branch after the change (`fix/card-near-the-edge`, `docs/store-example`), make the change with a test, and run the tests again.

5. **Format and open the pull request.** Run `dotnet format Klyroo.Guides.slnx --include src/ tests/` on the files you touched, push, and open a pull request against `main`. The template lists what the reviewer will check.

## How the code is organised

```mermaid
flowchart LR
    GC["Klyroo.Guides.Core<br/>guides, steps, runner, progress"] --> G["Klyroo.Guides<br/>Blazor components"]
    UI["Klyroo.UI<br/>(klyroo-ui)"] --> G
    GC --> M["Klyroo.Guides.Maui<br/>native views"]
    UIM["Klyroo.UI.Maui<br/>(klyroo-ui)"] --> M
```

`Klyroo.Guides.Core` has no dependency at all and is checked by the NativeAOT and trimming analyzers in CI, so code there must not use reflection that the trimmer cannot see. `Klyroo.Guides` holds the Blazor components and depends on Klyroo.UI for the theming and the base components.

| Path | What lives there |
| :--- | :--- |
| `src/Klyroo.Guides.Core/Guide.cs`, `GuideStep.cs`, `GuideChoice.cs`, `GuideBeacon.cs`, `GuideText.cs`, `GuideCatalog.cs` | What an app writes: guides, steps, choices, beacons, their texts, and the list of guides and beacons with its checks. |
| `src/Klyroo.Guides.Core/GuideService.cs` | The runner: which step is current, what comes next, the hooks, what opens on a page, what is stored. |
| `src/Klyroo.Guides.Core/GuideProgress.cs`, `IGuideProgressStore.cs` | The progress of a user, its JSON, and the contract of a store. |
| `src/Klyroo.Guides/KlyGuideProvider.razor`, `KlyGuideChecklist.razor`, `KlyGuideBeacons.razor` | The components. The provider also follows the pages of the app and answers the browser module. |
| `src/Klyroo.Guides/Theming/GuidesThemes.cs`, `*Ui.cs`, `KlyrooGuidesOptions.cs` | The default classes of every slot, the `GuideUi`, `GuideChecklistUi` and `GuideBeaconUi` records for one instance, and the options `AddKlyrooGuides` configures. |
| `src/Klyroo.Guides.Core/GuidesTexts.cs`, `Localization` | Every built-in text, and one `GuidesTexts` set per locale in `GuidesLocales.<Language>.cs`, with the reviewed codes in `GuidesLocales.cs`. |
| `src/Klyroo.Guides/wwwroot` | `klyroo-guides.js` and `klyroo-guides.css` (see below). |
| `src/Klyroo.Guides.Maui` | The native views. They need the MAUI workload and are not in `Klyroo.Guides.slnx` (see [The native MAUI views](#the-native-maui-views)). |
| `build/build-css.sh` | Regenerates `klyroo-guides.css` from the sources with the Tailwind CLI (see [The stylesheet](#the-stylesheet-and-the-browser-module)). |
| `tests/Klyroo.Guides.Tests` | bUnit tests of the components and xUnit tests of the core. |
| `tests/js` | Tests of the browser module, with `node --test`. |
| `tests/Klyroo.Guides.Maui.Tests` | xUnit tests of the native views on the plain `net11.0` target, with no device. |
| `examples/GuidesCoreExample` | A console app that uses `Klyroo.Guides.Core` alone, also published with NativeAOT (see [Platforms](docs/platforms.md#nativeaot-and-trimming)). |
| `skills/klyroo-guides/SKILL.md` | The instructions an AI coding agent reads to use the library. It names parameters and types, so a change to a public API usually needs a line there too. |
| `docs/` | The pages of [guides.klyroo.xyz](https://guides.klyroo.xyz/). `docs/api-reference.md`, `docs/components.md` and `docs/components/` are generated: do not edit them by hand. |

[Concepts](docs/concepts.md) explains the life of a guide and how a step finds its target, and is the best page to read before a change to one of them.

## Build, test, format

```bash
dotnet build Klyroo.Guides.slnx -c Release
dotnet test Klyroo.Guides.slnx -c Release --no-build
node --test tests/js/*.test.mjs                           # the browser module
dotnet format Klyroo.Guides.slnx --include src/ tests/   # fix formatting of the files you touched
```

The build treats warnings as errors and nullable reference types are enabled everywhere: fix a warning instead of suppressing it, and justify any `#pragma` or `[SuppressMessage]` in the code. CI reports formatting differences but does not fail on them yet, so formatting the files you touched keeps that report from growing.

## The native MAUI views

`src/Klyroo.Guides.Maui` is built apart from the solution. Its own `Directory.Build.props` stops the one at the root from being imported (no central package versions), and its own `global.json` pins the .NET 11 SDK. It needs the MAUI workload (`dotnet workload install maui-android` on Linux, plus Java 17 for Android), and it targets `net11.0` (the target the tests run on) and `net11.0-android`, plus iOS and Mac Catalyst outside Linux and Windows on Windows. Run the commands from its folder:

```bash
cd src/Klyroo.Guides.Maui
dotnet build -f net11.0 -c Release
dotnet build -f net11.0-android -c Release
dotnet run --project ../../tests/Klyroo.Guides.Maui.Tests -c Release
```

`.github/workflows/maui.yml` runs the same build and tests on Linux, and builds the iOS, Mac Catalyst and Windows targets on macOS and Windows runners. The rules of a guide are in `Klyroo.Guides.Core`: a change to a Blazor component that changes its behavior should say in the pull request whether the native view needs the same change.

## The stylesheet and the browser module

- `src/Klyroo.Guides/wwwroot/klyroo-guides.css` is generated: the Tailwind CSS v4 theme variables and the utility classes that the sources of `src/Klyroo.Guides` use, so an app needs no Tailwind build of its own. Do not edit it by hand. When your change adds or removes a utility class, run `build/build-css.sh` and commit the stylesheet with the change. The script compiles with the Tailwind CLI 4.3.5 that the Klyroo.UI build caches under `~/.klyroo/tailwind/` (building the documentation site fetches it), and its header explains how to point it at another binary.
- `src/Klyroo.Guides/wwwroot/klyroo-guides.js` is readable source: it finds the target of a step, places the card, keeps the keyboard in the guide, places the beacons and stores the progress. Edit it directly and keep its exports. `tests/js` runs it over a page of a few objects, with observers that fire when the test says so, and the bUnit tests only stub it, so describe in the pull request how you checked a change in a browser. The playground of klyroo-stack has a page for it (`/guides`).

## Documentation site

`README.md` and the pages of `docs/` are published as a site at https://guides.klyroo.xyz/ by `.github/workflows/docs.yml`, on every push to `main` that touches them. The site reads the files as they are (the title of a page is its first heading), so edit the Markdown. What the Markdown cannot say is in `docs/site.yml`: the title and tagline of the home page, the install command, the NuGet packages linked from the header, the order and grouping of the pages and the accent color. The site itself is built from the klyroo-stack repository (`docs-site/`, whose README lists every setting).

`docs/components.md`, the pages in `docs/components/` and the navigation between the `generated components navigation` markers of `docs/site.yml` are written by `build/Klyroo.Stack.DocsBundle --component-pages` in klyroo-stack, from the same bundle as the MCP documentation server: fix an example or a parameter description there, not in this repository.

A few rules keep the README and the site in agreement:

- The site does not render raw HTML, so write plain Markdown.
- The home page reads the `Features` list, the `Packages` table and the `Klyroo ecosystem` table of the README: keep their headings and their shape.
- A line made only of linked images (the badges, the screenshot, the contributors) is shown on GitHub and left out of the site, which has its own header and demonstration.
- Images use absolute `https://` addresses, and an image stored in the repository is linked through `https://raw.githubusercontent.com/...`: the site does not serve files from the repository.

Preview it from the folder that holds this repository, `klyroo-stack` and `klyroo-ui`:

```bash
dotnet run -c Release --project klyroo-stack/docs-site/Klyroo.Docs.Site -- --repo klyroo-guides   # http://localhost:5000/
```

The build of the site stops on a link, an anchor or a file that leads nowhere, so a link to another page of `docs/` or to a file of the repository has to be right.

## Workflow

1. **Discuss first** for anything larger than a bug fix: open an issue (or comment on an existing one) so the design is agreed before you write code.
2. **Fork and branch** from `main`. Name the branch after the change: `feat/<short-topic>`, `fix/<short-topic>`, `docs/<short-topic>`, `refactor/...`, `test/...`, `ci/...` or `chore/...`.
3. **Commit** with [Conventional Commits](https://www.conventionalcommits.org/):

   ```text
   <type>(<optional scope>): <summary in the imperative, lower case, no period>

   <body: what and why, wrapped at 100 columns>

   BREAKING CHANGE: <what breaks and how to migrate>   # only when it applies
   ```

   Types: `feat`, `fix`, `docs`, `refactor`, `perf`, `test`, `build`, `ci`, `chore`. A `!` after the type (`feat!:`) or a `BREAKING CHANGE:` footer marks a breaking change.
4. **Open a pull request** against `main` and fill in the template. A draft pull request is a good way to ask for early feedback on a direction.

## What a pull request needs

- **One concern per pull request.** Unrelated refactors or reformatting go in their own pull request.
- **Tests.** A bug fix comes with a test that fails without it; a feature comes with tests of its public behavior. Never delete or disable a test to make a build pass: fix the cause, or explain in the pull request why the test was wrong.
- **Public API.** Every public type and member has XML documentation. A change to a public API is called out in the pull request; a breaking one needs a `BREAKING CHANGE:` footer and an entry in `CHANGELOG.md`.
- **Documentation.** Update `README.md` and `docs/` when behavior or usage changes. Examples must compile against the real API: never document an API that does not exist.
- **Changelog.** Add a line under `## [Unreleased]` in `CHANGELOG.md` for any user-visible change.
- **CI is green**: restore, build, tests, NativeAOT/trimming analyzers where they apply, and packaging.

## Review

A maintainer reviews every pull request. Expect questions about the public API, render modes (Static SSR, Interactive Server, WebAssembly, MAUI Blazor Hybrid), accessibility and NativeAOT compatibility: they are the places where a change that works in one app can break another. At least one maintainer approval and a green CI are required; the pull request is squash-merged, so its title must be a valid Conventional Commit. If a review asks for changes, push new commits to the same branch rather than force-pushing, so the reviewer can see what changed since their last pass.

## Versioning and releases

Klyroo.Guides follows [Semantic Versioning](https://semver.org/). While the version is `0.x`, minor versions may contain breaking changes, always listed in the changelog. [Versioning and migration](https://github.com/Klyroo/klyroo-stack/blob/main/docs/versioning.md) has the full policy: what the promise covers and how an API is removed. The version lives in `build/Version.props` (`VersionPrefix` / `VersionSuffix`) and is the same in the twelve Klyroo repositories, which release together. Maintainers release by bumping it in each of them, moving the `Unreleased` changelog entries under the new version, and running `build/tag-release.sh` from klyroo-stack: it checks that every repository is clean, on an up-to-date `main`, at that version and with a changelog section for it, then `--tag` creates the `v<version>` tags without pushing them. Pushing the tags starts the release workflows. Each one waits for the same tag in the repositories it builds on and builds them at that tag, checks that the tag matches the version, builds, tests, packs, and waits for approval before publishing to NuGet and creating the GitHub Release.

## Issues

- **Bug**: use the bug template, with the package version, the render mode or platform, and a minimal reproduction.
- **Feature**: use the feature template and describe the problem before the solution.
- **Documentation**: use the documentation template, with the page and what is wrong or missing.
- **Security**: never in a public issue; follow [SECURITY.md](./SECURITY.md).
- **Question**: ask on [Discord](https://klyroo.xyz/discord/) for a quick answer, or in [GitHub Discussions](https://github.com/Klyroo/klyroo-guides/discussions) when the answer should stay findable.

## Recognition

Once your first pull request is merged, your name appears in the [contributor graph](https://github.com/Klyroo/klyroo-guides/graphs/contributors) of the repository, and in the contributors image of the README the next time contrib.rocks refreshes it.

By contributing you agree that your contribution is licensed under the [MIT License](./LICENSE) and that you follow the [Code of Conduct](./CODE_OF_CONDUCT.md).
