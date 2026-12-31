namespace Klyroo.Guides;

/// <summary>What the hooks of a step receive (<see cref="GuideStep.OnBeforeShowAsync"/> and <see cref="GuideStep.OnAfterLeaveAsync"/>).</summary>
public sealed class GuideStepContext
{
    internal GuideStepContext(GuideService guides, Guide guide, GuideStep step, IServiceProvider? services)
    {
        Guides = guides;
        Guide = guide;
        Step = step;
        Services = services;
    }

    /// <summary>The service that runs the guide of this user.</summary>
    public GuideService Guides { get; }

    /// <summary>The guide.</summary>
    public Guide Guide { get; }

    /// <summary>The step that comes or that was left.</summary>
    public GuideStep Step { get; }

    /// <summary>
    /// The services of this user, when the app registered the guides with <c>AddKlyrooGuides</c>. A guide of the catalog is shared by every user, so its
    /// hooks take what belongs to one user from here. <see langword="null"/> for a <see cref="GuideService"/> created without services.
    /// </summary>
    public IServiceProvider? Services { get; }
}
