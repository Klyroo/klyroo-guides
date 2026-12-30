# Klyroo.Guides.Core

The UI-free half of [Klyroo.Guides](https://github.com/klyroo/klyroo-guides): guides and steps as typed records, the service that runs them, and the contract of the store that keeps the progress of a user. It has no dependencies, targets .NET 10 and .NET 11, and is marked `IsAotCompatible` and `IsTrimmable`. For the Blazor components, install `Klyroo.Guides`, which includes this package.

## Install

```bash
dotnet add package Klyroo.Guides.Core --prerelease
```

## Use

```csharp
using Klyroo.Guides;

var catalog = new GuideCatalog().Add(new Guide("first-invoice")
{
    Title = "Send your first invoice",
    Steps = [new("create") { Title = "Create an invoice" }, new("send") { Title = "Send it" }],
});

var guides = new GuideService(catalog, new InMemoryGuideProgressStore());
guides.Changed += () => Console.WriteLine(guides.Step is { } step ? $"{guides.Position}/{guides.Count} {step.Title}" : "The end");

await guides.StartAsync("first-invoice");   // 1/2 Create an invoice
await guides.NextAsync();                   // 2/2 Send it
await guides.NextAsync();                   // The end
```

## Documentation

See the [repository README](https://github.com/klyroo/klyroo-guides#readme) and its [guides](https://github.com/klyroo/klyroo-guides/blob/main/docs/guides.md).
