# FAQ

Troubleshooting by symptom, and common questions.

## Troubleshooting

In Development, the log of the app names the two most common mistakes: a guide that starts with no provider to show it, and a step whose target is not on the page.

### Nothing happens when a guide starts

**Cause:** no `KlyGuideProvider` shares the services of the code that starts it. In the default Blazor Web App the layout is static, and a provider there without a render mode does nothing.
**Fix:** add `<KlyGuideProvider @rendermode="InteractiveServer" />` to the layout, with the render mode of your pages, or `<KlyGuideProvider />` when the whole app is interactive.

### A step is left out

**Cause:** no visible element had the name of its `Target` within `TargetTimeout` (5 seconds). The attribute is missing or misspelled, the element is on another page, or it is hidden in a closed menu.
**Fix:** check `data-guide`, set the `Route` of the step, or [open what contains the target](guides.md#prepare-the-page-for-a-step).

### The guide does not open by itself

**Cause:** `AutoStart` works once per user. You have completed or closed the guide in this browser, or the page is not the `Route` of its first step, or another guide runs.
**Fix:** while you write a guide, call `await Guides.ResetAsync("my-guide")` from a button, or remove the `klyroo-guides` key from the local storage in the developer tools of the browser.

### The guide goes away when I change page

**Cause:** it is paused: the step belongs to the page you left.
**Fix:** none is needed, it continues when you come back. When the change of page is part of the guide, give the next step a `Route`, or make the current one `TargetClick` or `App`.

### The card has no styling, or is in a corner

**Cause:** `klyroo-guides.css` is not loaded, or comes before the stylesheets of Klyroo.UI.
**Fix:** add `<link rel="stylesheet" href="@Assets["_content/Klyroo.Guides/klyroo-guides.css"]" />` after them.

### A class I added to a slot has no effect

**Cause:** `klyroo-guides.css` only contains the classes the library uses.
**Fix:** use a class your app already compiles, compile your own Tailwind (see the Klyroo.UI documentation), or write a CSS rule for it.

### The guide disappears when a dialog opens

**Cause:** a modal dialog makes the rest of the page unavailable, and the target of the step is not in it. The guide comes back when the dialog closes.
**Fix:** none is needed. When the dialog is part of the guide, give it a step of its own, see [Point into a dialog](guides.md#point-into-a-dialog).

### The guide goes away between two steps and does not come back

**Cause:** the `OnBeforeShowAsync` of the step has not ended.
**Fix:** pass the cancellation token on to what the hook waits for, and give it a limit of its own when it depends on a server.

### A beacon does not show

**Cause:** `KlyGuideBeacons` is not in the layout or has no render mode, the beacon was dismissed, its guide was completed or closed, a guide runs, or its target is hidden, scrolled away or covered.
**Fix:** check `data-guide` and the `Route` of the beacon, and call `await Guides.ResetBeaconAsync("my-beacon")` while you write it.

### The user cannot click the lit element

**Cause:** a step with a Next button shows its target without letting the user use it.
**Fix:** set `Interactive = true`, or an `Advance` that waits for the action.

## Questions

### Can I use Klyroo.Guides without Klyroo.UI?

Not the Blazor package: it depends on Klyroo.UI for its tokens, slots, buttons and icons. `Klyroo.Guides.Core` has no such dependency. The rest of your app does not have to use Klyroo components: `data-guide` works on any element.

### Where is the progress stored?

In the local storage of the browser, under `klyroo-guides`: the names of the guides, steps and dismissed beacons, a status and a date. It holds nothing about the user. To keep it with the account, see [Keep the progress with the account](guides.md#keep-the-progress-with-the-account).

### Can I write the guides in a database?

Yes. Build a `Guide` from your data and call `StartAsync(guide)`. Such a guide does not open by itself and is not in the checklist, unless you add it to the catalog at startup.

### Does it slow my pages down?

The browser module is loaded once, when the provider becomes interactive and reads the progress. While no guide runs, it does nothing. While one runs, it works only when something moves on the page.
