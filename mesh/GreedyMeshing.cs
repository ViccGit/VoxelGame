using System;
using System.Collections.Generic;
using System.Linq;
using Godot;
using VoxelGame;
using VoxelGame.blocks;
using VoxelGame.client;

[GlobalClass]
public partial class GreedyMeshing : MeshingAlgorithm
{
    public GreedyMeshing()
    {
       Name = "GreedyMeshing";
    }

    public override void GenerateMesh(MeshingContext context, MeshData meshData, Vector3 worldOffset)
    {
       
       Vector3I localWorldOffset = new Vector3I(
          Mathf.FloorToInt(worldOffset.X),
          Mathf.FloorToInt(worldOffset.Y),
          Mathf.FloorToInt(worldOffset.Z)
       );

       int chunkSize = ChunkData.SIZE;
       var _blockRegistry = GameRegistry.Instance.BlockRegistry;
       var chunkManager = Main.Instance.CurrentWorld?.ChunkManager;
       
       int[] mask = new int[chunkSize * chunkSize];
       
       for (int b = 0; b < 2; b++)
       {
          for (int d = 0; d < 3; d++)
          {
             int u = (d + 1) % 3;
             int v = (d + 2) % 3;

             Vector3 pos = Vector3.Zero;
             Vector3 q = Vector3.Zero;
             q[d] = 1;

             string faceKey = GetFaceKey(d, b);

             Face face;
             if (d == 0) face = (b == 0) ? Face.LEFT : Face.RIGHT;
             else if (d == 1) face = (b == 0) ? Face.BOTTOM : Face.TOP;
             else face = (b == 0) ? Face.BACK : Face.FRONT;

             pos[d] = -1;
             while (pos[d] < chunkSize)
             {
                System.Array.Clear(mask, 0, mask.Length);
                int maskIndex = 0;
                pos[v] = 0;
                while (pos[v] < chunkSize)
                {
                   pos[u] = 0;
                   while (pos[u] < chunkSize)
                   {
                      int currentId = (pos[d] >= 0)
                         ? context.CenterChunk.GetBlockId((int)pos[0], (int)pos[1], (int)pos[2])
                         : ChunkData.AIR;
                      int compareId = (pos[d] < chunkSize - 1)
                         ? context.CenterChunk.GetBlockId((int)(pos[0] + q[0]), (int)(pos[1] + q[1]), (int)(pos[2] + q[2]))
                         : ChunkData.AIR;
                      
                      var worldCurrent = new Vector3I(
                         (int)localWorldOffset.X + (int)pos[0],
                         (int)localWorldOffset.Y + (int)pos[1],
                         (int)localWorldOffset.Z + (int)pos[2]);

                      Block currentBlock = _blockRegistry.GetBlockById(currentId);
                      Block compareBlock = _blockRegistry.GetBlockById(compareId);

                      int currentProcessed = ChunkData.AIR;
                      if (currentId != ChunkData.AIR)
                      {
                         if (currentBlock == null)
                         {
                            // Fallback: Registry hasn't tracked this item yet, default to rendering it
                            currentProcessed = currentId;
                         }
                         else
                         {
                            // If properties are missing or FullCube is true, treat as solid cube
                            bool isFullCube = currentBlock.BlockProperties == null || currentBlock.BlockProperties.IsFullCube;
                            currentProcessed = isFullCube ? currentId : ChunkData.AIR;
                         }
                      }

                      int compareProcessed = ChunkData.AIR;
                      if (compareId != ChunkData.AIR)
                      {
                         if (compareBlock == null)
                         {
                            compareProcessed = compareId;
                         }
                         else
                         {
                            bool isFullCube = compareBlock.BlockProperties == null || compareBlock.BlockProperties.IsFullCube;
                            compareProcessed = isFullCube ? compareId : ChunkData.AIR;
                         }
                      }
                      
                      if (chunkManager != null && chunkManager.IsBlockHidden(worldCurrent))
                         currentProcessed = ChunkData.AIR;

                      var worldCompare = worldCurrent + new Vector3I((int)q[0], (int)q[1], (int)q[2]);
                      if (chunkManager != null && chunkManager.IsBlockHidden(worldCompare))
                         compareProcessed = ChunkData.AIR;

                      if (b == 0)
                         mask[maskIndex] =
                            (currentProcessed == ChunkData.AIR && compareProcessed != ChunkData.AIR)
                               ? compareProcessed
                               : ChunkData.AIR;
                      else
                         mask[maskIndex] =
                            (currentProcessed != ChunkData.AIR && compareProcessed == ChunkData.AIR)
                               ? currentProcessed
                               : ChunkData.AIR;

                      maskIndex++;
                      pos[u]++;
                   }

                   pos[v]++;
                }

                pos[d]++;

                // --- MASK PROCESSING PASS ---
                for (int j = 0; j < chunkSize; j++)
                {
                   for (int i = 0; i < chunkSize;)
                   {
                      int currentMaskIndex = i + j * chunkSize;
                      int blockId = mask[currentMaskIndex];

                      if (blockId == ChunkData.AIR)
                      {
                         i++;
                         continue;
                      }

                      Block block = _blockRegistry.GetBlockById(blockId);
                      BlockModel model = block?.BlockProperties?.Model;
                      
                      int textureLayer = 0;
                      if (model != null && model.BakedFaces.TryGetValue(faceKey, out var quadList) &&
                          quadList.Count > 0)
                      {
                         textureLayer = (int)quadList[0].TextureLayer.X;
                      }
                      
                      Vector3I iNormal = GetNormalI(d, b);
                      Vector3I iu      = GetAxisI(u);
                      Vector3I iv      = GetAxisI(v);
                      
                      Vector3I startBlockPos = new Vector3I((int)pos[0], (int)pos[1], (int)pos[2]);
                      
                      if (b == 1) startBlockPos[d] -= 1;

                      startBlockPos[u] = i;
                      startBlockPos[v] = j;
                      
                      var (startAo0, startAo1, startAo2, startAo3) = GetFaceAO(context,startBlockPos, iNormal, iu, iv);
                      
                      int width = 1;
                      while (i + width < chunkSize && mask[currentMaskIndex + width] == blockId)
                      {
                         var checkPos = startBlockPos;
                         checkPos[u] = i + width;
                         var (a0, a1, a2, a3) = GetFaceAO(context,checkPos, iNormal, iu, iv);

                         if (a0 != startAo0 || a1 != startAo1 || a2 != startAo2 || a3 != startAo3)
                            break;

                         width++;
                      }
                      
                      int height = 1;
                      bool done = false;
                      while (height + j < chunkSize)
                      {
                         for (int k = 0; k < width; k++)
                         {
                            int targetMaskIndex = currentMaskIndex + k + (height * chunkSize);
                            if (mask[targetMaskIndex] != blockId) { done = true; break; }

                            var checkPos = startBlockPos;
                            checkPos[u] = i + k;
                            checkPos[v] = j + height;
                            var (a0, a1, a2, a3) = GetFaceAO(context, checkPos, iNormal, iu, iv);

                            if (a0 != startAo0 || a1 != startAo1 || a2 != startAo2 || a3 != startAo3)
                            { done = true; break; }
                         }
                         if (done) break;
                         height++;
                      }

                      Vector3 deltau = Vector3.Zero;
                      Vector3 deltav = Vector3.Zero;
                      deltau[u] = width;
                      deltav[v] = height;
                      pos[u] = i;
                      pos[v] = j;

                      AddGreedyFace(pos, deltau, deltav, b, face, textureLayer, 
                         width, height, meshData, context,
                         startAo0, startAo1, startAo2, startAo3);
                      
                      // Clear evaluated entries out of the mask using localized row stride math
                      for (int l = 0; l < height; l++)
                      {
                         for (int k = 0; k < width; k++)
                         {
                            mask[currentMaskIndex + k + (l * chunkSize)] = ChunkData.AIR;
                         }
                      }

                      i += width;
                   }
                }
             }
          }
       }

       RenderCustomModels(context, meshData, chunkManager, localWorldOffset, chunkSize);
    }

