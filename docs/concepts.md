# Concepts

This page explains how the pieces of Klyroo.Guides fit together and why they are shaped the way they are. For task recipes see [Guides](guides.md), and for every member see the [API reference](api-reference.md).

## The packages

```text
Klyroo.Guides.Core                             Klyroo.Guides
(no UI dependency, NativeAOT compatible)       (Blazor, builds on Klyroo.UI)

GuideCatalog   the guides of the app  ◄─────── AddKlyrooGuides(g => g.Add(...))
     │
GuideService   the guide that runs    ─Changed─► KlyGuideProvider    mask, highlight, card, focus, pages
     │         and the progress       ─Changed─► KlyGuideChecklist   status and buttons
     │                                ─Changed─► KlyGuideBeacons     dots on the page
     │
IGuideProgressStore                   ◄─────── BrowserGuideProgressStore   local storage
```

The core decides which step is current and what the user has seen. It knows nothing of elements, pages or Blazor: a route is a string to compare, and a target is a name. It also holds the built-in texts, in twelve languages, for any UI to use. The Blazor package draws the current step, goes to its page and tells the service what happened there. This is why a guide can be tested without a browser, and why `Klyroo.Guides.Maui` can draw the same guides on native pages: it follows the same service, with views in place of elements and Shell in place of the address bar.

The guides are in a singleton, because they are the same for everyone. `GuideService` is scoped: one per circuit in Interactive Server, one per app in WebAssembly. In a native app it is a singleton.

## The life of a guide

A guide is in one of four states for a user:

| State | How a user gets there | Opens by itself |
| :--- | :--- | :--- |
| `NotStarted` | Never saw the guide, or only an older `Version` | With `AutoStart`, on the page of its first step |
| `InProgress` | Started it, and neither finished nor closed it | On the page of the step it stopped at |
| `Completed` | Reached the end | No |
| `Dismissed` | Closed it, with the button or Escape | No |

A guide **pauses** when the user goes to another page than the one of the step, or when the target leaves the page. It stays in progress, and comes back with its page. This is different from closing: someone who goes to look at something else has not refused the guide.

`StartAsync` shows a guide in any state. Only one runs at a time, and starting another pauses the first.

## How a step finds its target

A step names its target, and the element carries the name in `data-guide`. The name is a contract between the guide and the page: a CSS selector would break with a change of markup, and an `ElementReference` would not work for an element of another page or component.

The browser module then does the rest, while a step is shown:

1. It waits for a visible element with that name, for `TargetTimeout`. The first visible one counts, so a menu written once for the desktop and once for the phone can use the name twice.
2. It scrolls to it, darkens the page except for a hole around it, and places the card on the preferred side, or on another one that has room.
3. It follows the element when it moves, and looks for it again when Blazor replaces it.

It does not poll. It listens to what can move an element: scrolls, changes of the markup and of sizes, transitions, and an `IntersectionObserver` cut to the place of the target, which fires when anything else moves it. A page at rest costs nothing.

When the element never comes, the guide leaves the step out, in the direction the user was going. A guide that found nothing to show at all leaves no trace: it counts as not started, and gets another chance on the next visit. When the element was there and leaves, the guide pauses.

## The path of the user

The steps of a guide are a list, and `NextStepId` and `Choices` turn it into a graph. `GuideService` keeps the steps the user has seen, in order. Back takes the last one off. `Position` is the length of that path, and `Count` adds what follows if the user chooses nothing more. A guide with branches stores the path with the progress, so Back still works after a reload.

The way through a guide without choices has to end, and this is checked when the guide is added. A loop can only be made by a user who chooses it.

## Around a step

A step with hooks has three moments:

```text
the guide goes to the step ─► OnBeforeShowAsync ─► the target is looked for, the card shows ─► the guide leaves ─► OnAfterLeaveAsync
        IsPreparing = true                          IsPreparing = false, StepShown
```

The step becomes the current one and is stored at once, before its hook runs. A reload in the middle therefore comes back to it and runs the hook again. Hooks run one at a time, in order: the next step is not prepared before the last one is put back, and a canceled hook is waited for. This is what keeps a drawer that still opens from being closed first.

An exception in a hook is an event and not an error of the caller. `CompleteStepAsync` is often called right after a record is saved, and a drawer that does not open must not look like a failed save.

## Going to another page

The step is stored before the guide navigates. If the page loads entirely, the provider that starts there reads the progress and continues at that step.

A step that waits for a click or an action often leads to another page by itself: the user clicks "New invoice" and arrives on the form. The guide does not pause then. The next step takes the page the user arrived on.

## The page behind the guide

The mask, the highlight and the card are a native popover in the top layer, so no `z-index` or `overflow` of the page cuts them. An open modal dialog makes everything outside it unavailable, so the module moves the popover into the dialog while the target is there, and back after. The hole of the mask is a clip path, which lets the pointer through: when the step lets the user use the target, it is really the element that is clicked, not a copy. When it does not, a transparent layer closes the hole.

The page scrolls to the target when the step opens, and again when a new size of the window, such as a rotated phone or an open keyboard, pushes the target out of view. The user can still scroll away from it.

Each step is a `dialog` for assistive technology, named by its title and described by its text. It takes the focus when it comes, so a screen reader reads it, and takes it back from a page that moves it by itself, such as `FocusOnNavigate` after a change of page. It is modal only when the target cannot be used. The focus goes back at the end to the element that had it before the first step.

## Beacons

A beacon is not a small guide. It never opens by itself, it leaves the page as it is, and several can show at once. This is why it has its own type, and its own component to place in the layout.

The dots are in one layer in the top layer of the page, like the guide, so a dot could end up over a header or a menu that covers its target. The module therefore asks the browser what is really at the corner of the target, and hides the dot when it is something else. The dots come last in the order of the Tab key, after the page.

There is no dot while a guide runs: it would compete with the step.

## Progress and errors

`GuideService` changes its state first and stores it after: a slow store does not slow the guide. The writes go one at a time, in order. A store that fails is reported by the task of the call (`await Guides.NextAsync()`), and by the log when the call comes from the buttons of the card. The guide goes on.

The local storage belongs to the user, who can edit or clear it. What cannot be read counts as no progress.

## Design decisions and trade-offs

- **Guides are code, not data.** The compiler and the tests see them, and a renamed feature is found with a search. The price is a release to change a text. Since a `Guide` is a record and `StartAsync` accepts one that is not in the catalog, an app can build guides from its own database.
- **A missing target is not an error for the user.** It is one for you, so it is in the log in Development and in `GuideEventKind.TargetMissing` in production.
- **One provider, one guide at a time.** Two guides at once would fight for the attention they are meant to direct.
- **No tooltips or announcements.** This library remembers what each user has seen. Help that stays there for good is `KlyTooltip` or `KlyPopover` of Klyroo.UI.
