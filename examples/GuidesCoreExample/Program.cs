// Klyroo.Guides.Core without a UI: a guide drawn in the console, and its progress kept in a file from one run of the service to the next.
using Klyroo.Guides;

var isAdmin = false;
var catalog = new GuideCatalog().Add(new Guide("first-invoice")
{
    Title = "Send your first invoice",
    AutoStart = true,
    Steps =
    [
        new("welcome") { Title = "Welcome", Text = "Three steps, one minute." },
        new("taxes") { Title = "Set the tax rates", Target = "tax-rates", SkipWhen = () => !isAdmin },
        new("create") { Title = "Create an invoice", Target = "new-invoice", Route = "invoices", Advance = GuideAdvance.TargetClick },
        new("send") { Title = "Send it", Target = "send-invoice", Advance = GuideAdvance.App },
    ],
});

var path = Path.Combine(Path.GetTempPath(), $"klyroo-guides-{Guid.NewGuid():N}.json");
try
{
    // First visit: the guide starts by itself, and the user stops on the last step.
    var guides = Open();
    await guides.OpenForPageAsync("");
    await guides.NextAsync();
    await guides.NextAsync();

    // Second visit: nothing on the home page, the same step on the page of the invoices.
    guides = Open();
    Console.WriteLine($"Opens on the home page: {await guides.OpenForPageAsync("")}");
    Console.WriteLine($"Opens on the invoices: {await guides.OpenForPageAsync("invoices?page=2")}");

    // The app says that the invoice was sent.
    await guides.CompleteStepAsync("first-invoice", "send");
    Console.WriteLine($"Status: {guides.StatusOf(catalog.All[0])}");
}
finally
{
    File.Delete(path);
}

GuideService Open()
{
    var guides = new GuideService(catalog, new FileStore(path));
    guides.Occurred += e =>
    {
        if (e.Kind == GuideEventKind.StepShown) Console.WriteLine($"[{guides.Position}/{guides.Count}] {e.Step!.Title}");
    };
    return guides;
}

/// <summary>A store is three methods. Here a JSON file for one user; in an app, a table with the user and the guide as its key.</summary>
internal sealed class FileStore(string path) : IGuideProgressStore
{
    public async Task<IReadOnlyList<GuideProgress>> LoadAsync(CancellationToken cancellationToken = default) =>
        File.Exists(path) ? GuideProgress.Deserialize(await File.ReadAllTextAsync(path, cancellationToken)) : [];

    public async Task SaveAsync(GuideProgress progress, CancellationToken cancellationToken = default)
    {
        var others = (await LoadAsync(cancellationToken)).Where(p => p.GuideId != progress.GuideId);
        await File.WriteAllTextAsync(path, GuideProgress.Serialize([.. others, progress]), cancellationToken);
    }

    public async Task RemoveAsync(string guideId, CancellationToken cancellationToken = default)
    {
        var others = (await LoadAsync(cancellationToken)).Where(p => p.GuideId != guideId);
        await File.WriteAllTextAsync(path, GuideProgress.Serialize([.. others]), cancellationToken);
    }
}
