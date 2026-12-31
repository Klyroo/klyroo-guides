namespace Klyroo.Guides;

public static partial class GuidesLocales
{
    /// <summary>Português (pt). Draft.</summary>
    public static GuidesTexts Pt { get; } = new()
    {
        StepOf = (p, n) => $"Passo {p} de {n}",
        Next = "Seguinte",
        Back = "Anterior",
        Done = "Concluir",
        Close = "Fechar o guia",
        Checklist = "Primeiros passos",
        CompletedOf = (d, n) => $"{d} de {n} concluídos",
        Start = "Começar",
        Continue = "Continuar",
        Replay = "Ver novamente",
        Completed = "Concluído",
        Tip = title => $"Dica: {title}",
        GotIt = "Percebi",
        ShowMe = "Mostrar como",
    };
}
