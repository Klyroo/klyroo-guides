---
name: klyroo-guides
description: Klyroo in-app guides for Blazor: step-by-step tours that point at elements marked with data-guide, across pages, with KlyGuideProvider, a KlyGuideChecklist, GuideService and progress per user.
---

# Klyroo.Guides Skill

- Write guides in code: `builder.Services.AddKlyrooGuides(g => g.Add(new Guide("first-invoice") { Title = "...", Steps = [new("welcome") { Title = "..." }] }))`. The id of a guide and of a step goes in the constructor and is stored with the progress: do not rename it when you reword a text. In a WebAssembly or Auto app, call it with the same guides in both projects.
- Mount one `<KlyGuideProvider @rendermode="InteractiveServer" />` in the layout, with the render mode of the pages (none when the whole app is interactive). Load `_content/Klyroo.Guides/klyroo-guides.css` after the two stylesheets of Klyroo.UI.
- A step points at the element with `data-guide="<Target>"`, on plain HTML or on a Klyroo component. `Target` is that name, never a CSS selector. Without `Target` the card is in the middle of the page.
- `GuideStep`: `Title` (required), `Text`, `Target`, `Placement` (`GuidePlacement.Bottom`, `Top`, `Start`, `End`), `Route` (relative, `""` is the home page; set it on each step that is on another page than the one before), `Advance` (`GuideAdvance.Button`, `TargetClick`, `App`), `Interactive`, `SkipWhen`, `NextStepId`, `Choices`, `OnBeforeShowAsync`, `OnAfterLeaveAsync`.
- Branches: `Choices = [new("file") { Label = "In a file", NextStepId = "upload" }]` shows buttons in place of Next (only with `GuideAdvance.Button`). `NextStepId` on a step or a choice is the id of a step or `Guide.End`; without it the next step of the list follows. Back returns to the step really seen.
- To open what holds a target (drawer, tab, dialog), use `OnBeforeShowAsync = (context, cancellationToken) => ...` and close it in `OnAfterLeaveAsync = context => ...`. `context.Services` gives the scoped services of the user. A hook that throws is logged (`GuideEventKind.Failed`) and the step shows anyway.
- `Guide`: `Title` and `Steps` (required), `Description`, `Version` (raise it to show the guide again), `AutoStart` (once per user, on the page of the first step), `AvailableWhen`.
- For a step the user ends by doing something, use `GuideAdvance.App` and call `await Guides.CompleteStepAsync("guide", "step")` where it happens. It does nothing when that step is not the current one, so do not guard it.
- Inject `GuideService` to drive guides: `StartAsync(id or guide, resume)`, `NextAsync`, `BackAsync`, `DismissAsync` (does not come back), `Pause` (comes back), `ResetAsync`, `StatusOf(guide)`, `Changed`, `Occurred` (`GuideEvent` with `Kind`, `Guide`, `Step`, `Choice`, `Exception`, for analytics), `ChooseAsync(choiceId)`.
- `<KlyGuideChecklist Title="..." GuideIds="@(["a", "b"])" HideWhenCompleted />` lists guides with their status and a button.
- A beacon is a dot on an element for something new: `g.AddBeacon(new("export") { Target = "export-button", Title = "...", Text = "...", GuideId = "...", Route = "invoices" })` (`Text`, `GuideId` or both), shown by one `<KlyGuideBeacons @rendermode="InteractiveServer" />` next to the provider. `DismissBeaconAsync(id)`, `ResetBeaconAsync(id)`, `BeaconsFor(route)`. Use a guide for a sequence, a beacon for one hint.
- Progress is in the local storage of the browser. To keep it with the account, implement `IGuideProgressStore` (`LoadAsync`, `SaveAsync`, `RemoveAsync`, for the current user) and register it with `AddScoped<IGuideProgressStore, T>()`. Tests use `InMemoryGuideProgressStore`.
- `SkipWhen` and `AvailableWhen` run on guides shared by every user: do not capture a scoped service. For a condition on the user, build the guide in a component and call `StartAsync(guide)`. A condition hides a step and protects nothing.
- Translate your texts with a function, `Title = new(() => Strings.Title)`. Change built-in ones with `AddKlyrooGuides(g => g.Texts("fr", t => t with { ... }))`.
- Looks: `g.Guide.Slot("card", "...")`, `g.Checklist.Slot("root", "...")` and `g.Beacon.Slot("dot", "...")` for the app, `Ui="@(new GuideUi { Card = "..." })"`, `GuideChecklistUi` or `GuideBeaconUi` for one instance, `StepContent` for a picture in a step.
- A target inside an open modal dialog works with nothing to set. The guide hides while a modal that does not hold its target is open. Nothing is shown under static server rendering.
