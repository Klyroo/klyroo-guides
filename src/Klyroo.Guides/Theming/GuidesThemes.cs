using Klyroo.UI.Theming;

namespace Klyroo.Guides.Theming;

/// <summary>Default themes of Klyroo.Guides. Every class is a literal, so the class extractor and Tailwind see it.</summary>
internal static class GuidesThemes
{
    public static ComponentTheme Guide() =>
        new ComponentTheme("guide", "root", "mask", "highlight", "card", "header", "progress", "close", "title", "text", "body", "choices", "footer")
            // A manual popover over the whole page: it is in the top layer, and lets the pointer through everywhere but on its own parts.
            .Slot("root", "pointer-events-none fixed inset-0 m-0 h-full max-h-none w-full max-w-none overflow-hidden border-0 bg-transparent p-0")
            .Slot("mask", "pointer-events-auto absolute inset-0 bg-black/50")
            .Slot("highlight", "absolute rounded-lg ring-2 ring-(--klyroo-primary)")
            // The script gives the card its place, then its data-side: until then it would be seen in a corner of the page.
            .Slot("card", "pointer-events-auto invisible absolute flex max-h-[calc(100dvh-1rem)] w-80 max-w-[calc(100vw-1rem)] flex-col gap-2 overflow-y-auto rounded-(--klyroo-radius) border border-(--klyroo-border) bg-(--klyroo-bg-overlay) p-4 text-sm text-(--klyroo-text) shadow-lg outline-none data-[side]:visible")
            .Slot("header", "flex min-h-6 items-center justify-between gap-2")
            .Slot("progress", "text-xs text-(--klyroo-text-muted)")
            .Slot("close", "-me-1.5 ms-auto")
            .Slot("title", "m-0 text-base font-semibold [overflow-wrap:anywhere] text-(--klyroo-text-highlighted)")
            .Slot("text", "m-0 whitespace-pre-line [overflow-wrap:anywhere]")
            .Slot("body", "min-w-0")
            .Slot("choices", "mt-1 flex flex-col gap-2")
            .Slot("footer", "mt-2 flex items-center justify-end gap-2");

    public static ComponentTheme Checklist() =>
        new ComponentTheme("guideChecklist", "root", "header", "title", "progress", "meter", "list", "item", "status", "statusIcon", "body", "name", "description")
            .Slot("root", "flex w-full min-w-0 flex-col gap-3 rounded-(--klyroo-radius) border border-(--klyroo-border) bg-(--klyroo-bg) p-4 text-sm text-(--klyroo-text)")
            .Slot("header", "flex flex-wrap items-baseline justify-between gap-2")
            .Slot("title", "m-0 text-base font-semibold text-(--klyroo-text-highlighted)")
            .Slot("progress", "text-xs text-(--klyroo-text-muted)")
            .Slot("meter", "w-full")
            .Slot("list", "m-0 flex list-none flex-col divide-y divide-(--klyroo-border) p-0")
            .Slot("item", "flex items-center gap-3 py-3 last:pb-0")
            .Slot("status", "inline-flex size-6 shrink-0 items-center justify-center rounded-full border border-(--klyroo-border-accented) text-(--klyroo-success-contrast) data-[status=completed]:border-transparent data-[status=completed]:bg-(--klyroo-success)")
            .Slot("statusIcon", "size-3.5")
            .Slot("body", "flex min-w-0 flex-1 flex-col")
            .Slot("name", "font-medium [overflow-wrap:anywhere] text-(--klyroo-text-highlighted)")
            .Slot("description", "text-xs [overflow-wrap:anywhere] text-(--klyroo-text-muted)");

    public static ComponentTheme Beacon() =>
        new ComponentTheme("guideBeacon", "root", "beacon", "pulse", "dot", "card", "title", "text", "footer")
            // Like the guide, a manual popover that lets the pointer through. The script gives each part its place, then data-shown.
            .Slot("root", "pointer-events-none fixed inset-0 m-0 h-full max-h-none w-full max-w-none overflow-hidden border-0 bg-transparent p-0")
            // 24 px for a finger, around a smaller dot.
            .Slot("beacon", "pointer-events-auto invisible absolute flex size-6 -translate-1/2 cursor-pointer items-center justify-center rounded-full border-0 bg-transparent p-0 outline-none focus-visible:ring-2 focus-visible:ring-(--klyroo-primary) data-shown:visible")
            .Slot("pulse", "absolute size-3 animate-ping rounded-full bg-(--klyroo-primary) opacity-75 motion-reduce:hidden")
            .Slot("dot", "relative size-3 rounded-full bg-(--klyroo-primary) ring-2 ring-(--klyroo-bg)")
            .Slot("card", "pointer-events-auto invisible absolute flex max-h-[calc(100dvh-1rem)] w-72 max-w-[calc(100vw-1rem)] flex-col gap-2 overflow-y-auto rounded-(--klyroo-radius) border border-(--klyroo-border) bg-(--klyroo-bg-overlay) p-4 text-sm text-(--klyroo-text) shadow-lg outline-none data-shown:visible")
            .Slot("title", "m-0 text-sm font-semibold [overflow-wrap:anywhere] text-(--klyroo-text-highlighted)")
            .Slot("text", "m-0 whitespace-pre-line [overflow-wrap:anywhere]")
            .Slot("footer", "mt-1 flex flex-wrap items-center justify-end gap-2");
}
