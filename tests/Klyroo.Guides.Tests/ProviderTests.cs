using Bunit;
using Klyroo.Guides.Internal;
using Klyroo.UI;
using Microsoft.AspNetCore.Components;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.JSInterop;
using Xunit;

namespace Klyroo.Guides.Tests;

public sealed class ProviderTests : BunitContext
{
    private readonly BunitJSModuleInterop _module;
    private readonly InMemoryGuideProgressStore _store = new();

    public ProviderTests()
    {
        Services.AddSingleton<IGuideProgressStore>(_store);
        Services.AddKlyrooGuides(g => g
            .Add(new Guide("invoice")
            {
                Title = "Invoice",
                Steps =
                [
                    new("welcome") { Title = "Welcome", Text = "Hello" },
                    new("create") { Title = "Create", Target = "new", Route = "invoices", Placement = GuidePlacement.End, Advance = GuideAdvance.TargetClick },
                    new("save") { Title = "Save", Target = "save", Advance = GuideAdvance.App },
                    new("end") { Title = "The end", Target = "list", Interactive = true },
                ],
            })
            .Add(new Guide("reports") { Title = "Reports", AutoStart = true, Steps = [new("one") { Title = "Reports", Target = "report", Route = "reports" }] }));
        SetRendererInfo(new RendererInfo("Server", true));
        _module = JSInterop.SetupModule(GuideScript.ModulePath);
        _module.Mode = JSRuntimeMode.Loose;
    }

    private GuideService Guides => Services.GetRequiredService<GuideService>();
    private NavigationManager Navigation => Services.GetRequiredService<NavigationManager>();

    private async Task<IRenderedComponent<KlyGuideProvider>> StartAsync(string guide = "invoice", Action<ComponentParameterCollectionBuilder<KlyGuideProvider>>? parameters = null)
    {
        var provider = Render(parameters ?? (_ => { }));
        await provider.InvokeAsync(() => Guides.StartAsync(guide));
        return provider;
    }

    private JSRuntimeInvocation LastShown => _module.Invocations.Last(i => i.Identifier == "show");
    private Dictionary<string, object?> LastStep => (Dictionary<string, object?>)LastShown.Arguments[2]!;
    private GuideScript Script => ((DotNetObjectReference<GuideScript>)LastShown.Arguments[1]!).Value;

    [Fact]
    public async Task Nothing_is_rendered_until_a_guide_runs_and_after_it_ends()
    {
        var provider = Render<KlyGuideProvider>();
        Assert.Equal("", provider.Markup.Trim());
        await provider.InvokeAsync(() => Guides.StartAsync("invoice"));
        Assert.Equal("Welcome", provider.Find("[data-slot=guide-title]").TextContent);
        Assert.Equal("Hello", provider.Find("[data-slot=guide-text]").TextContent);
        provider.Find("[data-slot=guide-close]").Click();
        Assert.Equal("", provider.Markup.Trim());
        Assert.Single(_module.Invocations, i => i.Identifier == "hide");
        Assert.Equal(GuideStatus.Dismissed, Guides.ProgressOf("invoice")!.Status);
    }

    [Fact]
    public async Task The_card_is_a_named_dialog_that_is_modal_only_when_the_page_cannot_be_used()
    {
        var provider = await StartAsync();
        var card = provider.Find("[role=dialog]");
        Assert.Equal("true", card.GetAttribute("aria-modal"));
        Assert.Equal("Welcome", provider.Find($"#{card.GetAttribute("aria-labelledby")}").TextContent);
        Assert.Contains("Hello", provider.Find($"#{card.GetAttribute("aria-describedby")}").TextContent);
        Assert.Equal("Close the guide", provider.Find("[data-slot=guide-close]").GetAttribute("aria-label"));

        provider.Find("[data-slot=guide-next]").Click();
        Assert.Equal("false", provider.Find("[role=dialog]").GetAttribute("aria-modal"));
        Assert.DoesNotContain("pointer-events-auto", provider.Find("[data-slot=guide-blocker]").ClassList);
    }

    [Fact]
    public async Task A_step_goes_to_its_page_and_tells_the_script_what_to_look_for()
    {
        var provider = await StartAsync();
        Assert.Null(LastStep["target"]);
        provider.Find("[data-slot=guide-next]").Click();
        Assert.Equal("http://localhost/invoices", Navigation.Uri);
        Assert.Equal(("create", "new", "end", true, true), (LastStep["id"], LastStep["target"], LastStep["placement"], LastStep["usable"], LastStep["advanceOnClick"]));
        Assert.Equal(5000d, LastStep["timeout"]);
        // Stored before the page changes: a page that loads again continues here.
        Assert.Equal("create", Assert.Single(await _store.LoadAsync(Xunit.TestContext.Current.CancellationToken)).StepId);
        Assert.Empty(provider.FindAll("[data-slot=guide-next]"));
    }

