using Godot;
using CrimeTime.Simulation;

public partial class Guard : CharacterBody3D
{
    private readonly Vector3[] _route = { new(-4, 0.9f, -4), new(3, 0.9f, -4), new(3, 0.9f, 2), new(-4, 0.9f, 2) };
    private int _target;
    private float _suspicion;
    private MeshInstance3D _vision;
    private bool _simulationWaiting;
    private bool _simulationInvestigating;
    public string State { get; private set; } = "Patrouille";

    public override void _Ready()
    {
        AddChild(new CollisionShape3D { Shape = new CapsuleShape3D { Radius = 0.45f, Height = 1.8f } });
        AddChild(new MeshInstance3D { Mesh = new CapsuleMesh { Radius = 0.45f, Height = 1.8f }, MaterialOverride = PrototypeMaterials.Guard });
        _vision = new MeshInstance3D { Mesh = new CylinderMesh { TopRadius = 0.1f, BottomRadius = 3.2f, Height = 0.04f }, MaterialOverride = PrototypeMaterials.Vision, Rotation = new Vector3(0, 0, 0) };
        AddChild(_vision);
    }

    public override void _PhysicsProcess(double delta)
    {
        var destination = _simulationInvestigating ? NearestPlayerPosition() ?? _route[_target] : _route[_target];
        if (_simulationWaiting)
        {
            Velocity = Vector3.Zero;
            MoveAndSlide();
        }
        else
        {
            Velocity = GlobalPosition.DirectionTo(destination) * 1.5f;
            MoveAndSlide();
        }
        if (GlobalPosition.DistanceTo(destination) < 0.5f) _target = (_target + 1) % _route.Length;
        foreach (var node in GetTree().GetNodesInGroup("players"))
        {
            if (node is not PlayerController player || player.GlobalPosition.DistanceTo(GlobalPosition) > 5.5f) continue;
            var space = GetWorld3D().DirectSpaceState;
            var hit = space.IntersectRay(PhysicsRayQueryParameters3D.Create(GlobalPosition + Vector3.Up, player.GlobalPosition + Vector3.Up));
            if (hit.Count == 0) { _suspicion += (float)delta; State = _suspicion > 1.5f ? "Alerte" : "Suspicion"; if (State == "Alerte") GameState.Instance.RaiseAlarm(); }
        }
    }

    public void ApplySimulationDecision(NpcActionKind action)
    {
        // Pour un garde, "Wait" signifie conserver son comportement de patrouille.
        _simulationWaiting = false;
        _simulationInvestigating = action == NpcActionKind.Investigate;
        State = action switch
        {
            NpcActionKind.Wait => "Patrouille décidée par simulation",
            NpcActionKind.Investigate => "Enquête décidée par simulation",
            NpcActionKind.ReportAbsence => "Alerte décidée par simulation",
            NpcActionKind.CallPerson => "Communication décidée par simulation",
            _ => "Patrouille"
        };
        if (action == NpcActionKind.ReportAbsence) GameState.Instance.RaiseAlarm();
    }

    private Vector3? NearestPlayerPosition()
    {
        Node3D nearest = null;
        var distance = float.MaxValue;
        foreach (var node in GetTree().GetNodesInGroup("players"))
        {
            if (node is not Node3D player) continue;
            var candidateDistance = GlobalPosition.DistanceTo(player.GlobalPosition);
            if (candidateDistance < distance) { distance = candidateDistance; nearest = player; }
        }
        return nearest?.GlobalPosition;
    }
}
