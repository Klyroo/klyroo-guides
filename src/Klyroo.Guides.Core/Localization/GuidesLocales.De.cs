namespace Klyroo.Guides;

public static partial class GuidesLocales
{
    /// <summary>Deutsch (de). Draft.</summary>
    public static GuidesTexts De { get; } = new()
    {
        StepOf = (p, n) => $"Schritt {p} von {n}",
        Next = "Weiter",
        Back = "Zurück",
        Done = "Fertig",
        Close = "Anleitung schließen",
        Checklist = "Erste Schritte",
        CompletedOf = (d, n) => $"{d} von {n} abgeschlossen",
        Start = "Starten",
        Continue = "Fortsetzen",
        Replay = "Erneut ansehen",
        Completed = "Abgeschlossen",
        Tip = title => $"Tipp: {title}",
        GotIt = "Verstanden",
        ShowMe = "So geht’s",
    };
}
