namespace Klyroo.Guides;

public static partial class GuidesLocales
{
    /// <summary>Nederlands (nl). Draft.</summary>
    public static GuidesTexts Nl { get; } = new()
    {
        StepOf = (p, n) => $"Stap {p} van {n}",
        Next = "Volgende",
        Back = "Vorige",
        Done = "Klaar",
        Close = "Uitleg sluiten",
        Checklist = "Aan de slag",
        CompletedOf = (d, n) => $"{d} van {n} voltooid",
        Start = "Starten",
        Continue = "Doorgaan",
        Replay = "Opnieuw bekijken",
        Completed = "Voltooid",
        Tip = title => $"Tip: {title}",
        GotIt = "Begrepen",
        ShowMe = "Laat zien hoe",
    };
}