    [Fact]
    public async Task A_click_on_the_target_and_the_app_move_the_guide_to_the_end()
    {
        var provider = await StartAsync();
        provider.Find("[data-slot=guide-next]").Click();
        await Script.TargetClicked("welcome");
        Assert.Equal("create", Guides.Step!.Id);
        await Script.TargetClicked("create");
        Assert.Equal("save", Guides.Step!.Id);
        // A click ends only the step that waits for one.
        await Script.TargetClicked("save");
        Assert.Equal("save", Guides.Step!.Id);
        await provider.InvokeAsync(() => Guides.CompleteStepAsync("invoice", "save"));
        Assert.Equal("Done", provider.Find("[data-slot=guide-next]").TextContent.Trim());
        Assert.Equal("Step 4 of 4", provider.Find("[data-slot=guide-progress]").TextContent);
        provider.Find("[data-slot=guide-next]").Click();
        Assert.Equal(GuideStatus.Completed, Guides.ProgressOf("invoice")!.Status);
    }

    [Fact]
    public async Task Leaving_the_page_pauses_the_guide_and_coming_back_continues_it()
    {
        Navigation.NavigateTo("reports");
        var provider = Render<KlyGuideProvider>();
        Assert.Equal("reports", Guides.Current!.Id);
        // The state of a list in the address is not another page.
        await provider.InvokeAsync(() => Navigation.NavigateTo("reports?sort=date"));
        Assert.NotNull(Guides.Current);
        await provider.InvokeAsync(() => Navigation.NavigateTo("customers"));
        Assert.Null(Guides.Current);
        Assert.Equal(GuideStatus.InProgress, Guides.ProgressOf("reports")!.Status);
        await provider.InvokeAsync(() => Navigation.NavigateTo("reports"));
        Assert.Equal("one", Guides.Step!.Id);
    }

    [Fact]
    public async Task A_target_that_leads_to_another_page_does_not_pause_the_guide_whichever_is_said_first()
    {
        foreach (var clickFirst in new[] { true, false })
        {
            var provider = await StartAsync();
            provider.Find("[data-slot=guide-next]").Click();
            if (clickFirst) await Script.TargetClicked("create");
            await provider.InvokeAsync(() => Navigation.NavigateTo("invoices/new"));
            if (!clickFirst) await Script.TargetClicked("create");
            Assert.Equal("save", Guides.Step!.Id);
            await provider.InvokeAsync(() => Guides.CompleteStepAsync("invoice", "save"));
            await provider.InvokeAsync(() => Navigation.NavigateTo("invoices/42"));
            Assert.Equal("end", Guides.Step!.Id);
            await provider.InvokeAsync(Guides.DismissAsync);
            await provider.InvokeAsync(() => provider.Instance.DisposeAsync().AsTask());
        }
    }

    [Fact]
    public async Task A_missing_target_is_skipped_and_a_lost_one_pauses()
    {
        var provider = await StartAsync();
        provider.Find("[data-slot=guide-next]").Click();
        await Script.TargetMissing("create");
        Assert.Equal("save", Guides.Step!.Id);
        await Script.TargetLost("create");
        Assert.NotNull(Guides.Current);
        await Script.TargetLost("save");
        Assert.Null(Guides.Current);
        Assert.Equal(GuideStatus.InProgress, Guides.ProgressOf("invoice")!.Status);
    }

    [Fact]
    public async Task Escape_closes_the_guide_unless_the_user_has_to_finish_it()
    {
        await StartAsync(parameters: p => p.Add(x => x.Dismissible, false));
        Assert.Equal(false, LastStep["dismissible"]);
        await Script.Escape("welcome");
        Assert.NotNull(Guides.Current);
        await StartAsync();
        await Script.Escape("welcome");
        Assert.Null(Guides.Current);
    }

    [Fact]
    public async Task Content_and_classes_can_be_added_to_the_card()
    {
        var provider = await StartAsync(parameters: p => p
            .Add(x => x.StepContent, step => $"<img alt=\"{step.Id}\">")
            .Add(x => x.Ui, new GuideUi { Card = "w-96" }));
        Assert.Equal("welcome", provider.Find("[data-slot=guide-body] img").GetAttribute("alt"));
        Assert.Contains("w-96", provider.Find("[data-slot=guide-card]").ClassList);
        Assert.DoesNotContain("w-80", provider.Find("[data-slot=guide-card]").ClassList);
    }

    [Fact]
    public async Task A_script_that_cannot_load_pauses_the_guide_instead_of_breaking_the_page()
    {
        _module.SetupVoid("show", _ => true).SetException(new JSException("blocked"));
        await StartAsync();
        Assert.Null(Guides.Current);
    }

    [Fact]
    public async Task A_missing_registration_names_the_call()
    {
        await using var context = new BunitContext();
        context.Services.AddKlyrooUi();
        Assert.Contains("AddKlyrooGuides()", Assert.Throws<InvalidOperationException>(() => context.Render<KlyGuideProvider>()).Message);
        Assert.Contains("AddKlyrooGuides()", Assert.Throws<InvalidOperationException>(() => context.Render<KlyGuideChecklist>()).Message);
    }
}
