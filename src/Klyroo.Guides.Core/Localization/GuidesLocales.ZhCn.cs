namespace Klyroo.Guides;

public static partial class GuidesLocales
{
    /// <summary>简体中文 (zh-Hans). Draft.</summary>
    public static GuidesTexts ZhCn { get; } = new()
    {
        StepOf = (p, n) => $"第 {p} 步，共 {n} 步",
        Next = "下一步",
        Back = "上一步",
        Done = "完成",
        Close = "关闭指南",
        Checklist = "快速入门",
        CompletedOf = (d, n) => $"已完成 {d}/{n}",
        Start = "开始",
        Continue = "继续",
        Replay = "再看一次",
        Completed = "已完成",
        Tip = title => $"提示：{title}",
        GotIt = "知道了",
        ShowMe = "查看步骤",
    };
}
