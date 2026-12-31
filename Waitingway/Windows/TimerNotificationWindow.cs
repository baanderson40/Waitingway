using Dalamud.Bindings.ImGui;
using Dalamud.Interface.Utility;
using Dalamud.Interface.Windowing;

namespace Waitingway.Windows;

public sealed class TimerNotificationWindow : Window
{
    private readonly Configuration configuration;
    private readonly List<string> completedTimers = [];
    private WaitingwayTheme theme = WaitingwayTheme.AmethystGold;

    public TimerNotificationWindow(Configuration configuration)
        : base("Waitingway Timer Complete##timerNotification", ImGuiWindowFlags.AlwaysAutoResize | ImGuiWindowFlags.NoCollapse)
    {
        this.configuration = configuration;
        SizeCondition = ImGuiCond.Always;
    }

    public void ShowCompleted(IEnumerable<string> timerNames)
    {
        completedTimers.AddRange(timerNames);
        IsOpen = true;
    }

    public override void PreDraw()
    {
        theme = WaitingwayTheme.Get(configuration.Theme);
        theme.Push();
    }

    public override void PostDraw() => theme.Pop();

    public override void Draw()
    {
        ImGui.TextColored(theme.Gold, "Timer complete");
        ImGui.Separator();

        var maxWidth = 360f * ImGuiHelpers.GlobalScale;
        foreach (var timerName in completedTimers)
        {
            ImGui.Bullet();
            ImGui.SameLine();
            WaitingwayUi.TruncatedText(timerName, maxWidth);
        }

        if (ImGui.Button("Dismiss"))
        {
            completedTimers.Clear();
            IsOpen = false;
        }

        WaitingwayUi.Tip("Close this window and clear the list.");
    }
}
