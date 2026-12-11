using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

public static class BuildOutlineDemo
{
    const string Root = "Assets/Verify/";
    const string ScenePath = "Assets/Scenes/OutlineLab.unity";

    static Sprite Import(string file)
    {
        string path = Root + file + ".png";
        var importer = (TextureImporter)AssetImporter.GetAtPath(path);
        importer.textureType = TextureImporterType.Sprite;
        importer.spriteImportMode = SpriteImportMode.Single;
        importer.spritePixelsPerUnit = 32;
        importer.filterMode = FilterMode.Point;
        importer.wrapMode = TextureWrapMode.Clamp;
        importer.mipmapEnabled = false;
        importer.textureCompression = TextureImporterCompression.Uncompressed;
        var settings = new TextureImporterSettings();
        importer.ReadTextureSettings(settings);
        settings.spriteMeshType = SpriteMeshType.FullRect;
        importer.SetTextureSettings(settings);
        importer.SaveAndReimport();
        return AssetDatabase.LoadAssetAtPath<Sprite>(path);
    }

    static SpriteRenderer Place(string name, Sprite sprite, Material mat, int x, int y, int order = 0)
    {
        var renderer = new GameObject(name).AddComponent<SpriteRenderer>();
        renderer.transform.position = new Vector3(x / 32f, y / 32f, 0);
        renderer.sprite = sprite;
        renderer.sharedMaterial = mat;
        renderer.sortingOrder = order;
        return renderer;
    }

    static void Set(SpriteRenderer sprite, float outline, float flash, Color color)
    {
        var block = new MaterialPropertyBlock();
        block.SetFloat("_Outline", outline);
        block.SetFloat("_Flash", flash);
        block.SetColor("_OutlineColor", color);
        sprite.SetPropertyBlock(block);
    }

    public static void Build()
    {
        Directory.CreateDirectory("Assets/Scenes");
        var crop = Import("chest_unpadded");
        var pad = Import("chest");
        var slime = Import("slime_padded");
        var plinth = Import("dungeon-plinth");
        GraphicsSettings.defaultRenderPipeline = AssetDatabase.LoadAssetAtPath<UniversalRenderPipelineAsset>("Assets/Settings/UniversalRP.asset");

        var shader = Shader.Find("GameDevBox/PixelOutline");
        if (shader == null || !shader.isSupported || ShaderUtil.ShaderHasError(shader))
            throw new System.InvalidOperationException("Outline shader failed validation.");
        var shared = AssetDatabase.LoadAssetAtPath<Material>(Root + "OutlineLab.mat");
        if (shared == null)
        {
            shared = new Material(shader);
            AssetDatabase.CreateAsset(shared, Root + "OutlineLab.mat");
        }
        shared.SetFloat("_Outline", 0f);
        EditorUtility.SetDirty(shared);
        var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
        var camera = new GameObject("Pixel Camera").AddComponent<Camera>();
        camera.tag = "MainCamera";
        camera.transform.position = new Vector3(0, 0, -10);
        camera.orthographic = true;
        camera.orthographicSize = 45f / 32f;
        camera.clearFlags = CameraClearFlags.SolidColor;
        camera.backgroundColor = new Color32(31, 24, 49, 255);
        var pixel = camera.gameObject.AddComponent<PixelPerfectCamera>();
        pixel.assetsPPU = 32;
        pixel.refResolutionX = 160;
        pixel.refResolutionY = 90;
        pixel.cropFrame = PixelPerfectCamera.CropFrame.Windowbox;
        pixel.gridSnapping = PixelPerfectCamera.GridSnapping.UpscaleRenderTexture;

        var a = Place("Cropped Chest", crop, shared, -53, 3);
        var b = Place("Padded Chest", pad, shared, -18, 3);
        var c = Place("Hit Slime", slime, shared, 18, 3);
        var d = Place("Neighbor Slime", slime, shared, 53, 3);
        foreach (int x in new[] {-53, -18, 18, 53})
        {
            var floor = Place("Dungeon Plinth", plinth, shared, x, -11, -1);
            // Ensure the plinth is a separate material so the runtime controls do not outline it.
            var floorMat = AssetDatabase.LoadAssetAtPath<Material>(Root + "Plinth.mat");
            if (floorMat == null)
            {
                floorMat = new Material(shared);
                floorMat.SetFloat("_Outline", 0);
                AssetDatabase.CreateAsset(floorMat, Root + "Plinth.mat");
            }
            floor.sharedMaterial = floorMat;
        }
        new GameObject("Demo Controls").AddComponent<OutlineDemo>().Configure(a, b, c);
        EditorSceneManager.SaveScene(scene, ScenePath);
        EditorBuildSettings.scenes = new[] {new EditorBuildSettingsScene(ScenePath, true)};
        AssetDatabase.SaveAssets();

        // Capture at native texel resolution before integer upscaling for the video.
        pixel.enabled = false;
        camera.orthographicSize = 45f / 32f;
        var gold = new Color(1f, 0.81f, 0.17f);
        var mint = new Color(0.35f, 1f, 0.83f);
        string dir = Path.GetFullPath("../canvas/public/media");
        Directory.CreateDirectory(dir);
        Set(a, 0, 0, gold); Set(b, 0, 0, gold); Set(c, 0, 0, gold); Set(d, 0, 0, gold);
        Capture(camera, dir, "plain");
        Set(a, 1, 0, gold); Set(b, 1, 0, gold);
        Capture(camera, dir, "outline");
        Set(b, 1, 0, mint);
        Capture(camera, dir, "mint");
        Set(c, 0, 1, gold);
        Capture(camera, dir, "flash");
        Set(c, 0, 0, gold);
        Set(b, 1, 0, new Color(1f, 0.43f, 0.67f));
        Capture(camera, dir, "rose");
        Debug.Log("OUTLINE_LAB_OK");
    }

    static void Capture(Camera camera, string dir, string file)
    {
        var target = RenderTexture.GetTemporary(160, 90, 24);
        camera.targetTexture = target;
        var previous = RenderTexture.active;
        camera.Render();
        RenderTexture.active = target;
        var pixels = new Texture2D(160, 90, TextureFormat.RGB24, false);
        pixels.ReadPixels(new Rect(0, 0, 160, 90), 0, 0);
        pixels.Apply();
        File.WriteAllBytes(Path.Combine(dir, file + ".png"), pixels.EncodeToPNG());
        Object.DestroyImmediate(pixels);
        RenderTexture.active = previous;
        camera.targetTexture = null;
        RenderTexture.ReleaseTemporary(target);
    }
}

