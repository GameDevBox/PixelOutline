using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

public static class VerifyOutlineAndWater
{
    static void ImportPixelSprite(string assetPath, float ppu = 32f, bool fullRect = true)
    {
        var imp = (TextureImporter)AssetImporter.GetAtPath(assetPath);
        imp.textureType = TextureImporterType.Sprite;
        imp.spriteImportMode = SpriteImportMode.Single;
        imp.spritePixelsPerUnit = ppu;
        imp.filterMode = FilterMode.Point;
        imp.textureCompression = TextureImporterCompression.Uncompressed;
        imp.mipmapEnabled = false;
        imp.sRGBTexture = true;

        var settings = new TextureImporterSettings();
        imp.ReadTextureSettings(settings);
        settings.spriteMeshType = fullRect ? SpriteMeshType.FullRect : SpriteMeshType.Tight;
        imp.SetTextureSettings(settings);
        imp.SaveAndReimport();
    }

    static void ImportNoise(string assetPath)
    {
        var imp = (TextureImporter)AssetImporter.GetAtPath(assetPath);
        imp.textureType = TextureImporterType.Default;
        imp.wrapMode = TextureWrapMode.Repeat;
        imp.filterMode = FilterMode.Point;
        imp.textureCompression = TextureImporterCompression.Uncompressed;
        imp.mipmapEnabled = false;
        imp.sRGBTexture = false;
        imp.SaveAndReimport();
    }

    static void EnsureWaterSortingLayerAndRenderer2D()
    {
        var tagManager = new SerializedObject(AssetDatabase.LoadAllAssetsAtPath("ProjectSettings/TagManager.asset")[0]);
        var layersProp = tagManager.FindProperty("m_SortingLayers");
        bool hasWater = false;
        int defaultUniqueId = 0;
        for (int i = 0; i < layersProp.arraySize; i++)
        {
            var el = layersProp.GetArrayElementAtIndex(i);
            string name = el.FindPropertyRelative("name").stringValue;
            int uid = el.FindPropertyRelative("uniqueID").intValue;
            if (name == "Default") defaultUniqueId = uid;
            if (name == "Water") hasWater = true;
        }
        if (!hasWater)
        {
            int idx = layersProp.arraySize;
            layersProp.InsertArrayElementAtIndex(idx);
            var el = layersProp.GetArrayElementAtIndex(idx);
            el.FindPropertyRelative("name").stringValue = "Water";
            el.FindPropertyRelative("uniqueID").intValue = 199887766;
            el.FindPropertyRelative("locked").boolValue = false;
            tagManager.ApplyModifiedProperties();
        }

        var r2dAsset = AssetDatabase.LoadAssetAtPath<Object>("Assets/Settings/Renderer2D.asset");
        var so = new SerializedObject(r2dAsset);
        so.FindProperty("m_UseCameraSortingLayersTexture").boolValue = true;
        so.FindProperty("m_CameraSortingLayersTextureBound").intValue = defaultUniqueId;
        so.FindProperty("m_CameraSortingLayerDownsamplingMethod").intValue = 0;
        so.ApplyModifiedProperties();
        EditorUtility.SetDirty(r2dAsset);
        AssetDatabase.SaveAssets();
    }

