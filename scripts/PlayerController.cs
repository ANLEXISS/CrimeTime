using Godot;
using System.Collections.Generic;

public partial class PlayerController : CharacterBody3D
{
    [Export] public string CharacterName = "Éclaireur";
    [Export] public bool IsTechnician;
    [Export] public float WalkSpeed = 5f;
    private readonly List<Interactable> _nearby = new();
    private Interactable _current;

    public override void _Ready()
    {
        AddToGroup("players");
        AddChild(new CollisionShape3D { Shape = new CapsuleShape3D { Radius = 0.45f, Height = 1.8f } });
        AddChild(new MeshInstance3D { Mesh = new CapsuleMesh { Radius = 0.45f, Height = 1.8f }, MaterialOverride = IsTechnician ? PrototypeMaterials.PlayerTech : PrototypeMaterials.PlayerScout });
    }

    public override void _PhysicsProcess(double delta)
    {
        if (!IsSelected()) { Velocity = Vector3.Zero; return; }
        var input = Input.GetVector("move_left", "move_right", "move_up", "move_down");
        var speed = Input.IsActionPressed("stealth") ? WalkSpeed * 0.45f : WalkSpeed;
        Velocity = new Vector3(input.X, 0, input.Y) * speed;
        MoveAndSlide();
        if (Input.IsActionJustPressed("interact")) _current?.Interact(this);
        if (IsTechnician && Input.IsActionJustPressed("interact"))
        {
            foreach (var node in GetTree().GetNodesInGroup("security_cameras"))
                if (node is SecurityCamera camera && GlobalPosition.DistanceTo(camera.GlobalPosition) < 3f) camera.Disable();
        }
    }

    private bool IsSelected() => GetTree().GetFirstNodeInGroup("game") is Main main && main.Selected == this;
    public void SetNearby(Interactable item) { if (!_nearby.Contains(item)) _nearby.Add(item); _current = item; }
    public void ClearNearby(Interactable item) { _nearby.Remove(item); if (_current == item) _current = _nearby.Count > 0 ? _nearby[^1] : null; }
    public string InteractionText => _current?.Prompt ?? "";
}