   private void RenderCustomModels(MeshingContext context, MeshData meshData, ChunkManager chunkManager, Vector3I worldOffset, int chunkSize) {
      var blockRegistry = GameRegistry.Instance.BlockRegistry;
      for (int x = 0; x < chunkSize; x++)
      {
         for (int y = 0; y < chunkSize; y++)
         {
            for (int z = 0; z < chunkSize; z++)
            {
               int blockId = context.CenterChunk.GetBlockId(x, y, z);
               if (blockId == ChunkData.AIR) continue;

               Block block = blockRegistry.GetBlockById(blockId);
               if (block == null || block.BlockProperties.IsFullCube) continue;

               BlockModel model = block.BlockProperties.Model;
               if (model == null) continue;

               Vector3 blockOffset = new Vector3(x, y, z);
               Vector3I blockPos = new Vector3I(x, y, z);

               // Iterate through the pre-packaged face groups
               foreach (var (faceName, quadList) in model.BakedFaces)
               {
                  Vector3 normal = GetNormalFromKey(faceName);
                  if (normal == Vector3.Zero) continue; // Fallback safety

                  Vector3I iNormal = new Vector3I((int)normal.X, (int)normal.Y, (int)normal.Z);
                  Vector3I neighborPos = blockPos + iNormal;

                  // Define the two 2D alignment axes (U and V) for the face to handle projection
                  Vector3I U = Vector3I.Zero;
                  Vector3I V = Vector3I.Zero;

                  if (faceName == "up" || faceName == "down")
                  {
                     U = Vector3I.Right; // (+X)
                     V = Vector3I.Back;  // (+Z)
                  }
                  else if (faceName == "east" || faceName == "west")
                  {
                     U = Vector3I.Up;    // (+Y)
                     V = Vector3I.Back;  // (+Z)
                  }
                  else // "north" or "south"
                  {
                     U = Vector3I.Right; // (+X)
                     V = Vector3I.Up;    // (+Y)
                  }

                  // 1. Compute AO for the 4 corners of this specific block face boundary
                  float ao00 = CalculateAO(context, neighborPos, -U, -V, -U - V);
                  float ao10 = CalculateAO(context, neighborPos,  U, -V,  U - V);
                  float ao01 = CalculateAO(context, neighborPos, -U,  V, -U + V);
                  float ao11 = CalculateAO(context, neighborPos,  U,  V,  U + V);

                  for (int i = 0; i < quadList.Count; i++)
                  {
                     BakedQuad quad = quadList[i];

                     // Loop through the 4 vertices of the quad
                     for (int vIdx = 0; vIdx < 4; vIdx++)
                     {
                        Vector3 localPos = quad.Vertices[vIdx];

                        // 2. Map the 3D vertex position to 2D face space [0.0 - 1.0] using Dot product
                        float uVal = localPos.Dot(new Vector3(U.X, U.Y, U.Z));
                        float vVal = localPos.Dot(new Vector3(V.X, V.Y, V.Z));

                        // Clamp safety for custom models slightly extending past bounds
                        uVal = Mathf.Clamp(uVal, 0f, 1f);
                        vVal = Mathf.Clamp(vVal, 0f, 1f);

                        // 3. Bilinear Interpolation of the corner values
                        float vertexAo = ao00 * (1f - uVal) * (1f - vVal) +
                                         ao10 * uVal * (1f - vVal) +
                                         ao01 * (1f - uVal) * vVal +
                                         ao11 * uVal * vVal;

                        // Pass the calculated vertexAo into your MeshData vertex setup
                        meshData.AddVertex(
                           localPos + blockOffset, 
                           quad.Normal, 
                           quad.UVs[vIdx], 
                           quad.TextureLayer, 
                           vertexAo
                        );
                     }

                     meshData.AddQuadIndices();
                  }
               }
            }
         }
      }
   }

