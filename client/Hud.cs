using Godot;

public partial class Hud: CanvasLayer
{
    private Label _debugLabel;

    public static Hud Instance { get; private set; }

    public override void _Ready()
    {
        Instance = this;
        Layer = 10;

        var backBuffer = new BackBufferCopy
        {
            CopyMode = BackBufferCopy.CopyModeEnum.Viewport
        };
        AddChild(backBuffer);

        const float size = 2f;
        var hBar = new ColorRect
        {
            Color        = Colors.White,
            MouseFilter  = Control.MouseFilterEnum.Ignore,
            AnchorLeft   = 0.5f,
            AnchorRight  = 0.5f,
            AnchorTop    = 0.5f,
            AnchorBottom = 0.5f,
            OffsetLeft   = -8f * size,
            OffsetRight  = 8f * size,
            OffsetTop    = -1f * size,
            OffsetBottom = 1f * size,
        };
        hBar.Material = MakeInvertMaterial();
        AddChild(hBar);

        var vBar = new ColorRect
        {
            Color        = Colors.White,
            MouseFilter  = Control.MouseFilterEnum.Ignore,
            AnchorLeft   = 0.5f,
            AnchorRight  = 0.5f,
            AnchorTop    = 0.5f,
            AnchorBottom = 0.5f,
            OffsetLeft   = -1f * size,
            OffsetRight  = 1f * size,
            OffsetTop    = -8f * size,
            OffsetBottom = 8f * size,
        };
        vBar.Material = MakeInvertMaterial();
        AddChild(vBar);

        _debugLabel = new Label
        {
            Position      = new Vector2(8, 8),
            LabelSettings = new LabelSettings { FontSize = 28 }
        };
        
        AddChild(_debugLabel);
    }

    public void SetDebugText(string text) => _debugLabel.Text = text;
    
    private ShaderMaterial MakeInvertMaterial()
    {
        var shader = new Shader();
        shader.Code = """
                      shader_type canvas_item;
                      uniform sampler2D SCREEN_TEXTURE : hint_screen_texture, filter_nearest;
                      void fragment() {
                          vec4 screen = texture(SCREEN_TEXTURE, SCREEN_UV);
                          COLOR = vec4(1.0 - screen.rgb, 1.0);
                      }
                      """;
        return new ShaderMaterial { Shader = shader };
    }
    
}