# Getting started

This tutorial adds a guide to a Blazor app: it welcomes the user on the home page, points at a button, goes to a second page and waits there until the user has clicked. Then it adds a checklist. It takes about ten minutes.

You need a Blazor Web App on .NET 10 or .NET 11 with [Klyroo.UI set up](https://github.com/klyroo/klyroo-ui#installation): its two stylesheets in `<head>` and `<KlyApp>` around the body of the layout.

## 1. Install the package

```bash
dotnet add package Klyroo.Guides --prerelease
```

It brings `Klyroo.Guides.Core` and `Klyroo.UI` with it. Add its stylesheet to `App.razor`, after the two of Klyroo.UI:

```razor
<link rel="stylesheet" href="@Assets["_content/Klyroo.Guides/klyroo-guides.css"]" />
```

And its namespace to `Components/_Imports.razor`:

```razor
@using Klyroo.UI
@using Klyroo.Guides
```

## 2. Write a guide

In `Program.cs`:

```csharp
using Klyroo.Guides;

builder.Services.AddKlyrooGuides(g => g.Add(new Guide("first-invoice")
{
    Title = "Send your first invoice",
    Description = "From the menu to the customer",
    AutoStart = true,
    Steps =
    [
        new("welcome")
        {
            Title = "Welcome",
            Text = "Let's send an invoice together. It takes one minute.",
            Route = "",
        },
        new("open")
        {
            Title = "Your invoices are here",
            Text = "This page lists what you sent and what is still to be paid.",
            Target = "invoices-link",
        },
        new("create")
        {
            Title = "Create an invoice",
            Text = "Click the button to go on.",
            Target = "new-invoice",
            Route = "invoices",
            Advance = GuideAdvance.TargetClick,
        },
        new("end")
        {
            Title = "That's it",
            Text = "Fill in the customer, and send. You can see this guide again from the home page.",
        },
    ],
}));
```

- `welcome` has no `Target`, so its card is in the middle of the page. Its `Route` is the home page: with `AutoStart`, the guide opens by itself there, once per user.
- `open` points at the element whose `data-guide` is `invoices-link`.
- `create` is on another page. The guide goes to it before it shows the step, and moves on when the user clicks the button.

In an app with WebAssembly or Auto pages, the `.Client` project needs the same call: put it in a method that both `Program.cs` files use.

## 3. Name the targets

A step finds its element by the `data-guide` attribute. It works on plain HTML and on Klyroo components, which pass it on to their element. In `Components/Pages/Home.razor`:

```razor
@page "/"
@rendermode InteractiveServer

<KlyGuideChecklist />

<a href="invoices" data-guide="invoices-link">Invoices</a>
```

In `Components/Pages/Invoices.razor`:

```razor
@page "/invoices"
@rendermode InteractiveServer

<KlyButton Label="New invoice" data-guide="new-invoice" OnClick="@(() => _created = true)" />

@if (_created)
{
    <p>A new invoice.</p>
}

@code {
    private bool _created;
}
```

`KlyGuideChecklist` lists the guides of the app with what the user has done.

## 4. Mount the provider

Add the provider once, at the end of `Components/Layout/MainLayout.razor`:

```razor
<KlyGuideProvider @rendermode="InteractiveServer" />
```

Give it the render mode of your pages. In the default Blazor Web App the layout is static even when the page is interactive, and a provider without a render mode would show nothing. When the whole app is interactive (`<Routes @rendermode="InteractiveServer" />` in `App.razor`), write `<KlyGuideProvider />`.

## 5. Run it

Open the home page. The page goes dark and the welcome card comes, with the focus in it. Press Next: the link is lit. Press Next again: the app goes to the invoices, and the card waits for a click on the button. Reload the page there if you like, the guide continues at the same step.

At the end, go back to the home page: the checklist says "1 of 1 completed", and its button shows the guide again.

If a step does not come, look at the log of the app: in Development it names the element that was not found. The [FAQ](faq.md#troubleshooting) has the rest.

## Next steps

- A program to run from a clone of the repository, `dotnet run --project examples/GuidesCoreExample`: [`GuidesCoreExample`](https://github.com/Klyroo/klyroo-guides/tree/main/examples/GuidesCoreExample) runs a guide in the console and keeps its progress in a file.
- [Guides](guides.md) for steps that wait for a saved record, conditions, a store in your database and tests.
- [Concepts](concepts.md) for what pauses a guide and what ends it.
- [Platforms](platforms.md) for render modes, .NET MAUI and the known limitations.