   private void AddGreedyFace(Vector3 pos, Vector3 deltau, Vector3 deltav, int b, Face face,
      int textureLayer, int width, int height, MeshData meshData, MeshingContext context,
      float ao0, float ao1, float ao2, float ao3)
   {
      Vector3 normal = faceNormals[face];
      
      Vector3 v0 = pos;
      Vector3 v1 = pos + deltav;
      Vector3 v2 = pos + deltau + deltav;
      Vector3 v3 = pos + deltau;

      Vector2 layer = new Vector2(textureLayer, context.CenterChunk.GetBreakProgress((int)pos[0], (int)pos[1], (int)pos[2]));
      
      Vector2 uv0, uv1, uv2, uv3;
      switch (face)
      {
         case Face.LEFT:
            uv0 = new Vector2(0,      width);
            uv1 = new Vector2(height, width);
            uv2 = new Vector2(height, 0);
            uv3 = new Vector2(0,      0);
            break;

         case Face.RIGHT:
            uv0 = new Vector2(height, width);
            uv1 = new Vector2(0,      width);
            uv2 = new Vector2(0,      0);
            uv3 = new Vector2(height, 0);
            break;

         case Face.BOTTOM:
            uv0 = new Vector2(0,      width);
            uv1 = new Vector2(height, width);
            uv2 = new Vector2(height, 0);
            uv3 = new Vector2(0,      0);
            break;

         case Face.TOP:
            uv0 = new Vector2(0,      0);
            uv1 = new Vector2(height, 0);
            uv2 = new Vector2(height, width);
            uv3 = new Vector2(0,      width);
            break;
         
         case Face.FRONT:
            uv0 = new Vector2(0,     height);
            uv1 = new Vector2(0,     0);
            uv2 = new Vector2(width, 0);
            uv3 = new Vector2(width, height);
            break;

         default:
            uv0 = new Vector2(width, height);
            uv1 = new Vector2(width, 0);
            uv2 = new Vector2(0,     0);
            uv3 = new Vector2(0,     height);
            break;
      }

       bool flipDiagonal = (ao0 + ao2) < (ao1 + ao3);

       if (b == 1)
       {
           if (flipDiagonal)
           {
               meshData.AddVertex(v1, normal, uv1, layer, ao1);
               meshData.AddVertex(v2, normal, uv2, layer, ao2);
               meshData.AddVertex(v3, normal, uv3, layer, ao3);
               meshData.AddVertex(v0, normal, uv0, layer, ao0);
           }
           else
           {
               meshData.AddVertex(v0, normal, uv0, layer, ao0);
               meshData.AddVertex(v1, normal, uv1, layer, ao1);
               meshData.AddVertex(v2, normal, uv2, layer, ao2);
               meshData.AddVertex(v3, normal, uv3, layer, ao3);
           }
       }
       else
       {
           if (flipDiagonal)
           {
               meshData.AddVertex(v2, normal, uv2, layer, ao2);
               meshData.AddVertex(v1, normal, uv1, layer, ao1);
               meshData.AddVertex(v0, normal, uv0, layer, ao0);
               meshData.AddVertex(v3, normal, uv3, layer, ao3);
           }
           else
           {
               meshData.AddVertex(v3, normal, uv3, layer, ao3);
               meshData.AddVertex(v2, normal, uv2, layer, ao2);
               meshData.AddVertex(v1, normal, uv1, layer, ao1);
               meshData.AddVertex(v0, normal, uv0, layer, ao0);
           }
       }

       meshData.AddQuadIndices();
   }
    
