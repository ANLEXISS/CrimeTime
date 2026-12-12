using Godot;

public partial class Door : Interactable
{
    [Export] public bool HighRiskEntrance;
    private bool _open;
    private Vector3 _closedPosition;

    public override void _Ready()
    {
        Prompt = HighRiskEntrance ? "E : ouvrir la porte (entrée exposée)" : "E : ouvrir la porte (entrée discrète)";
        _closedPosition = Position;
        var shape = new CollisionShape3D { Shape = new BoxShape3D { Size = new Vector3(2.4f, 2.4f, 0.25f) } };
        AddChild(shape);
        var mesh = new MeshInstance3D { Mesh = new BoxMesh { Size = new Vector3(2.4f, 2.4f, 0.2f) }, MaterialOverride = PrototypeMaterials.Door };
        AddChild(mesh);
        BodyEntered += body => { if (body is PlayerController player) player.SetNearby(this); };
        BodyExited += body => { if (body is PlayerController player) player.ClearNearby(this); };
    }

    public override void Interact(PlayerController actor)
    {
        if (_open) return;
        _open = true;
        var tween = CreateTween();
        tween.TweenProperty(this, "position", _closedPosition + Vector3.Up * 1.4f, 0.25);
        CollisionLayer = 0;
        Prompt = "Porte ouverte";
    }
}
