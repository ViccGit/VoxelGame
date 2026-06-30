using Godot;
using VoxelGame.client;

public partial class Block : BlockDefinition
{
    public class Properties
    {
        
        public bool IsFullCube { get; set; } = true;
        public float Hardness { get; private set; } = 1.0f;
        public bool HasCollision { get; private set; } = true;
        public ConnectedTextureConfig CTConfig { get; private set; }
        
        public BlockModel Model { get; set; }

        public Properties Strength(float hardness)
        {
            Hardness = hardness;
            return this;
        }

        public Properties NotFullCube()
        {
            IsFullCube = false;
            return this;
        }

        public Properties NoCollision()
        {
            HasCollision = false;
            return this;
        }
        
        public Properties EnableCT(bool onlySelf = true)
        {
            CTConfig = new ConnectedTextureConfig {
                OnlyConnectToSelf = onlySelf
            };
            return this;
        }
        
        public class ConnectedTextureConfig
        {
            public bool OnlyConnectToSelf { get; set; } = true; 
        }
    }

    public Properties BlockProperties { get; private set; }

    public Block(Properties properties)
    {
        BlockProperties = properties;
    }
}