namespace Klyroo.Guides;

public static partial class GuidesLocales
{
    /// <summary>Español (es). Draft.</summary>
    public static GuidesTexts Es { get; } = new()
    {
        StepOf = (p, n) => $"Paso {p} de {n}",
        Next = "Siguiente",
        Back = "Atrás",
        Done = "Listo",
        Close = "Cerrar la guía",
        Checklist = "Primeros pasos",
        CompletedOf = (d, n) => $"{d} de {n} completadas",
        Start = "Empezar",
        Continue = "Continuar",
        Replay = "Ver de nuevo",
        Completed = "Completada",
        Tip = title => $"Consejo: {title}",
        GotIt = "Entendido",
        ShowMe = "Mostrar cómo",
    };
}