    public static void RunVerification()
    {
        ShaderUtil.allowAsyncCompilation = false;
        AssetDatabase.ImportAsset("Assets/Verify/PixelOutline.shader", ImportAssetOptions.ForceUpdate);
        AssetDatabase.ImportAsset("Assets/Verify/PixelWater.shader", ImportAssetOptions.ForceUpdate);
        AssetDatabase.ImportAsset("Packages/com.unity.render-pipelines.universal/Shaders/2D/Sprite-Unlit-Default.shader", ImportAssetOptions.ForceUpdate);
        AssetDatabase.Refresh();

        string outDir = Path.GetFullPath("../verify_shots");
        Directory.CreateDirectory(outDir);

        // --- TEST 1: PixelOutline (unpadded vs padded + hit flash via MaterialPropertyBlock) ---
        ImportPixelSprite("Assets/Verify/chest.png", 32f, true);
        ImportPixelSprite("Assets/Verify/chest_unpadded.png", 32f, true);
        ImportPixelSprite("Assets/Verify/slime.png", 32f, true);

        var outlineShader = Shader.Find("GameDevBox/PixelOutline");
        Debug.Log($"DIAG outlineShader={(outlineShader != null ? outlineShader.name : "NULL")} supported={outlineShader?.isSupported} err={ShaderUtil.ShaderHasError(outlineShader)}");
        foreach (var m in ShaderUtil.GetShaderMessages(outlineShader)) Debug.Log($"SHADER_MSG Outline: {m.severity} line {m.line}: {m.message} ({m.messageDetails})");
        var waterCheck = Shader.Find("GameDevBox/PixelWater");
        Debug.Log($"DIAG waterShader={(waterCheck != null ? waterCheck.name : "NULL")} supported={waterCheck?.isSupported} err={ShaderUtil.ShaderHasError(waterCheck)}");
        foreach (var m in ShaderUtil.GetShaderMessages(waterCheck)) Debug.Log($"SHADER_MSG Water: {m.severity} line {m.line}: {m.message} ({m.messageDetails})");
        Debug.Log($"DIAG chestSprite={AssetDatabase.LoadAssetAtPath<Sprite>("Assets/Verify/chest.png")} treeSprite={AssetDatabase.LoadAssetAtPath<Sprite>("Assets/Verify/pine_tree.png")}");
        var outlineMat = new Material(outlineShader);
        outlineMat.SetColor("_OutlineColor", new Color(1f, 0.85f, 0.2f, 1f));
        outlineMat.SetFloat("_Outline", 1f);
        outlineMat.SetFloat("_Flash", 0f);

        EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
        var camGo = new GameObject("Cam");
        var cam = camGo.AddComponent<Camera>();
        cam.orthographic = true;
        cam.orthographicSize = 0.9f;
        cam.clearFlags = CameraClearFlags.SolidColor;
        cam.backgroundColor = new Color32(0x16, 0x12, 0x1F, 255);
        camGo.transform.position = new Vector3(0, 0, -10);

        var left = new GameObject("Unpadded").AddComponent<SpriteRenderer>();
        left.sprite = AssetDatabase.LoadAssetAtPath<Sprite>("Assets/Verify/chest_unpadded.png");
        left.sharedMaterial = outlineMat;
        left.transform.position = new Vector3(-1.05f, 0, 0);

        var mid = new GameObject("Padded").AddComponent<SpriteRenderer>();
        mid.sprite = AssetDatabase.LoadAssetAtPath<Sprite>("Assets/Verify/chest.png");
        mid.sharedMaterial = outlineMat;
        mid.transform.position = new Vector3(0f, 0, 0);

        var right = new GameObject("FlashedSlime").AddComponent<SpriteRenderer>();
        right.sprite = AssetDatabase.LoadAssetAtPath<Sprite>("Assets/Verify/slime.png");
        right.sharedMaterial = outlineMat;
        right.transform.position = new Vector3(1.05f, 0, 0);
        var mpb = new MaterialPropertyBlock();
        right.GetPropertyBlock(mpb);
        mpb.SetFloat("_Outline", 0f);
        mpb.SetFloat("_Flash", 1f);
        right.SetPropertyBlock(mpb);

        var rt1 = new RenderTexture(960, 540, 24) { filterMode = FilterMode.Point };
        cam.targetTexture = rt1;
        cam.Render();
        RenderTexture.active = rt1;
        var tex1 = new Texture2D(960, 540, TextureFormat.RGB24, false);
        tex1.ReadPixels(new Rect(0, 0, 960, 540), 0, 0);
        tex1.Apply();
        File.WriteAllBytes(Path.Combine(outDir, "verify_outline.png"), tex1.EncodeToPNG());
        RenderTexture.active = null;

        // --- TEST 2: PixelWater (_CameraSortingLayerTexture reflection + quantized wobble + foam) ---
        EnsureWaterSortingLayerAndRenderer2D();
        ImportPixelSprite("Assets/Verify/sky_dusk.png", 32f, true);
        ImportPixelSprite("Assets/Verify/shore_bank.png", 32f, true);
        ImportPixelSprite("Assets/Verify/pine_tree.png", 32f, true);
        ImportPixelSprite("Assets/Verify/lantern_post.png", 32f, true);
        ImportPixelSprite("Assets/Verify/water_quad.png", 32f, true);
        ImportNoise("Assets/Verify/noise128.png");

        var waterShader = Shader.Find("GameDevBox/PixelWater");
        var waterMat = new Material(waterShader);
        waterMat.SetTexture("_NoiseTex", AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/Verify/noise128.png"));

        EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
        var camGo2 = new GameObject("Cam2");
        var cam2 = camGo2.AddComponent<Camera>();
        cam2.orthographic = true;
        cam2.orthographicSize = 2.25f;
        cam2.clearFlags = CameraClearFlags.SolidColor;
        cam2.backgroundColor = new Color32(0x18, 0x16, 0x30, 255);
        camGo2.transform.position = new Vector3(0, 0, -10);

        float waterTopY = -0.35f;

        var sky = new GameObject("Sky").AddComponent<SpriteRenderer>();
        sky.sprite = AssetDatabase.LoadAssetAtPath<Sprite>("Assets/Verify/sky_dusk.png");
        sky.sortingLayerName = "Default";
        sky.sortingOrder = -10;
        sky.transform.position = new Vector3(0, waterTopY + 1.5f, 0);

        var bank = new GameObject("Bank").AddComponent<SpriteRenderer>();
        bank.sprite = AssetDatabase.LoadAssetAtPath<Sprite>("Assets/Verify/shore_bank.png");
        bank.sortingLayerName = "Default";
        bank.sortingOrder = 0;
        bank.transform.position = new Vector3(0, waterTopY + 0.25f, 0);

        float groundTop = waterTopY + 0.44f;
        foreach (float tx in new[] { -2.4f, -1.55f, 2.25f })
        {
            var tr = new GameObject("Tree").AddComponent<SpriteRenderer>();
            tr.sprite = AssetDatabase.LoadAssetAtPath<Sprite>("Assets/Verify/pine_tree.png");
            tr.sortingLayerName = "Default";
            tr.sortingOrder = 2;
            tr.transform.position = new Vector3(tx, groundTop + 0.72f, 0);
        }

        var lantern = new GameObject("Lantern").AddComponent<SpriteRenderer>();
        lantern.sprite = AssetDatabase.LoadAssetAtPath<Sprite>("Assets/Verify/lantern_post.png");
        lantern.sortingLayerName = "Default";
        lantern.sortingOrder = 3;
        lantern.transform.position = new Vector3(0.95f, groundTop + 0.72f, 0);

        var hero = new GameObject("Slime").AddComponent<SpriteRenderer>();
        hero.sprite = AssetDatabase.LoadAssetAtPath<Sprite>("Assets/Verify/slime.png");
        hero.sortingLayerName = "Default";
        hero.sortingOrder = 4;
        hero.transform.position = new Vector3(-0.25f, groundTop + 0.36f, 0);

        float waterH = 1.9f;
        var water = new GameObject("Water").AddComponent<SpriteRenderer>();
        water.sprite = AssetDatabase.LoadAssetAtPath<Sprite>("Assets/Verify/water_quad.png");
        water.sharedMaterial = waterMat;
        water.sortingLayerName = "Water";
        water.sortingOrder = 0;
        water.transform.localScale = new Vector3(8.0f, waterH, 1f);
        water.transform.position = new Vector3(0, waterTopY - waterH * 0.5f, 0);

        var rt2 = new RenderTexture(960, 540, 24) { filterMode = FilterMode.Point };
        cam2.targetTexture = rt2;
        cam2.Render();
        RenderTexture.active = rt2;
        var tex2 = new Texture2D(960, 540, TextureFormat.RGB24, false);
        tex2.ReadPixels(new Rect(0, 0, 960, 540), 0, 0);
        tex2.Apply();
        File.WriteAllBytes(Path.Combine(outDir, "verify_water.png"), tex2.EncodeToPNG());
        RenderTexture.active = null;

        Debug.Log("VERIFY_COMPLETE_2");
    }
}
