namespace Klyroo.Guides.Internal;

internal static class GuidesServices
{
    /// <summary>The guides of the current user, or an error that names the missing registration.</summary>
    public static GuideService Require(IServiceProvider services) => services.GetService(typeof(GuideService)) as GuideService ?? throw new InvalidOperationException(
        "Klyroo.Guides is not registered. Add builder.Services.AddKlyrooGuides() to Program.cs (using Klyroo.Guides). An app with a WebAssembly or Auto render mode needs it in the Program.cs "
        + "of the server project and in the one of the .Client project.");
}
