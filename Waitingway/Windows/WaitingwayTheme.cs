using System.Numerics;
using Dalamud.Bindings.ImGui;
using Dalamud.Interface.Colors;
using Dalamud.Interface.Utility;

namespace Waitingway.Windows;

/// <summary>
/// Window themes. The two Waitingway palettes replace Dalamud's colours; the Dalamud theme pushes no colours.
/// Same structure as Retainer Repricer and Tradesies: controls are a step lighter than the cards and outlined,
/// gold marks selection and focus. Push in <c>PreDraw</c>, pop in <c>PostDraw</c>.
/// </summary>
internal sealed class WaitingwayTheme
{
    internal const string AmethystGoldId = "amethyst-gold";
    internal const string IvoryAmethystId = "ivory-amethyst";
    internal const string DalamudId = "dalamud";

    // Icon palette: deep purple #300048-#480078, violet #7800A8, gold #F0C060/#F0A848, amber #D89030, bronze #904800, sand #F0D890.
    internal static readonly WaitingwayTheme AmethystGold = new(AmethystGoldId, "Amethyst & Gold", "Amethyst", new Palette(
        Background: 0x150C1E, Surface: 0x211431, Header: 0x1B1027, Border: 0x5A3E78, Line: 0x3A2753,
        Text: 0xF2E8D1, Dim: 0xB9AEC2, Accent: 0x8F46C8, Gold: 0xE3AE55, Bad: 0xE0684F, TabSelected: 0x5C4A22,
        Control: 0x2D1C42, ControlHover: 0x3A2656, ControlActive: 0x48306A, TableHeader: 0x2F1F45,
        TitleBg: 0x1B1027, TitleActive: 0x432A60, ScrollGrab: 0x3A2753, Knob: 0xF2E8D1));

    // Light variant: ivory surfaces, deep amethyst accent and dark gold. Large surfaces stay pale because ImGui
    // draws title text in the shared text colour.
    internal static readonly WaitingwayTheme IvoryAmethyst = new(IvoryAmethystId, "Ivory & Amethyst", "Ivory", new Palette(
        Background: 0xF6EFE2, Surface: 0xFFFBF3, Header: 0xFBF6EA, Border: 0xC9B994, Line: 0xE5DAC4,
        Text: 0x2A1840, Dim: 0x6F6280, Accent: 0x5E1C90, Gold: 0xA2761C, Bad: 0xB0442E, TabSelected: 0xE9D6A3,
        Control: 0xF2EBDD, ControlHover: 0xE8DFCB, ControlActive: 0xDED2B7, TableHeader: 0xECE3CD,
        TitleBg: 0xE6DCC4, TitleActive: 0xDCCBA0, ScrollGrab: 0xC9B994, Knob: 0xFFFFFF));

    internal static readonly WaitingwayTheme Dalamud = new(DalamudId, "Dalamud", "Dalamud", null);

    internal static readonly WaitingwayTheme[] All = [AmethystGold, IvoryAmethyst, Dalamud];

    /// <summary>Theme used by the shared helpers for the window currently being drawn.</summary>
    internal static WaitingwayTheme Current { get; private set; } = AmethystGold;

    internal static WaitingwayTheme Get(string? id) => All.FirstOrDefault(t => t.Id == id) ?? AmethystGold;

    internal string Id { get; }
    internal string Label { get; }

    /// <summary>One word for the theme selector.</summary>
    internal string Short { get; }

    private readonly Palette? palette;
    private readonly (ImGuiCol Slot, Vector4 Color)[] colors;
    private int pushedVars;
    private WaitingwayTheme? previous;

    private WaitingwayTheme(string id, string label, string shortLabel, Palette? palette)
    {
        Id = id;
        Label = label;
        Short = shortLabel;
        this.palette = palette;
        colors = palette is { } p ? BuildColors(p) : [];
    }

    // The Dalamud theme reads its colours from the live ImGui style.
    internal Vector4 Text => palette is { } p ? Rgb(p.Text) : ImGui.GetStyle().Colors[(int)ImGuiCol.Text];
    internal Vector4 Dim => palette is { } p ? Rgb(p.Dim) : ImGui.GetStyle().Colors[(int)ImGuiCol.TextDisabled];
    internal Vector4 Accent => palette is { } p ? Rgb(p.Accent) : ImGuiColors.ParsedPurple;
    internal Vector4 Gold => palette is { } p ? Rgb(p.Gold) : ImGuiColors.DalamudYellow;
    internal Vector4 Bad => palette is { } p ? Rgb(p.Bad) : ImGuiColors.DalamudRed;
    internal Vector4 Card => palette is { } p
        ? Rgb(p.Surface)
        : Vector4.Lerp(ImGui.GetStyle().Colors[(int)ImGuiCol.WindowBg], Vector4.One, 0.05f) with { W = 1f };
    internal Vector4 Control => palette is { } p ? Rgb(p.Control) : ImGui.GetStyle().Colors[(int)ImGuiCol.Button];
    internal Vector4 ControlHover => palette is { } p ? Rgb(p.ControlHover) : ImGui.GetStyle().Colors[(int)ImGuiCol.ButtonHovered];
    internal Vector4 Band => palette is { } p ? Rgb(p.TableHeader) : ImGui.GetStyle().Colors[(int)ImGuiCol.TableHeaderBg];
    internal Vector4 Grid => palette is { } p ? Rgb(p.Line) : ImGui.GetStyle().Colors[(int)ImGuiCol.Border];
    internal Vector4 Knob => palette is { } p ? Rgb(p.Knob) : Text;

