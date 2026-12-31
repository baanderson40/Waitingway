using System.Numerics;
using Dalamud.Bindings.ImGui;
using Dalamud.Interface;
using Dalamud.Interface.Components;
using Dalamud.Interface.Utility;
using Dalamud.Interface.Windowing;
using Waitingway.Timers;

namespace Waitingway.Windows;

public sealed class ConfigurationWindow : Window
{
    private static readonly string[] ClockLabels = ["Local", "Eorzea"];

    private readonly Configuration configuration;
    private readonly Action save;
    private readonly Dictionary<Guid, string> timeInputs = [];
    private WaitingwayTheme theme = WaitingwayTheme.AmethystGold;

    public ConfigurationWindow(Configuration configuration, Action save)
        : base("Waitingway##configuration", ImGuiWindowFlags.NoCollapse)
    {
        this.configuration = configuration;
        this.save = save;
        Size = new Vector2(760, 460);
        SizeCondition = ImGuiCond.FirstUseEver;
    }

    public override void PreDraw()
    {
        theme = WaitingwayTheme.Get(configuration.Theme);
        theme.Push();

        // The window can't shrink below what the fixed table columns and the two stretch columns need,
        // so ImGui never squeezes the switch, segmented control or delete button.
        var scale = ImGuiHelpers.GlobalScale;
        var (enable, type, delete) = FixedColumnWidths();
        var minWidth = ImGui.GetStyle().WindowPadding.X * 2f + WaitingwayUi.CardPadding * 2f
                       + enable + type + delete + 170f * scale + 8f;
        SizeConstraints = new WindowSizeConstraints
        {
            MinimumSize = new Vector2(minWidth, 200f * scale),
            MaximumSize = new Vector2(float.MaxValue, float.MaxValue),
        };
    }

    /// <summary>Widths of the Enable, Type and Delete columns: content plus cell padding and a few pixels.</summary>
    private static (float Enable, float Type, float Delete) FixedColumnWidths()
    {
        var cellPad = ImGui.GetStyle().CellPadding.X * 2f;
        return (WaitingwayUi.SwitchWidth() + cellPad,
            WaitingwayUi.SegmentedWidth(ClockLabels) + cellPad,
            ImGui.GetFrameHeight() + cellPad);
    }

    public override void PostDraw() => theme.Pop();

    public override void Draw()
    {
        DrawAppearance();
        DrawTimerDisplay();
        DrawNotifications();
        DrawCustomTimers();
    }

    private void DrawAppearance()
    {
        WaitingwayUi.BeginCard("appearance", FontAwesomeIcon.Palette, "Appearance");
        var labels = WaitingwayTheme.All.Select(t => t.Short).ToArray();
        var selected = Array.IndexOf(WaitingwayTheme.All, WaitingwayTheme.Get(configuration.Theme));
        if (WaitingwayUi.Segmented("theme", labels, ref selected, 0f,
                "Window colours: Amethyst & Gold (dark), Ivory & Amethyst (light) or Dalamud's own style."))
        {
            configuration.Theme = WaitingwayTheme.All[selected].Id;
            save();
        }

        WaitingwayUi.EndCard();
    }

    private void DrawTimerDisplay()
    {
        WaitingwayUi.BeginCard("display", FontAwesomeIcon.Clock, "Timer display");

        var oceanFishingEnabled = configuration.OceanFishingEnabled;
        if (WaitingwayUi.Toggle("Show Ocean Fishing timer##ocean", ref oceanFishingEnabled,
                "Show the Ocean Fishing registration countdown in the server info bar."))
        {
            configuration.OceanFishingEnabled = oceanFishingEnabled;
            save();
        }

        var deployablesEnabled = configuration.DeployablesEnabled;
        if (WaitingwayUi.Toggle("Show deployables timer##deployables", ref deployablesEnabled,
                "Show the airship and submersible return countdown from AutoRetainer. Hidden when AutoRetainer data is unavailable."))
        {
            configuration.DeployablesEnabled = deployablesEnabled;
            save();
        }

        var retainersEnabled = configuration.RetainersEnabled;
        if (WaitingwayUi.Toggle("Show retainer ventures timer##retainers", ref retainersEnabled,
                "Show the retainer venture countdown from AutoRetainer. Hidden when AutoRetainer data is unavailable."))
        {
            configuration.RetainersEnabled = retainersEnabled;
            save();
        }

        var compactText = configuration.CompactText;
        if (WaitingwayUi.Toggle("Use compact server bar text##compact", ref compactText,
                "Use shorter text for the server info bar entries."))
        {
            configuration.CompactText = compactText;
            save();
        }

        WaitingwayUi.EndCard();
    }

    private void DrawNotifications()
    {
        WaitingwayUi.BeginCard("notifications", FontAwesomeIcon.Bell, "Custom timer notifications");

        var chatNotificationsEnabled = configuration.ChatNotificationsEnabled;
        if (WaitingwayUi.Toggle("Print completion in chat##chat", ref chatNotificationsEnabled,
                "Print a chat message when a custom timer completes."))
        {
            configuration.ChatNotificationsEnabled = chatNotificationsEnabled;
            save();
        }

        var toastNotificationsEnabled = configuration.ToastNotificationsEnabled;
        if (WaitingwayUi.Toggle("Show Dalamud toast##toast", ref toastNotificationsEnabled,
                "Show a Dalamud notification when a custom timer completes."))
        {
            configuration.ToastNotificationsEnabled = toastNotificationsEnabled;
            save();
        }

        var popupNotificationsEnabled = configuration.PopupNotificationsEnabled;
        if (WaitingwayUi.Toggle("Show popup window##popup", ref popupNotificationsEnabled,
                "Open a Waitingway window listing completed custom timers until you dismiss it."))
        {
            configuration.PopupNotificationsEnabled = popupNotificationsEnabled;
            save();
        }

        WaitingwayUi.EndCard();
    }