    private string GetFaceKey(int d, int b)
    {
       if (d == 0) return (b == 0) ? "west"  : "east";
       if (d == 1) return (b == 0) ? "down"  : "up";
       return (b == 0) ? "north" : "south";
    }

    private Vector3 GetNormalFromKey(string key) => key switch
    {
       "up"    => Vector3.Up,
       "down"  => Vector3.Down,
       "east"  => Vector3.Right,
       "west"  => Vector3.Left,
       "north" => Vector3.Forward,
       "south" => Vector3.Back,
       _       => Vector3.Zero
    };
    
    private (float ao0, float ao1, float ao2, float ao3) GetFaceAO(
       MeshingContext context, Vector3I blockPos, Vector3I normal, Vector3I iu, Vector3I iv)
    {
       Vector3I facePos = blockPos + normal;

       float ao0 = CalculateAO(context, facePos, -iu, -iv, -iu - iv);
       float ao1 = CalculateAO(context, facePos, -iu,  iv, -iu + iv);
       float ao2 = CalculateAO(context, facePos,  iu,  iv,  iu + iv);
       float ao3 = CalculateAO(context, facePos,  iu, -iv,  iu - iv);

       return (ao0, ao1, ao2, ao3);
    }
   
    
    public static float CalculateAO(MeshingContext context, Vector3I localPos, Vector3I edge1, Vector3I edge2, Vector3I corner)
    {
       int e1 = SampleBlock(context, localPos + edge1) ? 1 : 0;
       int e2 = SampleBlock(context, localPos + edge2) ? 1 : 0;
       int co = SampleBlock(context, localPos + corner) ? 1 : 0;

       if (e1 == 1 && e2 == 1) return 0.3f;

       int aoLevel = e1 + e2 + co;
       return 1f - (aoLevel * 0.3f); 
    }

