namespace Klyroo.Guides;

public static partial class GuidesLocales
{
    /// <summary>Français (fr). Draft.</summary>
    public static GuidesTexts Fr { get; } = new()
    {
        StepOf = (p, n) => $"Étape {p} sur {n}",
        Next = "Suivant",
        Back = "Retour",
        Done = "Terminer",
        Close = "Fermer le guide",
        Checklist = "Premiers pas",
        CompletedOf = (d, n) => d <= 1 ? $"{d} terminé sur {n}" : $"{d} terminés sur {n}",
        Start = "Commencer",
        Continue = "Continuer",
        Replay = "Revoir",
        Completed = "Terminé",
        Tip = title => $"Astuce : {title}",
        GotIt = "Compris",
        ShowMe = "Montrez-moi",
    };
}
