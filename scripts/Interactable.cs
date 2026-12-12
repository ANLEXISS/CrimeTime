using Godot;

public abstract partial class Interactable : Area3D
{
    [Export] public string Prompt = "Interagir";
    public abstract void Interact(PlayerController actor);
}
