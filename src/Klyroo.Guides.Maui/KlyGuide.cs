using Klyroo.Guides.Maui.Internal;

namespace Klyroo.Guides.Maui;

/// <summary>Names the views that the guides and the beacons point at.</summary>
/// <example>
/// <code>
/// &lt;kly:KlyButton Text="New invoice" guides:KlyGuide.Target="new-invoice" /&gt;
/// </code>
/// </example>
public static class KlyGuide
{
    /// <summary>Identifies the attached property <c>Target</c>: the name of a view, which a <see cref="GuideStep.Target"/> or a <see cref="GuideBeacon.Target"/> points at.</summary>
    public static readonly BindableProperty TargetProperty = BindableProperty.CreateAttached("Target", typeof(string), typeof(KlyGuide), null,
        propertyChanged: (view, before, after) => GuideTargets.Rename(view as View, (string?)before, (string?)after));

    /// <summary>The name of a view, or <see langword="null"/>.</summary>
    /// <param name="view">The view.</param>
    public static string? GetTarget(BindableObject view)
    {
        ArgumentNullException.ThrowIfNull(view);
        return (string?)view.GetValue(TargetProperty);
    }

    /// <summary>Names a view. Two views can have the same name: the first one that is visible on the page counts.</summary>
    /// <param name="view">The view.</param>
    /// <param name="value">The name, or <see langword="null"/> to take it back.</param>
    public static void SetTarget(BindableObject view, string? value)
    {
        ArgumentNullException.ThrowIfNull(view);
        view.SetValue(TargetProperty, value);
    }
}
