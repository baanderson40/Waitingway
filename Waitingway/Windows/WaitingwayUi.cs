using System.Numerics;
using Dalamud.Bindings.ImGui;
using Dalamud.Interface;
using Dalamud.Interface.Utility;

namespace Waitingway.Windows;

/// <summary>Shared Waitingway widgets: cards, switches, segmented controls, table headers and tooltips.</summary>
internal static class WaitingwayUi
{
    // Card heights from the previous frame, so the background can be drawn before the content.
    private static readonly Dictionary<uint, float> CardHeights = [];
    private static Vector2 cardStart;
    private static uint cardId;

    private static float Scale => ImGuiHelpers.GlobalScale;
    private static WaitingwayTheme Theme => WaitingwayTheme.Current;

    private static float CardPad => 10f * Scale;

    /// <summary>Padding between a card's edge and its content.</summary>
    internal static float CardPadding => CardPad;

    /// <summary>Width available to content inside the open card (use for tables, which ignore the right padding).</summary>
    internal static float CardInnerWidth { get; private set; }

    private static uint U32(Vector4 color) => ImGui.GetColorU32(color);

    // ---------------------------------------------------------------- tooltips

    /// <summary>Tooltip for the last item; also shown while it is greyed out.</summary>
    internal static void Tip(string text)
    {
        if (!ImGui.IsItemHovered(ImGuiHoveredFlags.AllowWhenDisabled))
            return;

        // Tooltips for disabled controls would fade with ImGui's disabled state; keep them readable.
        ImGui.PushStyleVar(ImGuiStyleVar.Alpha, 1f);
        ImGui.BeginTooltip();
        ImGui.PushTextWrapPos(ImGui.GetFontSize() * 24f);
        ImGui.PushStyleColor(ImGuiCol.Text, Theme.Text);
        ImGui.TextUnformatted(text);
        ImGui.PopStyleColor();
        ImGui.PopTextWrapPos();
        ImGui.EndTooltip();
        ImGui.PopStyleVar();
    }

    // ---------------------------------------------------------------- cards

    /// <summary>Open a rounded card with a gold icon and title. Pair with <see cref="EndCard"/>.</summary>
    internal static void BeginCard(string id, FontAwesomeIcon icon, string title)
    {
        var pad = CardPad;
        cardStart = ImGui.GetCursorScreenPos();
        var width = Math.Max(120f * Scale, ImGui.GetContentRegionAvail().X);
        cardId = ImGui.GetID($"##card_{id}");
        CardInnerWidth = width - pad * 2f;

        if (CardHeights.TryGetValue(cardId, out var height) && height > 0f)
        {
            var dl = ImGui.GetWindowDrawList();
            var max = new Vector2(cardStart.X + width, cardStart.Y + height);
            var rounding = 4f * Scale;
            dl.AddRectFilled(cardStart, max, U32(Theme.Card), rounding);
            dl.AddRect(cardStart, max, U32(Theme.Grid), rounding);
        }

        ImGui.Indent(pad);
        ImGui.SetCursorScreenPos(cardStart + new Vector2(pad, pad * 0.8f));
        ImGui.BeginGroup();

        ImGui.PushFont(UiBuilder.IconFont);
        ImGui.TextColored(Theme.Gold, icon.ToIconString());
        ImGui.PopFont();
        ImGui.SameLine(0f, 6f * Scale);
        ImGui.TextColored(Theme.Gold, title);
        ImGui.Dummy(new Vector2(1f, 1f * Scale));
    }

    internal static void EndCard()
    {
        var pad = CardPad;
        ImGui.EndGroup();
        ImGui.Unindent(pad);
        var bottom = ImGui.GetItemRectMax().Y + pad * 0.8f;
        CardHeights[cardId] = bottom - cardStart.Y;
        ImGui.SetCursorScreenPos(new Vector2(cardStart.X, bottom));
        ImGui.Dummy(new Vector2(1f, 8f * Scale));
    }

    // ---------------------------------------------------------------- switches

