namespace Klyroo.Guides;

public static partial class GuidesLocales
{
    /// <summary>Português do Brasil (pt-BR). Draft.</summary>
    public static GuidesTexts PtBr { get; } = new()
    {
        StepOf = (p, n) => $"Etapa {p} de {n}",
        Next = "Próximo",
        Back = "Voltar",
        Done = "Concluir",
        Close = "Fechar o guia",
        Checklist = "Primeiros passos",
        CompletedOf = (d, n) => $"{d} de {n} concluídos",
        Start = "Começar",
        Continue = "Continuar",
        Replay = "Ver de novo",
        Completed = "Concluído",
        Tip = title => $"Dica: {title}",
        GotIt = "Entendi",
        ShowMe = "Mostrar como",
    };
}
