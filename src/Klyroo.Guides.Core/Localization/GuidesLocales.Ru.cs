namespace Klyroo.Guides;

public static partial class GuidesLocales
{
    /// <summary>Русский (ru). Draft.</summary>
    public static GuidesTexts Ru { get; } = new()
    {
        StepOf = (p, n) => $"Шаг {p} из {n}",
        Next = "Далее",
        Back = "Назад",
        Done = "Готово",
        Close = "Закрыть руководство",
        Checklist = "Начало работы",
        CompletedOf = (d, n) => $"Завершено {d} из {n}",
        Start = "Начать",
        Continue = "Продолжить",
        Replay = "Показать снова",
        Completed = "Завершено",
        Tip = title => $"Подсказка: {title}",
        GotIt = "Понятно",
        ShowMe = "Показать, как",
    };
}