    /// <summary>
    /// On/off switch with an optional label. One item, so clicking the label toggles it too.
    /// Returns true when toggled, like <c>ImGui.Checkbox</c>.
    /// </summary>
    internal static bool Toggle(string label, ref bool value, string tip)
    {
        var s = Scale;
        var style = ImGui.GetStyle();
        var hash = label.IndexOf("##", StringComparison.Ordinal);
        var display = hash < 0 ? label : label[..hash];
        var frame = ImGui.GetFrameHeight();
        var trackH = MathF.Round(frame * 0.72f);
        var trackW = MathF.Round(trackH * 1.85f);
        var textSize = display.Length > 0 ? ImGui.CalcTextSize(display) : Vector2.Zero;
        var size = new Vector2(trackW + (display.Length > 0 ? style.ItemInnerSpacing.X + textSize.X : 0f), frame);

        var p = ImGui.GetCursorScreenPos();
        var clicked = ImGui.InvisibleButton(label, size);
        if (clicked)
            value = !value;

        Tip(tip);
        var hovered = ImGui.IsItemHovered();
        var held = ImGui.IsItemActive();
        var dl = ImGui.GetWindowDrawList();
        var trackMin = p + new Vector2(0f, (frame - trackH) * 0.5f);
        var trackMax = trackMin + new Vector2(trackW, trackH);
        var track = value
            ? WaitingwayTheme.Tint(Theme.Accent, hovered || held ? 0.95f : 0.8f)
            : hovered || held ? Theme.ControlHover : Theme.Control;
        dl.AddRectFilled(trackMin, trackMax, U32(track), trackH * 0.5f);
        if (!value)
            dl.AddRect(trackMin, trackMax, U32(Theme.Grid), trackH * 0.5f);
        if (ImGui.IsItemFocused() && ImGui.GetIO().NavVisible)
            dl.AddRect(trackMin - new Vector2(2f * s), trackMax + new Vector2(2f * s),
                U32(Theme.Gold), trackH * 0.5f + 2f * s, ImDrawFlags.None, Math.Max(1f, s));

        var knobX = value ? trackMax.X - trackH * 0.5f : trackMin.X + trackH * 0.5f;
        dl.AddCircleFilled(new Vector2(knobX, trackMin.Y + trackH * 0.5f), trackH * 0.5f - 2.5f * s,
            U32(value ? Theme.Knob : Theme.Dim));

        if (display.Length > 0)
            dl.AddText(new Vector2(trackMax.X + style.ItemInnerSpacing.X, p.Y + (frame - textSize.Y) * 0.5f),
                U32(Theme.Text), display);

        return clicked;
    }

    /// <summary>Width of a switch without a label.</summary>
    internal static float SwitchWidth()
    {
        var trackH = MathF.Round(ImGui.GetFrameHeight() * 0.72f);
        return MathF.Round(trackH * 1.85f);
    }

    // ---------------------------------------------------------------- segmented control

    /// <summary>
    /// Choice shown as joined buttons of equal width. The row is at least <paramref name="width"/> wide and grows to
    /// fit the longest label. Returns true when the selection changed.
    /// </summary>
    internal static bool Segmented(string id, IReadOnlyList<string> labels, ref int selected, float width, string tip)
    {
        var s = Scale;
        var height = ImGui.GetFrameHeight();
        var radius = Math.Min(8f * s, height * 0.5f);
        var need = (labels.Max(l => ImGui.CalcTextSize(l).X) + 16f * s) * labels.Count;
        width = Math.Max(20f * s, Math.Max(width, need));
        var each = MathF.Floor(width / labels.Count);
        var changed = false;
        var dl = ImGui.GetWindowDrawList();
        ImGui.PushID(id);
        ImGui.BeginGroup();
        for (var i = 0; i < labels.Count; i++)
        {
            if (i > 0)
                ImGui.SameLine(0f, 0f);

            var w = i == labels.Count - 1 ? width - each * (labels.Count - 1) : each;
            var p = ImGui.GetCursorScreenPos();
            if (ImGui.InvisibleButton($"##seg{i}", new Vector2(w, height)) && selected != i)
            {
                selected = i;
                changed = true;
            }

            var hovered = ImGui.IsItemHovered();
            if (hovered)
                ImGui.SetMouseCursor(ImGuiMouseCursor.Hand);

            var on = selected == i;
            var flags = labels.Count == 1 ? ImDrawFlags.RoundCornersAll
                : i == 0 ? ImDrawFlags.RoundCornersLeft
                : i == labels.Count - 1 ? ImDrawFlags.RoundCornersRight
                : ImDrawFlags.RoundCornersNone;
            var max = p + new Vector2(w, height);
            dl.AddRectFilled(p, max,
                U32(on ? WaitingwayTheme.Tint(Theme.Gold, hovered ? 0.42f : 0.34f) : hovered ? Theme.ControlHover : Theme.Control),
                radius, flags);
            dl.AddRect(p, max, U32(on ? Theme.Gold : Theme.Grid), radius, flags);
            if (ImGui.IsItemFocused() && ImGui.GetIO().NavVisible)
                dl.AddRect(p - new Vector2(s), max + new Vector2(s), U32(Theme.Gold), radius, flags);

            var size = ImGui.CalcTextSize(labels[i]);
            dl.PushClipRect(p, max, true);
            dl.AddText(new Vector2(p.X + Math.Max(6f * s, (w - size.X) * 0.5f), p.Y + (height - size.Y) * 0.5f),
                U32(on ? Theme.Text : Theme.Dim), labels[i]);
            dl.PopClipRect();
        }

        ImGui.EndGroup();
        ImGui.PopID();
        Tip(tip);
        return changed;
    }

