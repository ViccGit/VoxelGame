using Godot;
using VoxelGame;

[GlobalClass]
public partial class SkyManager : Node
{
    private World world;
    private DirectionalLight3D _sun;
    private WorldEnvironment   _environment;

    private static readonly Color NightColor = new(0.0431f,0.0549f,0.0784f);
    private static readonly Color DawnColor = Colors.Coral;
    private static readonly Color DayColor   = new(0.4f,  0.6f,  1.0f);
    private static readonly Color DuskColor  = new(0.8f,  0.3f,  0.1f);

    private ShaderMaterial _skyMat;

    public CloudLayer near;
    public CloudLayer far;
    
    private Node3D _celestialPivot;
    private MeshInstance3D _sunCube, _moonCube;
    private StandardMaterial3D _sunMat, _moonMat;
    private Player player;

    public override void _Ready()
    {
        world        = Main.Instance.CurrentWorld;
        _sun         = GetNode<DirectionalLight3D>("Sun");
        _environment = GetNode<WorldEnvironment>("WorldEnvironment");

        _skyMat = new ShaderMaterial
        {
            Shader = GD.Load<Shader>("res://shaders/sky.gdshader")
        };

        var env = _environment.Environment;

        env.Sky            = new Sky { SkyMaterial = _skyMat };
        env.BackgroundMode = Godot.Environment.BGMode.Sky;
        env.AmbientLightSource   = Godot.Environment.AmbientSource.Color;
        env.ReflectedLightSource = Godot.Environment.ReflectionSource.Disabled;
        
        env.AmbientLightColor    = Colors.White;

        env.SsilEnabled   = true;
        env.SsilRadius    = 5.0f;
        env.SsilIntensity = 1.2f;
        
        env.TonemapMode = Environment.ToneMapper.Filmic;
        env.TonemapExposure = 1f;
        env.TonemapWhite = 1f;
        
        env.AdjustmentEnabled = false;

        env.VolumetricFogEnabled = false;
        env.VolumetricFogGIInject = 1.5f;

        near = new CloudLayer()
        {
            CloudHeight = 400,
            Density = 0.45f,
            ScrollSpeed = 1f, 
        };
        
        far = new CloudLayer()
        {
            CloudHeight = 550,
            Density = 0.3f,
            ScrollSpeed = 0.25f,
        };
        
        AddChild(near);
        AddChild(far);
        
        _celestialPivot = new Node3D();
        AddChild(_celestialPivot);

        float radius = 1000f;
        float sunSize = 40f;

        _sunMat = new StandardMaterial3D {
            ShadingMode = BaseMaterial3D.ShadingModeEnum.Unshaded,
            EmissionEnabled = true,
            Emission = Colors.White,
            EmissionEnergyMultiplier = 2.0f
        };
        _sunCube = new MeshInstance3D {
            Mesh = new BoxMesh { Size = Vector3.One * sunSize },
            Position = new Vector3(0, 0, radius),
            MaterialOverride = _sunMat
        };
        _sunCube.CastShadow = GeometryInstance3D.ShadowCastingSetting.Off;
        _celestialPivot.AddChild(_sunCube);

        _moonMat = new StandardMaterial3D {
            ShadingMode = BaseMaterial3D.ShadingModeEnum.Unshaded,
            EmissionEnabled = true,
            Emission = new Color(0.8f, 0.85f, 0.9f),
            EmissionEnergyMultiplier = 0.5f
        };
        _moonCube = new MeshInstance3D {
            Mesh = new BoxMesh { Size = Vector3.One * sunSize * 0.7f },
            Position = new Vector3(0, 0, -radius),
            MaterialOverride = _moonMat
        };
        _moonCube.CastShadow = GeometryInstance3D.ShadowCastingSetting.Off;
        _celestialPivot.AddChild(_moonCube);
    }

    public override void _Process(double delta)
    {
        UpdateSky();
    }

