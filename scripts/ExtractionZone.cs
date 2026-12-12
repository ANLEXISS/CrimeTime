using Godot;

public partial class ExtractionZone : Area3D
{
    private int _playersInside;
    public override void _Ready()
    {
        AddChild(new CollisionShape3D { Shape = new BoxShape3D { Size = new Vector3(6, 2, 5) } });
        var mesh = new MeshInstance3D { Mesh = new BoxMesh { Size = new Vector3(6, 0.08f, 5) }, MaterialOverride = PrototypeMaterials.Extraction };
        AddChild(mesh);
        BodyEntered += body => { if (body is PlayerController) _playersInside++; CheckWin(); };
        BodyExited += body => { if (body is PlayerController) _playersInside--; };
    }

    private void CheckWin()
    {
        if (_playersInside >= 2 && GameState.Instance.UsbCollected)
            GetTree().CallGroup("hud", "ShowSuccess");
    }
}
