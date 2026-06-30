using Godot;
using System;
using System.Collections.Generic;
using VoxelGame.client;

public static class BlockModelParser
{
    public static BlockModelData Parse(string resPath)
    {
        if (!FileAccess.FileExists(resPath))
        {
            GD.PrintErr($"Model file not found: {resPath}");
            return null;
        }

        // 1. Read the text from the file
        using var file = FileAccess.Open(resPath, FileAccess.ModeFlags.Read);
        string jsonText = file.GetAsText();

        // 2. Parse the text using Godot's JSON engine
        var json = new Json();
        Error error = json.Parse(jsonText);
        if (error != Error.Ok)
        {
            GD.PrintErr($"JSON Parse Error: {json.GetErrorMessage()} at line {json.GetErrorLine()}");
            return null;
        }

        // 3. Extract the root dictionary
        var rootDict = json.Data.AsGodotDictionary();
        var modelData = new BlockModelData();

        if (rootDict.ContainsKey("parent")) 
            modelData.Parent = rootDict["parent"].AsString();

        // 4. Parse Textures
        if (rootDict.ContainsKey("textures"))
        {
            var texDict = rootDict["textures"].AsGodotDictionary();
            foreach (var key in texDict.Keys)
            {
                modelData.Textures[key.AsString()] = texDict[key].AsString();
            }
        }

        // 5. Parse Cuboid Elements
        if (rootDict.ContainsKey("elements"))
        {
            var elementsArray = rootDict["elements"].AsGodotArray();
            foreach (var elemValue in elementsArray)
            {
                var elemDict = elemValue.AsGodotDictionary();
                var element = new ElementData
                {
                    Comment = elemDict.GetValueOrDefault("__comment", "").AsString(),
                    From = ParseFloatArray(elemDict["from"].AsGodotArray()),
                    To = ParseFloatArray(elemDict["to"].AsGodotArray())
                };

                // Parse individual faces for this element (up, down, north, etc.)
                var facesDict = elemDict["faces"].AsGodotDictionary();
                foreach (var faceKey in facesDict.Keys)
                {
                    var faceStr = faceKey.AsString();
                    var fDataDict = facesDict[faceKey].AsGodotDictionary();

                    var faceData = new FaceData
                    {
                        Texture = fDataDict["texture"].AsString(),
                        Rotation = (int)fDataDict.GetValueOrDefault("rotation", 0).AsInt64(),
                        Cullface = fDataDict.GetValueOrDefault("cullface", "").AsString()
                    };

                    if (fDataDict.ContainsKey("uv"))
                    {
                        faceData.Uv = ParseFloatArray(fDataDict["uv"].AsGodotArray());
                    }

                    element.Faces[faceStr] = faceData;
                }

                modelData.Elements.Add(element);
            }
        }

        return modelData;
    }

    // Helper method to extract float arrays from Variant arrays safely
    private static float[] ParseFloatArray(Godot.Collections.Array godotArray)
    {
        float[] arr = new float[godotArray.Count];
        for (int i = 0; i < godotArray.Count; i++)
        {
            arr[i] = (float)godotArray[i].AsDouble();
        }
        return arr;
    }
}