    /// <summary>Width a segmented control needs to fit its labels.</summary>
    internal static float SegmentedWidth(IReadOnlyList<string> labels)
        => (labels.Max(l => ImGui.CalcTextSize(l).X) + 16f * Scale) * labels.Count;

    // ---------------------------------------------------------------- buttons

    /// <summary>Red tint for buttons that delete things. Pair with <see cref="PopDanger"/>.</summary>
    internal static void PushDanger()
    {
        ImGui.PushStyleColor(ImGuiCol.Button, WaitingwayTheme.Tint(Theme.Bad, 0.30f));
        ImGui.PushStyleColor(ImGuiCol.ButtonHovered, WaitingwayTheme.Tint(Theme.Bad, 0.45f));
        ImGui.PushStyleColor(ImGuiCol.ButtonActive, WaitingwayTheme.Tint(Theme.Bad, 0.60f));
        ImGui.PushStyleColor(ImGuiCol.Border, WaitingwayTheme.Tint(Theme.Bad, 0.70f));
    }

    internal static void PopDanger() => ImGui.PopStyleColor(4);

    // ---------------------------------------------------------------- table headers

    /// <summary>Table header row: tinted band, muted labels and a faint gold line (same sorting and resizing as the default).</summary>
    internal static void HeadersRow()
    {
        ImGui.TableNextRow(ImGuiTableRowFlags.Headers);
        ImGui.TableSetBgColor(ImGuiTableBgTarget.RowBg0, U32(Theme.Band));
        var pad = ImGui.GetStyle().CellPadding;
        ImGui.PushStyleColor(ImGuiCol.Text, Theme.Dim);
        for (var i = 0; i < ImGui.TableGetColumnCount(); i++)
        {
            if (!ImGui.TableSetColumnIndex(i))
                continue;

            var top = ImGui.GetCursorScreenPos();
            var w = ImGui.GetContentRegionAvail().X;
            ImGui.PushID(i);
            ImGui.TableHeader(ImGui.TableGetColumnName(i));
            ImGui.PopID();
            var y = MathF.Floor(top.Y + ImGui.GetTextLineHeight() + pad.Y) - 1f;
            ImGui.GetWindowDrawList().AddLine(new Vector2(top.X - pad.X, y), new Vector2(top.X + w + pad.X, y),
                U32(Theme.Gold with { W = 0.35f }), Math.Max(1f, MathF.Round(Scale)));
        }

        ImGui.PopStyleColor();
    }

    // ---------------------------------------------------------------- text

    /// <summary>One-line text cut with "..." to fit <paramref name="maxWidth"/>; the full text shows on hover.</summary>
    internal static void TruncatedText(string text, float maxWidth)
    {
        var display = text;
        var truncated = ImGui.CalcTextSize(text).X > maxWidth;
        if (truncated)
        {
            const string dots = "...";
            var room = maxWidth - ImGui.CalcTextSize(dots).X;
            int lo = 0, hi = text.Length;
            while (lo < hi)
            {
                var mid = (lo + hi + 1) / 2;
                if (ImGui.CalcTextSize(text[..mid]).X <= room)
                    lo = mid;
                else
                    hi = mid - 1;
            }

            if (lo > 0 && char.IsHighSurrogate(text[lo - 1]))
                lo--;
            display = text[..lo].TrimEnd() + dots;
        }

        ImGui.TextUnformatted(display);
        if (truncated)
            Tip(text);
    }
}
