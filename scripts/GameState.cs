using Godot;

public partial class GameState : Node
{
    public static GameState Instance { get; private set; }
    public bool UsbCollected { get; private set; }
    public bool CameraDisabled { get; private set; }
    public bool AlarmRaised { get; private set; }

    [Signal] public delegate void ObjectiveChangedEventHandler(string text);

    public override void _Ready() => Instance = this;

    public void CollectUsb()
    {
        UsbCollected = true;
        EmitSignal(SignalName.ObjectiveChanged, "Rejoignez la zone d'extraction dans la ruelle");
    }

    public void DisableCamera()
    {
        CameraDisabled = true;
        EmitSignal(SignalName.ObjectiveChanged, UsbCollected ? "Rejoignez la zone d'extraction dans la ruelle" : "Récupérez la clé USB");
    }

    public void RaiseAlarm()
    {
        if (AlarmRaised) return;
        AlarmRaised = true;
        EmitSignal(SignalName.ObjectiveChanged, "ALERTE — restez hors de vue, puis récupérez la clé USB");
    }
}