    internal void Push()
    {
        previous = Current;
        Current = this;

        var s = ImGuiHelpers.GlobalScale;
        pushedVars = 0;
        Var(ImGuiStyleVar.WindowRounding, 6f * s);
        Var(ImGuiStyleVar.ChildRounding, 5f * s);
        Var(ImGuiStyleVar.PopupRounding, 4f * s);
        Var(ImGuiStyleVar.FrameRounding, 4f * s);
        Var(ImGuiStyleVar.GrabRounding, 4f * s);
        Var(ImGuiStyleVar.TabRounding, 4f * s);
        Var(ImGuiStyleVar.ScrollbarRounding, 6f * s);
        // Waitingway palettes outline every frame so fields and buttons stand off the cards; Dalamud is unchanged.
        if (palette is not null)
            Var(ImGuiStyleVar.FrameBorderSize, Math.Max(1f, MathF.Round(s)));

        foreach (var (slot, color) in colors)
            ImGui.PushStyleColor(slot, color);
    }

    internal void Pop()
    {
        if (colors.Length > 0)
            ImGui.PopStyleColor(colors.Length);
        if (pushedVars > 0)
            ImGui.PopStyleVar(pushedVars);

        pushedVars = 0;
        Current = previous ?? AmethystGold;
        previous = null;
    }

    internal static Vector4 Tint(Vector4 color, float amount)
        => Vector4.Lerp(Current.Card, color, amount) with { W = 1f };

    private void Var(ImGuiStyleVar slot, float value)
    {
        ImGui.PushStyleVar(slot, value);
        pushedVars++;
    }

    private static (ImGuiCol Slot, Vector4 Color)[] BuildColors(Palette p)
    {
        var bg = Rgb(p.Background);
        var surface = Rgb(p.Surface);
        var header = Rgb(p.Header);
        var border = Rgb(p.Border);
        var line = Rgb(p.Line);
        var gold = Rgb(p.Gold);
        var accent = Rgb(p.Accent);
        var tabSelected = Rgb(p.TabSelected);
        var control = Rgb(p.Control);
        var controlHover = Rgb(p.ControlHover);
        var controlActive = Rgb(p.ControlActive);
        return
        [
            (ImGuiCol.Text, Rgb(p.Text)), (ImGuiCol.TextDisabled, Rgb(p.Dim)),
            (ImGuiCol.WindowBg, bg), (ImGuiCol.ChildBg, Vector4.Zero), (ImGuiCol.PopupBg, header),
            (ImGuiCol.TitleBg, Rgb(p.TitleBg)), (ImGuiCol.TitleBgActive, Rgb(p.TitleActive)), (ImGuiCol.TitleBgCollapsed, Rgb(p.TitleBg)),
            (ImGuiCol.MenuBarBg, header),
            (ImGuiCol.Border, border), (ImGuiCol.BorderShadow, Vector4.Zero),
            (ImGuiCol.FrameBg, control), (ImGuiCol.FrameBgHovered, controlHover), (ImGuiCol.FrameBgActive, controlActive),
            (ImGuiCol.Button, control), (ImGuiCol.ButtonHovered, controlHover), (ImGuiCol.ButtonActive, controlActive),
            (ImGuiCol.Header, control), (ImGuiCol.HeaderHovered, controlHover), (ImGuiCol.HeaderActive, controlActive),
            (ImGuiCol.Tab, control), (ImGuiCol.TabHovered, controlHover), (ImGuiCol.TabActive, tabSelected),
            (ImGuiCol.TabUnfocused, control), (ImGuiCol.TabUnfocusedActive, tabSelected),
            (ImGuiCol.Separator, line), (ImGuiCol.SeparatorHovered, border), (ImGuiCol.SeparatorActive, gold),
            (ImGuiCol.TableHeaderBg, Rgb(p.TableHeader)), (ImGuiCol.TableBorderStrong, line), (ImGuiCol.TableBorderLight, line),
            (ImGuiCol.TableRowBg, Vector4.Zero), (ImGuiCol.TableRowBgAlt, surface with { W = 0.55f }),
            (ImGuiCol.CheckMark, accent), (ImGuiCol.SliderGrab, gold with { W = 0.75f }), (ImGuiCol.SliderGrabActive, gold),
            (ImGuiCol.ResizeGrip, line), (ImGuiCol.ResizeGripHovered, border), (ImGuiCol.ResizeGripActive, gold),
            (ImGuiCol.ScrollbarBg, bg), (ImGuiCol.ScrollbarGrab, Rgb(p.ScrollGrab)),
            (ImGuiCol.ScrollbarGrabHovered, border), (ImGuiCol.ScrollbarGrabActive, gold),
            (ImGuiCol.TextSelectedBg, gold with { W = 0.28f }),
            (ImGuiCol.DragDropTarget, gold),
            (ImGuiCol.NavHighlight, gold),
            (ImGuiCol.ModalWindowDimBg, new Vector4(0.05f, 0.02f, 0.08f, 0.55f)),
        ];
    }

    private static Vector4 Rgb(uint rgb) => new(
        ((rgb >> 16) & 0xff) / 255f, ((rgb >> 8) & 0xff) / 255f, (rgb & 0xff) / 255f, 1f);

    private readonly record struct Palette(
        uint Background, uint Surface, uint Header, uint Border, uint Line,
        uint Text, uint Dim, uint Accent, uint Gold, uint Bad, uint TabSelected,
        uint Control, uint ControlHover, uint ControlActive, uint TableHeader,
        uint TitleBg, uint TitleActive, uint ScrollGrab, uint Knob);
}
