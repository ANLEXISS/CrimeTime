using Godot;
using CrimeTime.Simulation;
using System.Collections.Generic;
using System.Linq;

public partial class SimulationBridge : Node
{
    [Export] public float SimulationMinutesPerSecond = 1f;

    private WorldClock _clock;
    private TimeScheduler _scheduler;
    private NpcTurnController _controller;
    private float _minuteAccumulator;

    public string CurrentSimulationTime => _clock?.FormatTime() ?? "simulation non initialisée";
    public string LastDecision { get; private set; } = "Aucune décision";

    public override void _Ready()
    {
        _clock = new WorldClock();
        _clock.Advance(8 * 60);
        _scheduler = new TimeScheduler();
        var sections = new Dictionary<string, NpcSection>
        {
            ["security"] = new NpcSection("security", "office", "Matin", "gardes", new[] { "protéger le bâtiment" })
        };
        var guard = GetParent().GetNode<Guard>("Guard");
        var guardProfile = new NpcProfile("guard", "Garde", "security", "vigilant", 0, 0, 8, 7001, _clock.TotalMinutes);
        _scheduler.Register(guardProfile);
        _scheduler.AttachTo(_clock);
        _controller = new NpcTurnController(
            _clock,
            _scheduler,
            new MlpDecisionCache(),
            new IndividualDecisionVariation(),
            new ActionConflictResolver(),
            sections);
        _controller.ActionExecuted += (npc, conflict, worldEvent) =>
        {
            guard.ApplySimulationDecision(conflict.Action.Kind);
            LastDecision = $"{_clock.FormatTime()} : {npc.Name} → {conflict.Action.Kind} ({conflict.Resolution})";
        };
    }

    public override void _Process(double delta)
    {
        if (_clock == null || SimulationMinutesPerSecond <= 0f) return;
        _minuteAccumulator += (float)delta * SimulationMinutesPerSecond;
        var elapsedMinutes = (int)_minuteAccumulator;
        if (elapsedMinutes <= 0) return;
        _minuteAccumulator -= elapsedMinutes;
        _clock.Advance(elapsedMinutes);
        var due = _scheduler.Due(_clock.TotalMinutes).ToArray();
        if (due.Length > 0) _controller.RunDue(due);
    }
}