    private static bool SampleBlock(MeshingContext context, Vector3I localPos)
    {
       int size = ChunkData.SIZE;

       // 1. Center Chunk (Inside bounds)
       if (localPos.X >= 0 && localPos.X < size &&
           localPos.Y >= 0 && localPos.Y < size &&
           localPos.Z >= 0 && localPos.Z < size)
       {
          return context.CenterChunk.GetBlockId(localPos.X, localPos.Y, localPos.Z) != ChunkData.AIR;
       }

       // 2. X-Axis (East / West)
       if (localPos.X >= size && context.EastChunk != null) 
          return context.EastChunk.GetBlockId(0, localPos.Y, localPos.Z) != ChunkData.AIR;
        
       if (localPos.X < 0 && context.WestChunk != null) 
          return context.WestChunk.GetBlockId(size - 1, localPos.Y, localPos.Z) != ChunkData.AIR;

       // 3. Y-Axis (Up / Down)
       if (localPos.Y >= size && context.UpChunk != null) 
          return context.UpChunk.GetBlockId(localPos.X, 0, localPos.Z) != ChunkData.AIR;
        
       if (localPos.Y < 0 && context.DownChunk != null) 
          return context.DownChunk.GetBlockId(localPos.X, size - 1, localPos.Z) != ChunkData.AIR;

       // 4. Z-Axis (South / North)
       // Note: In Godot, +Z is Back (South) and -Z is Forward (North)
       if (localPos.Z >= size && context.SouthChunk != null) 
          return context.SouthChunk.GetBlockId(localPos.X, localPos.Y, 0) != ChunkData.AIR;
        
       if (localPos.Z < 0 && context.NorthChunk != null) 
          return context.NorthChunk.GetBlockId(localPos.X, localPos.Y, size - 1) != ChunkData.AIR;

       // If out of bounds and the neighbor isn't loaded yet, treat it as empty air
       return false;
    }
    
    public static float CalculateGlobalAO(ChunkManager chunkManager, Vector3I globalNeighborPos, Vector3I edge1, Vector3I edge2, Vector3I corner)
    {
       int e1 = IsBlockSolid(chunkManager, globalNeighborPos + edge1) ? 1 : 0;
       int e2 = IsBlockSolid(chunkManager, globalNeighborPos + edge2) ? 1 : 0;
       int co = IsBlockSolid(chunkManager, globalNeighborPos + corner) ? 1 : 0;

       if (e1 == 1 && e2 == 1) return 0.3f;

       int aoLevel = e1 + e2 + co;
       return 1f - (aoLevel * 0.3f);
    }

    private static bool IsBlockSolid(ChunkManager chunkManager, Vector3I globalPos)
    {
       if (chunkManager == null) return false;
       var voxel = chunkManager.GetVoxel(globalPos);
       return voxel != null && voxel != Blocks.Air;
    }
    
    private Vector3I GetNormalI(int d, int b)
    {
       var n = Vector3I.Zero;
       n[d]  = b == 1 ? 1 : -1;
       return n;
    }

    private Vector3I GetAxisI(int axis) => axis switch
    {
       0 => new Vector3I(1, 0, 0),
       1 => new Vector3I(0, 1, 0),
       2 => new Vector3I(0, 0, 1),
       _ => Vector3I.Zero
    };
}