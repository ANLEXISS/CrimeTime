using Godot;

public partial class SecurityCamera : Node3D
{
    private float _phase;
    private MeshInstance3D _beam;
    public bool Disabled { get; private set; }
    public override void _Ready()
    {
        AddToGroup("security_cameras");
        AddChild(new MeshInstance3D { Mesh = new BoxMesh { Size = new Vector3(0.5f, 0.35f, 0.8f) }, MaterialOverride = PrototypeMaterials.Camera });
        _beam = new MeshInstance3D { Mesh = new CylinderMesh { TopRadius = 0.05f, BottomRadius = 2.4f, Height = 0.03f }, MaterialOverride = PrototypeMaterials.Vision };
        AddChild(_beam);
    }
    public override void _Process(double delta)
    {
        if (Disabled) return;
        _phase += (float)delta;
        Rotation = new Vector3(0, Mathf.Sin(_phase * 1.2f) * 0.8f, 0);
    }
    public void Disable()
    {
        if (GetTree().GetFirstNodeInGroup("players") is not Node3D player) return;
        if (GlobalPosition.DistanceTo(player.GlobalPosition) < 3.5f)
        {
            Disabled = true;
            _beam.Visible = false;
            GameState.Instance.DisableCamera();
        }
    }
}