    private void DrawCustomTimers()
    {
        WaitingwayUi.BeginCard("timers", FontAwesomeIcon.HourglassHalf, "Custom timers");

        if (ImGui.Button("+ Add Timer"))
        {
            configuration.CustomTimers ??= [];
            configuration.CustomTimers.Add(new CustomTimerDefinition
            {
                Name = $"Timer {configuration.CustomTimers.Count + 1}",
            });
            save();
        }

        WaitingwayUi.Tip("Add a new custom timer.");

        configuration.CustomTimers ??= [];
        var removeIndex = -1;
        var changed = false;
        var (enableColumnWidth, typeColumnWidth, deleteColumnWidth) = FixedColumnWidths();
        var deleteButtonSize = new Vector2(ImGui.GetFrameHeight(), ImGui.GetFrameHeight());
        if (ImGui.BeginTable("##customTimers", 5, ImGuiTableFlags.Borders | ImGuiTableFlags.RowBg | ImGuiTableFlags.Resizable,
                new Vector2(WaitingwayUi.CardInnerWidth, 0f)))
        {
            const ImGuiTableColumnFlags fixedColumn = ImGuiTableColumnFlags.WidthFixed | ImGuiTableColumnFlags.NoResize;
            ImGui.TableSetupColumn("##enabled", fixedColumn, enableColumnWidth);
            ImGui.TableSetupColumn("Name", ImGuiTableColumnFlags.WidthStretch);
            ImGui.TableSetupColumn("Time", ImGuiTableColumnFlags.WidthStretch);
            ImGui.TableSetupColumn("Type", fixedColumn, typeColumnWidth);
            ImGui.TableSetupColumn("##delete", fixedColumn, deleteColumnWidth);
            WaitingwayUi.HeadersRow();

            for (var i = 0; i < configuration.CustomTimers.Count; i++)
            {
                var timer = configuration.CustomTimers[i];
                ImGui.PushID(timer.Id.ToString());
                ImGui.TableNextRow();

                ImGui.TableSetColumnIndex(0);
                ImGui.SetCursorPosX(ImGui.GetCursorPosX()
                                    + Math.Max(0f, (ImGui.GetContentRegionAvail().X - WaitingwayUi.SwitchWidth()) / 2f));
                var enabled = timer.Enabled;
                if (WaitingwayUi.Toggle("##enabled", ref enabled, "Enable or disable this timer."))
                {
                    timer.Enabled = enabled;
                    changed = true;
                }

                // Disabled timers are dimmed (still editable); the switch and delete button stay at full strength.
                var dimmed = !timer.Enabled;
                if (dimmed)
                    ImGui.PushStyleVar(ImGuiStyleVar.Alpha, ImGui.GetStyle().Alpha * 0.45f);

                ImGui.TableSetColumnIndex(1);
                ImGui.SetNextItemWidth(-1);
                var name = timer.Name;
                if (ImGui.InputText("##name", ref name, 128))
                {
                    timer.Name = name;
                    changed = true;
                }

                WaitingwayUi.Tip("Name shown in the server info bar and in notifications.");

                ImGui.TableSetColumnIndex(2);
                if (!timeInputs.TryGetValue(timer.Id, out var timeText))
                    timeText = CustomTimerTime.Format(timer.Hour, timer.Minute);

                ImGui.SetNextItemWidth(-1);
                var timeSubmitted = ImGui.InputText("##time", ref timeText, 5, ImGuiInputTextFlags.EnterReturnsTrue);
                WaitingwayUi.Tip("Time of day as H:mm or HH:mm (24-hour). Press Enter to apply; invalid input restores the previous time.");
                timeInputs[timer.Id] = timeText;
                if (timeSubmitted)
                {
                    if (CustomTimerTime.TryParse(timeText, out var hour, out var minute))
                    {
                        timer.Hour = hour;
                        timer.Minute = minute;
                        timeInputs[timer.Id] = CustomTimerTime.Format(hour, minute);
                        changed = true;
                    }
                    else
                        timeInputs[timer.Id] = CustomTimerTime.Format(timer.Hour, timer.Minute);
                }

                ImGui.TableSetColumnIndex(3);
                var clockIndex = (int)timer.ClockType;
                if (WaitingwayUi.Segmented("clockType", ClockLabels, ref clockIndex, ImGui.GetContentRegionAvail().X,
                        "Local uses your computer's clock. Eorzea uses Eorzea time, where a day lasts 70 real minutes."))
                {
                    timer.ClockType = (CustomTimerClockType)clockIndex;
                    changed = true;
                }

                if (dimmed)
                    ImGui.PopStyleVar();

                ImGui.TableSetColumnIndex(4);
                ImGui.SetCursorPosX(ImGui.GetCursorPosX()
                                    + Math.Max(0f, (ImGui.GetContentRegionAvail().X - deleteButtonSize.X) / 2f));
                WaitingwayUi.PushDanger();
                if (ImGuiComponents.IconButton(FontAwesomeIcon.Trash, deleteButtonSize))
                    removeIndex = i;

                WaitingwayUi.PopDanger();
                WaitingwayUi.Tip("Delete timer");

                ImGui.PopID();
                if (removeIndex >= 0)
                    break;
            }

            ImGui.EndTable();
        }

        WaitingwayUi.EndCard();

        if (removeIndex >= 0)
        {
            timeInputs.Remove(configuration.CustomTimers[removeIndex].Id);
            configuration.CustomTimers.RemoveAt(removeIndex);
            changed = true;
        }

        if (changed)
            save();
    }
}
