using Godot;
using VoxelGame.blocks;

namespace VoxelGame.client;

public static class CTEvaluator
{
    public static int Get4BitMask(Vector3I blockPos, Vector3I faceNormal, Chunk currentChunk, Block currentBlock)
    {
        int mask = 0;

        // 1. Determine local 2D "Up, Right, Down, Left" vectors relative to the face normal
        Vector3I nUp = GetFaceUpVector(faceNormal);
        Vector3I nRight = GetFaceRightVector(faceNormal);
        Vector3I nDown = -nUp;
        Vector3I nLeft = -nRight;

        // 2. Check the 4 adjacent neighbors on this face's plane
        if (ShouldConnect(blockPos + nUp, currentChunk, currentBlock))    mask |= 1;  // Bit 0
        if (ShouldConnect(blockPos + nRight, currentChunk, currentBlock)) mask |= 2;  // Bit 1
        if (ShouldConnect(blockPos + nDown, currentChunk, currentBlock))  mask |= 4;  // Bit 2
        if (ShouldConnect(blockPos + nLeft, currentChunk, currentBlock))  mask |= 8;  // Bit 3

        return mask;
    }

    private static bool ShouldConnect(Vector3I neighborPos, Chunk currentChunk, Block currentBlock)
    {
        Block neighbor = currentChunk.GetBlockAt(neighborPos);
        if (neighbor == null) return false;

        var config = currentBlock.BlockProperties.CTConfig;
        
        if (config.OnlyConnectToSelf)
        {
            return neighbor == currentBlock;
        }
        
        return neighbor == Blocks.Grass; 
    }

    private static Vector3I GetFaceUpVector(Vector3I normal)
    {
        // Top or Bottom face -> Up is Forward (North)
        if (normal.Y != 0) return Vector3I.Forward; 
        // Side faces -> Up is World Up (Y+)
        return Vector3I.Up; 
    }

    private static Vector3I GetFaceRightVector(Vector3I normal)
    {
        // Top face -> Right is Right (East)
        if (normal.Y > 0) return Vector3I.Right;
        // Bottom face -> Right is Left (West) to maintain wrapping continuity
        if (normal.Y < 0) return Vector3I.Left;
        // Side faces -> Right is the cross product of Up and Normal
        // Handled explicitly here for pure integer math performance:
        if (normal.X > 0) return Vector3I.Back;    // Looking East, Right is South
        if (normal.X < 0) return Vector3I.Forward; // Looking West, Right is North
        if (normal.Z > 0) return Vector3I.Right;   // Looking South, Right is East
        if (normal.Z < 0) return Vector3I.Left;    // Looking North, Right is West

        return Vector3I.Zero;
    }
}