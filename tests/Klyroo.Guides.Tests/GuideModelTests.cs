using Xunit;

namespace Klyroo.Guides.Tests;

public sealed class GuideModelTests
{
    private static Guide With(params GuideStep[] steps) => new("tour") { Title = "Tour", Steps = steps };

    [Fact]
    public void A_catalog_refuses_a_guide_that_cannot_work()
    {
        var catalog = new GuideCatalog();
        Assert.Contains("no steps", Assert.Throws<ArgumentException>(() => catalog.Add(With())).Message);
        Assert.Contains("two steps named 'a'", Assert.Throws<ArgumentException>(() => catalog.Add(With(new("a") { Title = "A" }, new("a") { Title = "B" }))).Message);
        Assert.Contains("no Target", Assert.Throws<ArgumentException>(() => catalog.Add(With(new GuideStep("a") { Title = "A", Advance = GuideAdvance.TargetClick }))).Message);
        Assert.Contains("empty Target", Assert.Throws<ArgumentException>(() => catalog.Add(With(new GuideStep("a") { Title = "A", Target = " " }))).Message);
        catalog.Add(With(new GuideStep("a") { Title = "A" }));
        Assert.Contains("already added", Assert.Throws<ArgumentException>(() => catalog.Add(With(new GuideStep("a") { Title = "A" }))).Message);
        Assert.Contains("leads to 'nowhere'", Assert.Throws<ArgumentException>(() => catalog.Add(With(new GuideStep("a") { Title = "A", NextStepId = "nowhere" }))).Message);
        Assert.Contains("leads to 'nowhere'", Assert.Throws<ArgumentException>(() => catalog.Add(With(new GuideStep("a") { Title = "A", Choices = [new("x") { Label = "X", NextStepId = "nowhere" }] }))).Message);
        Assert.Contains("two choices named 'x'", Assert.Throws<ArgumentException>(() => catalog.Add(With(new GuideStep("a") { Title = "A", Choices = [new("x") { Label = "X" }, new("x") { Label = "Y" }] }))).Message);
        Assert.Contains("leave Advance out", Assert.Throws<ArgumentException>(() => catalog.Add(With(new GuideStep("a") { Title = "A", Advance = GuideAdvance.App, Choices = [new("x") { Label = "X" }] }))).Message);
        Assert.Contains("go round", Assert.Throws<ArgumentException>(() => catalog.Add(With(new("a") { Title = "A" }, new("b") { Title = "B", NextStepId = "a" }))).Message);
        Assert.Throws<ArgumentException>(() => new GuideChoice(" ") { Label = "x" });
        Assert.Throws<ArgumentException>(() => new Guide(" ") { Title = "x", Steps = [] });
        Assert.Throws<ArgumentException>(() => new GuideStep("") { Title = "x" });
    }

    [Fact]
    public void A_text_given_as_a_function_is_read_each_time()
    {
        var language = "Hello";
        GuideText text = new(() => language);
        Assert.Equal("Hello", text.Value);
        language = "Bonjour";
        Assert.Equal("Bonjour", text.ToString());
        Assert.True(default(GuideText).IsEmpty);
        Assert.Equal<GuideText>("a", "a");
        Assert.True((GuideText)"a" != (GuideText)"b");
    }

    [Fact]
    public void Progress_survives_a_round_trip_through_json()
    {
        GuideProgress[] progress =
        [
            new("a", 2, GuideStatus.InProgress, "second", new DateTimeOffset(2026, 12, 30, 10, 0, 0, TimeSpan.Zero)),
            new("b", 1, GuideStatus.Completed, null, DateTimeOffset.UnixEpoch),
            new("c", 1, GuideStatus.InProgress, "third", DateTimeOffset.UnixEpoch) { Visited = ["first", "second"] },
        ];
        var json = GuideProgress.Serialize(progress);
        Assert.Contains("\"visited\":[\"first\",\"second\"]", json);
        Assert.Single(json.Split("visited").Skip(1));
        Assert.NotEqual(progress[2], progress[2] with { Visited = ["first"] });
        Assert.Contains("\"guideId\":\"a\"", json);
        Assert.Contains("\"status\":\"InProgress\"", json);
        Assert.Equal(progress, GuideProgress.Deserialize(json));
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("{")]
    [InlineData("null")]
    [InlineData("{\"a\":1}")]
    [InlineData("[null, {\"version\":1}]")]
    [InlineData("[{\"guideId\":\"a\",\"status\":\"Nope\"}]")]
    public void Text_that_is_not_progress_reads_as_none(string? json) => Assert.Empty(GuideProgress.Deserialize(json));
}
