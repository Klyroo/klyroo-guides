namespace Klyroo.Guides;

public static partial class GuidesLocales
{
    /// <summary>日本語 (ja). Draft.</summary>
    public static GuidesTexts Ja { get; } = new()
    {
        StepOf = (p, n) => $"ステップ {p}/{n}",
        Next = "次へ",
        Back = "戻る",
        Done = "完了",
        Close = "ガイドを閉じる",
        Checklist = "はじめに",
        CompletedOf = (d, n) => $"{n} 件中 {d} 件完了",
        Start = "開始",
        Continue = "続ける",
        Replay = "もう一度見る",
        Completed = "完了済み",
        Tip = title => $"ヒント: {title}",
        GotIt = "了解",
        ShowMe = "やり方を見る",
    };
}
