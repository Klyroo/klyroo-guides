namespace Klyroo.Guides;

public static partial class GuidesLocales
{
    /// <summary>العربية (ar). Draft.</summary>
    public static GuidesTexts Ar { get; } = new()
    {
        StepOf = (p, n) => $"الخطوة {p} من {n}",
        Next = "التالي",
        Back = "السابق",
        Done = "تم",
        Close = "إغلاق الدليل",
        Checklist = "البدء",
        CompletedOf = (d, n) => $"اكتمل {d} من {n}",
        Start = "ابدأ",
        Continue = "متابعة",
        Replay = "عرض مرة أخرى",
        Completed = "مكتمل",
        Tip = title => $"تلميح: {title}",
        GotIt = "فهمت",
        ShowMe = "أرني كيف",
    };
}
