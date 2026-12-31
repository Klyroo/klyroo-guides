using System.Runtime.CompilerServices;
using Klyroo.Guides;

// The texts live in Klyroo.Guides.Core, which the Blazor and the MAUI packages share. An assembly compiled when they were here still finds them.
[assembly: TypeForwardedTo(typeof(GuidesTexts))]
[assembly: TypeForwardedTo(typeof(GuidesLocales))]