    private void UpdateSky()
    {
        float sunAngle  = (world.TimeOfDay - 0.25f) * Mathf.Tau;
        float sunHeight = Mathf.Sin(sunAngle);
        float brightness = Mathf.Clamp(sunHeight, 0f, 1f);

        Basis orbitBasis = Basis.Identity;
        orbitBasis = orbitBasis.Rotated(Vector3.Up, Mathf.Pi * 0.25f);
        orbitBasis = orbitBasis.Rotated(orbitBasis.X, -sunAngle);
        
        _sun.Basis = orbitBasis;
        _sun.Rotation      = new Vector3(-sunAngle, Mathf.Pi * 0.25f, 0f);
        _sun.LightEnergy   = 0.05f + brightness * 1.45f;
        _sun.ShadowEnabled = true;
        _sun.ShadowBlur = 2;
        _sun.ShadowOpacity = 0.85f;
        _sun.SkyMode = DirectionalLight3D.SkyModeEnum.LightOnly;

        Color topColor;
        Color horizonColor;
        Color sunColor;

        if (world.TimeOfDay < 0.25f)
        {
            float t      = world.TimeOfDay / 0.25f;
            topColor     = NightColor.Lerp(DawnColor.Darkened(0.3f), t);
            horizonColor = NightColor.Lerp(DawnColor, t);
            sunColor = Colors.Red.Lerp(DawnColor, t);
        }
        else if (world.TimeOfDay < 0.35f)
        {
            float t      = (world.TimeOfDay - 0.25f) / 0.1f;
            topColor     = DawnColor.Darkened(0.3f).Lerp(DayColor.Darkened(0.1f), t);
            horizonColor = DawnColor.Lerp(DayColor, t);
            sunColor = DawnColor.Lerp(Colors.White, t);

        }
        else if (world.TimeOfDay < 0.65f)
        {
            topColor     = DayColor.Darkened(0.1f);
            horizonColor = DayColor;
            sunColor = Colors.White;
        }
        else if (world.TimeOfDay < 0.75f)
        {
            float t      = (world.TimeOfDay - 0.65f) / 0.1f;
            topColor     = DayColor.Darkened(0.1f).Lerp(DuskColor.Darkened(0.3f), t);
            horizonColor = DayColor.Lerp(DuskColor, t);
            sunColor = Colors.White.Lerp(Colors.Red, t);
        }
        else if (world.TimeOfDay < 0.85f)
        {
            float t      = (world.TimeOfDay - 0.75f) / 0.1f;
            topColor     = DuskColor.Darkened(0.3f).Lerp(NightColor, t);
            horizonColor = DuskColor.Lerp(NightColor, t);
            sunColor = Colors.Red;
        }
        else
        {
            topColor     = NightColor;
            horizonColor = NightColor;
            sunColor = Colors.Red;
        }
        
        _skyMat.SetShaderParameter("sky_color_top",
            new Vector3(topColor.SrgbToLinear().R, topColor.SrgbToLinear().G, topColor.SrgbToLinear().B));
        _skyMat.SetShaderParameter("sky_color_horizon",
            new Vector3(horizonColor.SrgbToLinear().R, horizonColor.SrgbToLinear().G, horizonColor.SrgbToLinear().B));
        var haze = horizonColor.Lightened(0.1f * (brightness));
        _skyMat.SetShaderParameter("fog_color",
            new Vector3(haze.SrgbToLinear().R, haze.SrgbToLinear().G, haze.SrgbToLinear().B));

        var env = _environment.Environment;
        _sun.LightColor = sunColor;

        env.AmbientLightEnergy = 0.02f;//brightness * 0.15f;
        env.AmbientLightSource   = Godot.Environment.AmbientSource.Color;
        env.ReflectedLightSource = Godot.Environment.ReflectionSource.Disabled;

        env.VolumetricFogDensity = 0.008f + brightness * 0.01f;
        env.VolumetricFogAlbedo  = horizonColor;

        env.SetFogLightColor(horizonColor);
        
        env.SetFogSkyAffect(0.1f);
        env.SetVolumetricFogSkyAffect(0.1f);

        Color baseCloudColor = Colors.White;

        float cloudBrightness = Mathf.Lerp(0.1f, 1f, brightness); // dim at night, full at day
        near.Tint = (baseCloudColor * cloudBrightness).Lerp(topColor, 0.75f + 0.2f * (1-brightness));
        far.Tint  = (baseCloudColor * cloudBrightness).Darkened(0.35f).Lerp(topColor, 0.9f + 0.1f * (1-brightness));

        near.UpdateTint();
        far.UpdateTint();

        player ??= world.GetLocalPlayer();
        if (player != null)
            _celestialPivot.GlobalPosition = player.GlobalPosition;

        _celestialPivot.Basis = orbitBasis; 

        _sunMat.Emission = sunColor;
    }
    
    public bool IsDay   => world.TimeOfDay > 0.25f && world.TimeOfDay < 0.75f;
    public bool IsNight => !IsDay;
}