namespace Klyroo.Guides;

public static partial class GuidesLocales
{
    /// <summary>Italiano (it). Draft.</summary>
    public static GuidesTexts It { get; } = new()
    {
        StepOf = (p, n) => $"Passaggio {p} di {n}",
        Next = "Avanti",
        Back = "Indietro",
        Done = "Fine",
        Close = "Chiudi la guida",
        Checklist = "Primi passi",
        CompletedOf = (d, n) => $"{d} di {n} completate",
        Start = "Inizia",
        Continue = "Continua",
        Replay = "Rivedi",
        Completed = "Completata",
        Tip = title => $"Suggerimento: {title}",
        GotIt = "Ho capito",
        ShowMe = "Mostrami come",
    };
}
