using Godot;

public partial class HudController : CanvasLayer
{
    private Label _objective, _status, _interaction;
    public override void _Ready()
    {
        AddToGroup("hud");
        _objective = LabelAt(new Vector2(24, 20), new Vector2(700, 40), 22);
        _status = LabelAt(new Vector2(24, 62), new Vector2(500, 35), 16);
        _interaction = LabelAt(new Vector2(24, 650), new Vector2(1000, 40), 18);
        _objective.Text = "Objectif : entrez dans le bureau et récupérez la clé USB";
        _status.Text = "Sélection : Éclaireur | TAB : changer de personnage";
        _interaction.Text = "WASD / flèches : déplacement | C : discret | E : interaction";
        GameState.Instance.ObjectiveChanged += text => _objective.Text = "Objectif : " + text;
    }
    public override void _Process(double delta)
    {
        if (GetTree().GetFirstNodeInGroup("game") is Main main)
        {
            _status.Text = $"Sélection : {main.Selected.CharacterName} | TAB : changer | Garde : {main.GuardState}";
            _interaction.Text = main.Selected.InteractionText;
            if (Input.IsActionJustPressed("switch_character")) main.SwitchCharacter();
        }
    }
    private Label LabelAt(Vector2 pos, Vector2 size, int fontSize)
    {
        var panel = new Label { Position = pos, Size = size, Modulate = Colors.White };
        panel.AddThemeFontSizeOverride("font_size", fontSize);
        AddChild(panel); return panel;
    }
    public void ShowSuccess() { _objective.Text = "RÉUSSITE — équipe extraite avec la clé USB"; _objective.Modulate = new Color("#65e69b"); }
}
