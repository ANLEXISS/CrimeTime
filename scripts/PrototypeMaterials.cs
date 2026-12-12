using Godot;

public static class PrototypeMaterials
{
    public static StandardMaterial3D Wall => Mat(new Color("#596273"));
    public static StandardMaterial3D Floor => Mat(new Color("#273142"));
    public static StandardMaterial3D Door => Mat(new Color("#a56b45"));
    public static StandardMaterial3D PlayerScout => Mat(new Color("#39b8d5"));
    public static StandardMaterial3D PlayerTech => Mat(new Color("#a57bea"));
    public static StandardMaterial3D Guard => Mat(new Color("#d45c59"));
    public static StandardMaterial3D Usb => Mat(new Color("#f4d35e", 1), true);
    public static StandardMaterial3D Extraction => Mat(new Color("#3dba7c", 0.45f), false, true);
    public static StandardMaterial3D Vision => Mat(new Color("#efad47", 0.22f), false, true);
    public static StandardMaterial3D Camera => Mat(new Color("#de6a8a"));
    private static StandardMaterial3D Mat(Color color, bool emission = false, bool transparent = false)
    {
        var m = new StandardMaterial3D { AlbedoColor = color };
        if (emission) { m.EmissionEnabled = true; m.Emission = color; m.EmissionEnergyMultiplier = 1.5f; }
        if (transparent) { m.Transparency = BaseMaterial3D.TransparencyEnum.Alpha; m.ShadingMode = BaseMaterial3D.ShadingModeEnum.Unshaded; }
        return m;
    }
}
