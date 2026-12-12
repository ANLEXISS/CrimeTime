using Godot;

public partial class Main : Node3D
{
    public PlayerController Selected { get; private set; }
    public string GuardState => GetNode<Guard>("Guard").State;
    public override void _Ready()
    {
        AddToGroup("game");
        Selected = GetNode<PlayerController>("Scout");
        AddChild(new SimulationBridge());
        BuildLights();
    }
    public void SwitchCharacter() => Selected = Selected == GetNode<PlayerController>("Scout") ? GetNode<PlayerController>("Technician") : GetNode<PlayerController>("Scout");
    private void BuildLights()
    {
        var light = new DirectionalLight3D { RotationDegrees = new Vector3(-55, -25, 0), LightEnergy = 1.2f, ShadowEnabled = true };
        AddChild(light);
        var environment = new WorldEnvironment { Environment = new Environment { BackgroundMode = Environment.BGMode.Color, BackgroundColor = new Color("#101828"), AmbientLightSource = Environment.AmbientSource.Color, AmbientLightColor = new Color("#71829b"), AmbientLightEnergy = 0.8f } };
        AddChild(environment);
    }
}
