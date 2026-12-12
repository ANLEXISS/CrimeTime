using Godot;

public partial class UsbObjective : Interactable
{
    public override void _Ready()
    {
        Prompt = "E : récupérer la clé USB";
        var shape = new CollisionShape3D { Shape = new SphereShape3D { Radius = 1.2f } };
        AddChild(shape);
        var mesh = new MeshInstance3D { Mesh = new BoxMesh { Size = new Vector3(0.35f, 0.12f, 0.7f) }, MaterialOverride = PrototypeMaterials.Usb };
        AddChild(mesh);
        BodyEntered += body => { if (body is PlayerController player) player.SetNearby(this); };
        BodyExited += body => { if (body is PlayerController player) player.ClearNearby(this); };
    }

    public override void Interact(PlayerController actor)
    {
        if (GameState.Instance.UsbCollected) return;
        GameState.Instance.CollectUsb();
        QueueFree();
    }
}
