namespace Klyroo.Guides.Maui.Internal;

/// <summary>Where the parts of a guide go. The same rules as the browser module of Klyroo.Guides.</summary>
internal static class GuideGeometry
{
    public const double Margin = 8;
    public const double Gap = 12;
    public const double Padding = 6;
    public const double Radius = 8;

    private enum Side { Top, Bottom, Left, Right }

    /// <summary>The area of a target, a little larger than the view.</summary>
    public static Rect HoleOf(Rect target) => target.Inflate(Padding, Padding);

    /// <summary>
    /// The corner of a card beside a target. Tries the preferred side, the opposite one, then the two others, and keeps the side with the most room when the
    /// card fits nowhere. The card always stays inside the area. Without a target it is in the middle.
    /// </summary>
    public static Point Place(Rect? target, Size card, Rect area, GuidePlacement placement, bool rtl)
    {
        if (target is not { } hole) return new Point(Math.Round(area.Center.X - card.Width / 2), Math.Round(area.Center.Y - card.Height / 2));
        var preferred = placement switch
        {
            GuidePlacement.Top => Side.Top,
            GuidePlacement.Start => rtl ? Side.Right : Side.Left,
            GuidePlacement.End => rtl ? Side.Left : Side.Right,
            _ => Side.Bottom,
        };
        double Room(Side side) => side switch
        {
            Side.Top => hole.Top - area.Top - card.Height,
            Side.Bottom => area.Bottom - hole.Bottom - card.Height,
            Side.Left => hole.Left - area.Left - card.Width,
            _ => area.Right - hole.Right - card.Width,
        } - Gap - Margin;

        Side[] sides = preferred switch
        {
            Side.Top => [Side.Top, Side.Bottom, Side.Right, Side.Left],
            Side.Bottom => [Side.Bottom, Side.Top, Side.Right, Side.Left],
            Side.Left => [Side.Left, Side.Right, Side.Bottom, Side.Top],
            _ => [Side.Right, Side.Left, Side.Bottom, Side.Top],
        };
        var side = Array.Find(sides, s => Room(s) >= 0) is var fits && Room(fits) >= 0 ? fits : sides.MaxBy(Room);
        var (x, y) = side switch
        {
            Side.Top => (hole.Center.X - card.Width / 2, hole.Top - Gap - card.Height),
            Side.Bottom => (hole.Center.X - card.Width / 2, hole.Bottom + Gap),
            Side.Left => (hole.Left - Gap - card.Width, hole.Center.Y - card.Height / 2),
            _ => (hole.Right + Gap, hole.Center.Y - card.Height / 2),
        };
        return new Point(
            Math.Round(Clamp(x, area.Left + Margin, area.Right - card.Width - Margin)),
            Math.Round(Clamp(y, area.Top + Margin, area.Bottom - card.Height - Margin)));
    }

    /// <summary>The four parts of an area around a hole, which take the touches of the page and leave the hole open.</summary>
    public static Rect[] Around(Size area, Rect hole)
    {
        var top = Clamp(hole.Top, 0, area.Height);
        var bottom = Clamp(hole.Bottom, top, area.Height);
        var left = Clamp(hole.Left, 0, area.Width);
        var right = Clamp(hole.Right, left, area.Width);
        return
        [
            new Rect(0, 0, area.Width, top),
            new Rect(0, bottom, area.Width, area.Height - bottom),
            new Rect(0, top, left, bottom - top),
            new Rect(right, top, area.Width - right, bottom - top),
        ];
    }

    private static double Clamp(double value, double min, double max) => Math.Max(min, Math.Min(value, Math.Max(min, max)));
}
