using Bunit;
using Klyroo.UI;
using Microsoft.AspNetCore.Components;
using Microsoft.Extensions.DependencyInjection;
using Xunit;

namespace Klyroo.Guides.Tests;

public sealed class ChecklistTests : BunitContext
{
    private readonly InMemoryGuideProgressStore _store = new(
        new GuideProgress("done", 1, GuideStatus.Completed, null, DateTimeOffset.UnixEpoch),
        new GuideProgress("half", 1, GuideStatus.InProgress, "b", DateTimeOffset.UnixEpoch));

    public ChecklistTests()
    {
        JSInterop.Mode = JSRuntimeMode.Loose;
        Services.AddSingleton<IGuideProgressStore>(_store);
        Services.AddKlyrooGuides(g => g.Add(Of("done")).Add(Of("half")).Add(Of("new")).Add(Of("admin") with { AvailableWhen = () => false }));
        SetRendererInfo(new RendererInfo("Server", true));
    }

    private static Guide Of(string id) => new(id) { Title = $"Guide {id}", Description = "Why", Steps = [new("a") { Title = "A" }, new("b") { Title = "B" }] };

    private GuideService Guides => Services.GetRequiredService<GuideService>();

    [Fact]
    public void It_lists_the_available_guides_with_their_status()
    {
        var list = Render<KlyGuideChecklist>();
        Assert.Equal(["completed", "in-progress", "not-started"], list.FindAll("[data-slot=guide-checklist-item]").Select(i => i.GetAttribute("data-status")));
        Assert.Equal(["Show again", "Continue", "Start"], list.FindAll("[data-slot=guide-checklist-start]").Select(b => b.TextContent.Trim()));
        Assert.Equal("Start: Guide new", list.FindAll("[data-slot=guide-checklist-start]")[2].GetAttribute("aria-label"));
        Assert.Equal("1 of 3 completed", list.Find("[data-slot=guide-checklist-progress]").TextContent);
        Assert.Equal("1", list.Find("[role=progressbar]").GetAttribute("aria-valuenow"));
        Assert.Equal("Getting started", list.Find("[data-slot=guide-checklist-title]").TextContent);
    }

    [Fact]
    public async Task Its_buttons_start_continue_and_show_again()
    {
        var list = Render<KlyGuideChecklist>();
        list.FindAll("[data-slot=guide-checklist-start]")[1].Click();
        Assert.Equal(("half", "b"), (Guides.Current!.Id, Guides.Step!.Id));
        list.FindAll("[data-slot=guide-checklist-start]")[0].Click();
        Assert.Equal(("done", "a"), (Guides.Current!.Id, Guides.Step!.Id));
        await list.InvokeAsync(Guides.NextAsync);
        await list.InvokeAsync(Guides.NextAsync);
        Assert.Equal("completed", list.FindAll("[data-slot=guide-checklist-item]")[0].GetAttribute("data-status"));
    }

    [Fact]
    public void It_lists_the_guides_it_is_given_in_their_order()
    {
        var list = Render<KlyGuideChecklist>(p => p.Add(x => x.GuideIds, ["new", "admin", "unknown", "done"]).Add(x => x.Title, "Set up"));
        Assert.Equal(["not-started", "completed"], list.FindAll("[data-slot=guide-checklist-item]").Select(i => i.GetAttribute("data-status")));
        Assert.Equal("Set up", list.Find("h2").TextContent);
    }

    [Fact]
    public async Task It_hides_once_everything_is_completed()
    {
        var list = Render<KlyGuideChecklist>(p => p.Add(x => x.GuideIds, ["done", "new"]).Add(x => x.HideWhenCompleted, true));
        Assert.NotEmpty(list.FindAll("section"));
        await list.InvokeAsync(() => Guides.StartAsync("new"));
        await list.InvokeAsync(Guides.NextAsync);
        await list.InvokeAsync(Guides.NextAsync);
        Assert.Empty(list.FindAll("section"));
    }

    [Fact]
    public void It_speaks_the_language_of_the_page()
    {
        var list = Render<CascadingValue<KlyLocale>>(p => p.Add(x => x.Value, KlyLocales.Fr).AddChildContent<KlyGuideChecklist>());
        Assert.Equal("Premiers pas", list.Find("h2").TextContent);
        Assert.Equal("1 terminé sur 3", list.Find("[data-slot=guide-checklist-progress]").TextContent);
    }
}
