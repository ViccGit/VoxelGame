using Godot;
using VoxelGame.util;

namespace VoxelGame.entities;

public class EntityDefinition : Registerable
{
    public ResourceLocation RegistryName { get; set; }

    public float      MaxHealth     { get; private set; } = 20f;
    public float      MoveSpeed     { get; private set; } = 5f;
    public string     ScriptPath    { get; private set; } = "";
    public bool       IsHostile     { get; private set; } = false;
    public Vector3    CollisionSize { get; private set; } = new(0.5f, 1.8f, 0.5f);
    public System.Type ModelClass   { get; private set; }
    public Texture2D  Texture       { get; private set; }

    public EntityDefinition(Properties props)
    {
        MaxHealth     = props.MaxHealthValue;
        MoveSpeed     = props.MoveSpeedValue;
        ScriptPath    = props.ScriptPathValue;
        IsHostile     = props.IsHostileValue;
        CollisionSize = props.CollisionSizeValue;
        ModelClass    = props.ModelClassValue;

        if (!string.IsNullOrEmpty(props.TexturePathValue))
            Texture = GD.Load<Texture2D>(props.TexturePathValue);
    }

    // -------------------------------------------------------------------------
    // Builder
    // -------------------------------------------------------------------------

    public class Properties
    {
        internal float    MaxHealthValue     = 20f;
        internal float    MoveSpeedValue     = 5f;
        internal string   ScriptPathValue    = "";
        internal bool     IsHostileValue     = false;
        internal Vector3  CollisionSizeValue = new(0.5f, 1.8f, 0.5f);
        internal System.Type ModelClassValue = null;
        internal string   TexturePathValue   = "";

        public Properties Health(float hp)               { MaxHealthValue     = hp;    return this; }
        public Properties Speed(float speed)             { MoveSpeedValue     = speed; return this; }
        public Properties Script(string path)            { ScriptPathValue    = path;  return this; }
        public Properties Hostile()                      { IsHostileValue     = true;  return this; }
        public Properties Collision(Vector3 size)        { CollisionSizeValue = size;  return this; }
        public Properties Texture(string path)           { TexturePathValue   = path;  return this; }

        public Properties Model<T>() where T : EntityModel
        {
            ModelClassValue = typeof(T);
            return this;
        }
    }

    // -------------------------------------------------------------------------
    // JSON (mod loading)
    // -------------------------------------------------------------------------

    public static EntityDefinition FromJson(string raw)
    {
        var json = new Json();
        if (json.Parse(raw) != Error.Ok) return null;

        var data  = json.Data.AsGodotDictionary();
        var props = new Properties();

        if (data.TryGetValue("max_health",     out var hp)     ) props.Health(hp.AsSingle());
        if (data.TryGetValue("move_speed",     out var spd)    ) props.Speed(spd.AsSingle());
        if (data.TryGetValue("script_path",    out var script) ) props.Script(script.AsString());
        if (data.TryGetValue("texture",        out var tex)    ) props.Texture(tex.AsString());
        if (data.TryGetValue("hostile",        out var hostile)) { if (hostile.AsBool()) props.Hostile(); }

        if (data.TryGetValue("collision_size", out var col))
            props.Collision(col.AsVector3());

        return new EntityDefinition(props);
    }
}