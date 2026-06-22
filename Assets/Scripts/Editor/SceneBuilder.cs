using System.Collections.Generic;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

/// <summary>
/// Editor-інструмент: Tools → Kabanchik → Build Scene
/// Будує реалістичну сцену сільської ферми з хатою, огорожею, інтер'єром, освітленням.
/// </summary>
public static class SceneBuilder
{
    // ── Матеріали ──────────────────────────────────────────────────────────────
    static Material matGrass, matGround, matPath;
    static Material matWood, matStone, matMetal;
    static Material matFoliage, matCabbage, matDirt, matHay;
    static Material matBarnDoor, matDoorFrame, matBarrel, matRoof;
    static Material matWindmillBlade;
    static Material matFenceClean, matFenceBroken, matFenceWeathered;
    static Material matMushroom1, matMushroom2, matMushroom3;
    static Material matHill, matCloud, matSun;

    // ── Точка входу ────────────────────────────────────────────────────────────
    [MenuItem("Tools/Kabanchik/Build Scene %#b")]
    public static void BuildScene()
    {
        if (!EditorUtility.DisplayDialog("Build Scene",
            "Це очистить поточну сцену і побудує сцену Kabanchik.\nПродовжити?", "Так", "Скасувати"))
            return;

        EnsureTag("Ground");
        EnsureTag("Player");
        ClearScene();
        CreateMaterials();
        CreateGround();           // зелена трава + бруд + доріжка
        CreateSkyAndLighting();   // 4 джерела світла + ambient
        CreateAtmosphere();       // туман + хмари + далекі пагорби + сонце
        CreateBarn();             // хата 8×7 + LOD + інтер'єр
        CreateWell();             // колодязь зліва від хати
        CreateCart();             // справжній 4-колісний віз праворуч
        CreateHayStacks();        // копиці сіна біля хати
        CreateWindmill();         // вітряк вдалині
        CreateFenceSections();    // огорожа замикає подвір'я + ворота
        CreateTrees();            // дерева поза подвір'ям
        CreateStorytellingProps();// бочки, лопата, ліхтар, знак, каміння, гриби
        CreateGrass();            // трава по всій зеленій зоні (ховає капусту)
        CreateCollectibles();     // 8 капуст розкидані по карті
        CreatePlayer();           // гравець поза воротами, дивиться на хату
        CreateUI();
        CreateGameManager();

        AssetDatabase.SaveAssets();
        AssetDatabase.Refresh();
        EditorSceneManager.SaveOpenScenes();

        EditorUtility.DisplayDialog("Готово!", "Сцена Kabanchik успішно побудована!", "OK");
        Debug.Log("[SceneBuilder] Scene built successfully.");
    }

    // ── Утиліти ────────────────────────────────────────────────────────────────

    static void EnsureTag(string tag)
    {
        var tagManager = new SerializedObject(
            AssetDatabase.LoadAllAssetsAtPath("ProjectSettings/TagManager.asset")[0]);
        var tagsProp = tagManager.FindProperty("tags");
        for (int i = 0; i < tagsProp.arraySize; i++)
            if (tagsProp.GetArrayElementAtIndex(i).stringValue == tag) return;
        tagsProp.InsertArrayElementAtIndex(tagsProp.arraySize);
        tagsProp.GetArrayElementAtIndex(tagsProp.arraySize - 1).stringValue = tag;
        tagManager.ApplyModifiedProperties();
    }

    static void ClearScene()
    {
        var all = new List<GameObject>(Object.FindObjectsByType<GameObject>());
        foreach (var go in all)
            if (go != null && go.scene.isLoaded)
                Object.DestroyImmediate(go);
    }

    // NewMat оновлює існуючий матеріал (GUID незмінний між білдами) або створює новий.
    static Material NewMat(string name, Color color, bool emission = false)
    {
        string path = $"Assets/Materials/{name}.mat";
        var mat = AssetDatabase.LoadAssetAtPath<Material>(path);
        if (mat == null)
        {
            mat = new Material(Shader.Find("Universal Render Pipeline/Lit"));
            mat.name = name;
            AssetDatabase.CreateAsset(mat, path);
        }
        var shader = Shader.Find("Universal Render Pipeline/Lit");
        if (shader != null) mat.shader = shader;
        mat.color = color;
        if (emission) { mat.EnableKeyword("_EMISSION"); mat.SetColor("_EmissionColor", color * 1.5f); }
        else            mat.DisableKeyword("_EMISSION");
        EditorUtility.SetDirty(mat);
        return mat;
    }

    static GameObject Prim(PrimitiveType type, string name, Vector3 pos, Vector3 scale,
                            Quaternion? rot = null, Material mat = null, Transform parent = null)
    {
        var go = GameObject.CreatePrimitive(type);
        go.name = name;
        go.transform.position = pos;
        go.transform.localScale = scale;
        if (rot.HasValue) go.transform.rotation = rot.Value;
        if (parent != null) go.transform.SetParent(parent, true);
        if (mat != null) go.GetComponent<Renderer>().sharedMaterial = mat;
        return go;
    }

    // ── Матеріали ─────────────────────────────────────────────────────────────

    static void CreateMaterials()
    {
        matGrass         = NewMat("Mat_Grass",           new Color(0.22f, 0.48f, 0.12f));
        matGround        = NewMat("Mat_Ground",          new Color(0.42f, 0.33f, 0.18f));
        matPath          = NewMat("Mat_Path",            new Color(0.30f, 0.22f, 0.10f));
        matWood          = NewMat("Mat_Wood",            new Color(0.60f, 0.40f, 0.18f));
        matStone         = NewMat("Mat_Stone",           new Color(0.55f, 0.52f, 0.48f));
        matMetal         = NewMat("Mat_Metal",           new Color(0.38f, 0.38f, 0.40f));
        matFoliage       = NewMat("Mat_Foliage",         new Color(0.15f, 0.48f, 0.10f));
        matCabbage       = NewMat("Mat_Cabbage",         new Color(0.10f, 0.68f, 0.18f));
        matDirt          = NewMat("Mat_Dirt",            new Color(0.38f, 0.28f, 0.14f));
        matHay           = NewMat("Mat_Hay",             new Color(0.88f, 0.74f, 0.22f));
        matWindmillBlade = NewMat("Mat_WindmillBlade",   new Color(0.75f, 0.65f, 0.45f));
        matBarnDoor      = NewMat("Mat_BarnDoor",        new Color(0.45f, 0.22f, 0.08f));
        matDoorFrame     = NewMat("Mat_DoorFrame",       new Color(0.28f, 0.16f, 0.06f));
        matBarrel        = NewMat("Mat_Barrel",          new Color(0.42f, 0.26f, 0.09f));
        matRoof          = NewMat("Mat_Roof",            new Color(0.32f, 0.18f, 0.08f));
        matFenceClean    = NewMat("Mat_Fence_Clean",     new Color(0.65f, 0.48f, 0.28f));
        matFenceBroken   = NewMat("Mat_Fence_Broken",    new Color(0.50f, 0.36f, 0.18f));
        matFenceWeathered= NewMat("Mat_Fence_Weathered", new Color(0.36f, 0.26f, 0.12f));
        matMushroom1     = NewMat("Mat_Mushroom_1",      new Color(0.85f, 0.15f, 0.10f));
        matMushroom2     = NewMat("Mat_Mushroom_2",      new Color(0.80f, 0.60f, 0.10f));
        matMushroom3     = NewMat("Mat_Mushroom_3",      new Color(0.55f, 0.38f, 0.22f));
        // Атмосфера
        matHill          = NewMat("Mat_Hill",             new Color(0.24f, 0.42f, 0.26f));
        matCloud         = NewMat("Mat_Cloud",            new Color(0.94f, 0.97f, 1.00f));
        matSun           = NewMat("Mat_Sun",              new Color(1.00f, 0.96f, 0.72f), emission: true);
        AssetDatabase.SaveAssets();
    }

    // ── Земля: зелена трава + бруд подвір'я + доріжка + грядки ─────────────

    static void CreateGround()
    {
        // Зелена трава — основа всієї сцени
        var grass = Prim(PrimitiveType.Cube, "Ground_Grass",
                         Vector3.zero, new Vector3(80f, 0.2f, 80f), mat: matGrass);
        grass.tag = "Ground";

        // Бруд всередині подвір'я (26×22 м)
        Prim(PrimitiveType.Cube, "Ground_FarmYard",
             new Vector3(0f, 0.06f, 0f), new Vector3(26f, 0.1f, 22f), mat: matGround);

        // Доріжка з воріт (Z=11) до дверей хати (Z=3.5)
        Prim(PrimitiveType.Cube, "Path_Yard",
             new Vector3(0f, 0.12f, 7.25f), new Vector3(2.6f, 0.08f, 7.5f), mat: matPath);
        Prim(PrimitiveType.Cube, "Path_Approach",
             new Vector3(0f, 0.12f, 12.25f), new Vector3(2.6f, 0.08f, 2.5f), mat: matPath);

        // Грядки (захід, поза парканом)
        for (int i = 0; i < 4; i++)
            Prim(PrimitiveType.Cube, $"GardenBed_W{i}",
                 new Vector3(-17f + i * 2.4f, 0.1f, 16.5f),
                 new Vector3(1.9f, 0.1f, 4.2f), mat: matDirt);

        // Грядки (схід, поза парканом)
        for (int i = 0; i < 3; i++)
            Prim(PrimitiveType.Cube, $"GardenBed_E{i}",
                 new Vector3(15.5f, 0.1f, 5.5f + i * 4.5f),
                 new Vector3(4.2f, 0.1f, 1.9f), mat: matDirt);
    }

    // ── Небо та освітлення (4 джерела) ───────────────────────────────────────

    static void CreateSkyAndLighting()
    {
        // 1. Сонце — тепле золоте годинне (38° кут, м'які тіні)
        var sunGo = new GameObject("Sun_Directional");
        var sun   = sunGo.AddComponent<Light>();
        sun.type          = LightType.Directional;
        sunGo.transform.rotation = Quaternion.Euler(38f, -22f, 0f);
        sun.intensity     = 1.5f;
        sun.color         = new Color(1f, 0.92f, 0.72f);
        sun.shadows       = LightShadows.Soft;
        sun.shadowStrength = 0.88f;
        sun.shadowBias    = 0.02f;
        GameObjectUtility.SetStaticEditorFlags(sunGo, StaticEditorFlags.ContributeGI);

        // 2. Ліхтар біля входу в хату
        var eLamp = new GameObject("Light_EntranceLamp");
        var lamp  = eLamp.AddComponent<Light>();
        lamp.type      = LightType.Point;
        eLamp.transform.position = new Vector3(0f, 3.2f, 2.8f);
        lamp.intensity = 4f;
        lamp.range     = 10f;
        lamp.color     = new Color(1f, 0.80f, 0.40f);
        lamp.shadows   = LightShadows.Soft;

        // 3. Інтер'єр хати (тепле жовте)
        var iLamp = new GameObject("Light_Interior");
        var iL    = iLamp.AddComponent<Light>();
        iL.type      = LightType.Point;
        iLamp.transform.position = new Vector3(0f, 3.0f, -1.5f);
        iL.intensity = 2.5f;
        iL.range     = 9f;
        iL.color     = new Color(1f, 0.85f, 0.52f);

        // 4. Spot — підсвічування фасаду комори (вимога ТЗ)
        // Позиція: попереду і зверху (Z=14, Y=10), спрямований вниз-назад на двері.
        var spotGo = new GameObject("Spot_Barn");
        var spot   = spotGo.AddComponent<Light>();
        spot.type      = LightType.Spot;
        spotGo.transform.position = new Vector3(0f, 10f, 14f);
        spotGo.transform.rotation = Quaternion.Euler(42f, 180f, 0f); // вниз на фасад
        spot.intensity   = 3.5f;
        spot.range       = 22f;
        spot.spotAngle   = 52f;
        spot.innerSpotAngle = 28f;
        spot.color       = new Color(1.00f, 0.95f, 0.78f); // тепле золоте
        spot.shadows     = LightShadows.Soft;
        spot.shadowStrength = 0.75f;

        // 5. Заповнювач (відбиття синього неба)
        var fillGo = new GameObject("Fill_Sky");
        var fill   = fillGo.AddComponent<Light>();
        fill.type      = LightType.Directional;
        fillGo.transform.rotation = Quaternion.Euler(32f, 158f, 0f);
        fill.intensity = 0.28f;
        fill.color     = new Color(0.55f, 0.72f, 1.0f);
        fill.shadows   = LightShadows.None;

        // Global Volume
        var volGo = new GameObject("GlobalVolume");
        var vol   = volGo.AddComponent<Volume>();
        vol.isGlobal = true;
        string profPath = "Assets/Settings/KabanchikVolumeProfile.asset";
        if (!System.IO.Directory.Exists("Assets/Settings"))
            System.IO.Directory.CreateDirectory("Assets/Settings");
        var profile = AssetDatabase.LoadAssetAtPath<VolumeProfile>(profPath);
        if (profile == null)
        {
            profile = ScriptableObject.CreateInstance<VolumeProfile>();
            AssetDatabase.CreateAsset(profile, profPath);
        }
        vol.sharedProfile = profile;

        RenderSettings.ambientMode         = AmbientMode.Trilight;
        RenderSettings.ambientSkyColor     = new Color(0.45f, 0.60f, 0.88f);
        RenderSettings.ambientEquatorColor = new Color(0.58f, 0.52f, 0.38f);
        RenderSettings.ambientGroundColor  = new Color(0.16f, 0.14f, 0.09f);
    }

    // ── Атмосфера: туман + сонце + хмари + далекі пагорби ────────────────────

    static void CreateAtmosphere()
    {
        // ── Туман (атмосферна серпанок, легкий) ───────────────────────────────
        RenderSettings.fog        = true;
        RenderSettings.fogColor   = new Color(0.68f, 0.78f, 0.90f);
        RenderSettings.fogMode    = FogMode.Exponential;
        RenderSettings.fogDensity = 0.0065f; // об'єкти за ~150 м зникають

        var root = new GameObject("Atmosphere");

        // ── Диск сонця (великий, далеко) ──────────────────────────────────────
        var sun = Prim(PrimitiveType.Sphere, "Sun_Disc",
                       new Vector3(-18f, 72f, -120f), new Vector3(14f, 14f, 14f),
                       mat: matSun, parent: root.transform);
        Object.DestroyImmediate(sun.GetComponent<SphereCollider>());

        // ── Хмари (плескаті сфери, різна висота й розмір) ────────────────────
        var clouds = new (Vector3 pos, Vector3 scale)[] {
            (new Vector3(-38f, 44f, -25f), new Vector3(22f, 4.5f, 13f)),
            (new Vector3( 18f, 50f, -35f), new Vector3(30f, 5.0f, 16f)),
            (new Vector3(-12f, 40f,  12f), new Vector3(18f, 3.5f, 11f)),
            (new Vector3( 48f, 46f,  -8f), new Vector3(24f, 4.0f, 14f)),
            (new Vector3(-58f, 48f,  22f), new Vector3(20f, 4.5f, 12f)),
            (new Vector3(  8f, 54f,  35f), new Vector3(26f, 4.5f, 15f)),
            (new Vector3(-28f, 42f, -50f), new Vector3(32f, 5.5f, 17f)),
            (new Vector3( 58f, 38f,  18f), new Vector3(16f, 3.0f,  9f)),
            (new Vector3(-48f, 36f, -15f), new Vector3(20f, 3.5f, 12f)),
            (new Vector3( 32f, 58f, -18f), new Vector3(28f, 5.0f, 16f)),
        };
        foreach (var (pos, scale) in clouds)
        {
            var c = Prim(PrimitiveType.Sphere, "Cloud", pos, scale, mat: matCloud, parent: root.transform);
            Object.DestroyImmediate(c.GetComponent<SphereCollider>());
        }

        // ── Суцільне кільце пагорбів навколо сцени — гарантоване перекриття ──
        // Кожен пагорб перекривається з сусідами ≥15 м щоб не було "вікон".
        // Y від'ємний → занурені в землю, видно тільки купол.
        var hills = new (Vector3 pos, Vector3 scale)[] {
            // N — великий центральний (покриває X від -50 до +54)
            (new Vector3(  2f, -8f, -76f), new Vector3(104f, 44f, 42f)),
            // NW — перекривається з N і W (покриває X від -78 до -6)
            (new Vector3(-42f, -7f, -64f), new Vector3(72f, 34f, 36f)),
            // NE — симетрично (покриває X від -2 до +78)
            (new Vector3( 40f, -7f, -62f), new Vector3(72f, 34f, 36f)),
            // NW→W перехід (X від -85 до -39, Z від -63 до -13)
            (new Vector3(-62f, -6f, -38f), new Vector3(46f, 28f, 52f)),
            // NE→E перехід (X від 39 до +85, Z від -61 до -11)
            (new Vector3( 62f, -6f, -36f), new Vector3(46f, 28f, 52f)),
            // W — вузький, довгий (X від -89 до -61, Z від -50 до +28)
            (new Vector3(-75f, -6f, -12f), new Vector3(28f, 30f, 78f)),
            (new Vector3(-72f, -5f,  38f), new Vector3(26f, 26f, 60f)),
            // E — симетрично
            (new Vector3( 75f, -6f, -10f), new Vector3(28f, 30f, 78f)),
            (new Vector3( 72f, -5f,  40f), new Vector3(26f, 26f, 60f)),
            // S
            (new Vector3(-40f, -5f,  66f), new Vector3(62f, 26f, 28f)),
            (new Vector3( 32f, -5f,  68f), new Vector3(58f, 28f, 28f)),
            // Далекий ряд (зникає у тумані, тло для N)
            (new Vector3(-16f, -3f, -94f), new Vector3(105f, 22f, 30f)),
            (new Vector3( 46f, -3f, -86f), new Vector3(82f, 18f, 28f)),
            (new Vector3(-64f, -3f, -84f), new Vector3(68f, 16f, 28f)),
        };
        foreach (var (pos, scale) in hills)
        {
            var h = Prim(PrimitiveType.Sphere, "Hill", pos, scale, mat: matHill, parent: root.transform);
            Object.DestroyImmediate(h.GetComponent<SphereCollider>());
        }
    }

    // ── Хата (hero prop, 8×7 м, LOD, інтер'єр) ──────────────────────────────
    //    Центр (0,0,0). Двері відкриваються на +Z (до гравця).
    //    МАТЕМАТИЧНО ТОЧНА геометрія — нуль зазорів у прорізі дверей.

    static void CreateBarn()
    {
        const float BW = 8f;    // ширина (X)
        const float BD = 7f;    // глибина (Z)
        const float BH = 4.5f;  // висота стін
        const float DW = 2.4f;  // ширина дверного прорізу
        const float DH = 3.2f;  // висота дверного прорізу
        const float WT = 0.25f; // товщина стін

        var barnRoot = new GameObject("Barn_HeroProp");

        var lod0 = new GameObject("LOD0");
        lod0.transform.SetParent(barnRoot.transform);

        float fZ = BD / 2f;   // передня грань Z = 3.5
        float bZ = -BD / 2f;  // задня грань   Z = -3.5
        float lX = -BW / 2f;  // ліва грань    X = -4
        float rX =  BW / 2f;  // права грань   X = 4

        // ── Передня стіна: два сегменти + верхній заповнювач (БЕЗ зазорів) ──
        float sideW = BW / 2f - DW / 2f;   // ширина бічного сегменту = 2.8 м
        float lCX   = lX + sideW / 2f;      // центр лівого сегменту  = -2.6
        Prim(PrimitiveType.Cube, "Wall_Front_L",
             new Vector3(lCX, BH / 2f, fZ),
             new Vector3(sideW, BH, WT), mat: matWood, parent: lod0.transform);
        Prim(PrimitiveType.Cube, "Wall_Front_R",
             new Vector3(-lCX, BH / 2f, fZ),
             new Vector3(sideW, BH, WT), mat: matWood, parent: lod0.transform);
        // Верхня ділянка над прорізом
        float topH = BH - DH;
        Prim(PrimitiveType.Cube, "Wall_Front_Top",
             new Vector3(0f, DH + topH / 2f, fZ),
             new Vector3(DW, topH, WT), mat: matWood, parent: lod0.transform);

        // ── Задня та бічні стіни ─────────────────────────────────────────────
        Prim(PrimitiveType.Cube, "Wall_Back",
             new Vector3(0f, BH / 2f, bZ),
             new Vector3(BW, BH, WT), mat: matWood, parent: lod0.transform);
        Prim(PrimitiveType.Cube, "Wall_Left",
             new Vector3(lX, BH / 2f, 0f),
             new Vector3(WT, BH, BD), mat: matWood, parent: lod0.transform);
        Prim(PrimitiveType.Cube, "Wall_Right",
             new Vector3(rX, BH / 2f, 0f),
             new Vector3(WT, BH, BD), mat: matWood, parent: lod0.transform);

        // ── Підлога ───────────────────────────────────────────────────────────
        Prim(PrimitiveType.Cube, "Floor",
             new Vector3(0f, 0.07f, 0f),
             new Vector3(BW - WT * 2f, 0.12f, BD - WT), mat: matWood, parent: lod0.transform);

        // ── Декоративні балки на фасаді — тільки на глухих секціях (НЕ в прорізі) ─
        // Якщо балка перекриває проріз дверей, вона фізично блокує гравця → лише sideW.
        float beamZ = fZ + WT * 0.5f;
        Prim(PrimitiveType.Cube, "Beam_Low_L",
             new Vector3(lCX,  0.72f,      beamZ),
             new Vector3(sideW, 0.14f, 0.12f), mat: matDoorFrame, parent: lod0.transform);
        Prim(PrimitiveType.Cube, "Beam_Low_R",
             new Vector3(-lCX, 0.72f,      beamZ),
             new Vector3(sideW, 0.14f, 0.12f), mat: matDoorFrame, parent: lod0.transform);
        Prim(PrimitiveType.Cube, "Beam_Mid_L",
             new Vector3(lCX,  BH * 0.56f, beamZ),
             new Vector3(sideW, 0.14f, 0.12f), mat: matDoorFrame, parent: lod0.transform);
        Prim(PrimitiveType.Cube, "Beam_Mid_R",
             new Vector3(-lCX, BH * 0.56f, beamZ),
             new Vector3(sideW, 0.14f, 0.12f), mat: matDoorFrame, parent: lod0.transform);

        // ── Дверна рамка (навколо прорізу, темніша деревина) ─────────────────
        float frX = DW / 2f + 0.13f;
        Prim(PrimitiveType.Cube, "DoorFrame_L",
             new Vector3(-frX, DH / 2f, fZ),
             new Vector3(0.26f, DH + 0.1f, WT + 0.14f), mat: matDoorFrame, parent: lod0.transform);
        Prim(PrimitiveType.Cube, "DoorFrame_R",
             new Vector3( frX, DH / 2f, fZ),
             new Vector3(0.26f, DH + 0.1f, WT + 0.14f), mat: matDoorFrame, parent: lod0.transform);
        Prim(PrimitiveType.Cube, "DoorFrame_Top",
             new Vector3(0f, DH + 0.13f, fZ),
             new Vector3(DW + 0.55f, 0.26f, WT + 0.14f), mat: matDoorFrame, parent: lod0.transform);

        // ── Дах (двосхилий, темний матеріал) ─────────────────────────────────
        float ridgeY = BH + 1.8f;
        float halfW  = BW / 2f;
        float rise   = ridgeY - BH;
        float slopeA = Mathf.Atan2(rise, halfW) * Mathf.Rad2Deg;
        float slopeL = Mathf.Sqrt(halfW * halfW + rise * rise) + 0.4f;

        Prim(PrimitiveType.Cube, "Roof_L",
             new Vector3(-halfW / 2f, BH + rise / 2f, 0f),
             new Vector3(slopeL, 0.28f, BD + 0.8f),
             Quaternion.Euler(0f, 0f, slopeA), matRoof, lod0.transform);
        Prim(PrimitiveType.Cube, "Roof_R",
             new Vector3( halfW / 2f, BH + rise / 2f, 0f),
             new Vector3(slopeL, 0.28f, BD + 0.8f),
             Quaternion.Euler(0f, 0f, -slopeA), matRoof, lod0.transform);
        // Гребінний брус
        Prim(PrimitiveType.Cube, "Roof_Ridge",
             new Vector3(0f, ridgeY + 0.12f, 0f),
             new Vector3(0.22f, 0.22f, BD + 1.0f), mat: matWood, parent: lod0.transform);
        // Фронтони — 4 поступово вужчих смуги апроксимують трикутник.
        // Кожна смуга шириною BW*(1-(k+0.5)/N) → верхні смуги вужчі за нахил даху.
        {
            int   N     = 4;
            float gStep = rise / N;
            for (int k = 0; k < N; k++)
            {
                float bandW  = BW * (1f - (k + 0.5f) / N);
                float centerY = BH + gStep * k + gStep * 0.5f;
                Prim(PrimitiveType.Cube, $"Gable_F_{k}",
                     new Vector3(0f, centerY, fZ),
                     new Vector3(bandW, gStep + 0.02f, WT), mat: matWood, parent: lod0.transform);
                Prim(PrimitiveType.Cube, $"Gable_B_{k}",
                     new Vector3(0f, centerY, bZ),
                     new Vector3(bandW, gStep + 0.02f, WT), mat: matWood, parent: lod0.transform);
            }
        }

        // ── Двері (Interactable) — петля зліва, відчиняються назовні ──────────
        var doorPivot = new GameObject("Door_Pivot");
        doorPivot.transform.SetParent(lod0.transform);
        doorPivot.transform.position = new Vector3(-DW / 2f + 0.04f, 0f, fZ);

        Prim(PrimitiveType.Cube, "Door_Mesh",
             Vector3.zero, new Vector3(DW - 0.08f, DH - 0.06f, 0.09f),
             mat: matBarnDoor, parent: doorPivot.transform)
            .transform.localPosition = new Vector3(DW / 2f, DH / 2f, 0f);

        Prim(PrimitiveType.Sphere, "Door_Handle",
             Vector3.zero, new Vector3(0.14f, 0.14f, 0.14f),
             mat: matMetal, parent: doorPivot.transform)
            .transform.localPosition = new Vector3(DW - 0.30f, DH / 2f, 0.10f);

        var dc = doorPivot.AddComponent<DoorController>();
        dc.hingePivot = doorPivot.transform;
        dc.openAngle  = -90f;

        // ── Інтер'єр ─────────────────────────────────────────────────────────
        AddBarnInterior(lod0.transform);

        // ── LOD1 — спрощена сітка БЕЗ BoxCollider ─────────────────────────────
        // LOD вимикає тільки Renderer. Без видалення колайдера він блокує вхід!
        var lod1 = new GameObject("LOD1");
        lod1.transform.SetParent(barnRoot.transform);
        var simple = Prim(PrimitiveType.Cube, "Barn_Simple",
             new Vector3(0f, BH / 2f, 0f), new Vector3(BW, BH, BD),
             mat: matWood, parent: lod1.transform);
        Object.DestroyImmediate(simple.GetComponent<BoxCollider>());

        var lodGrp = barnRoot.AddComponent<LODGroup>();
        lodGrp.SetLODs(new[] {
            new LOD(0.25f, lod0.GetComponentsInChildren<Renderer>()),
            new LOD(0.04f, lod1.GetComponentsInChildren<Renderer>()),
        });
        lodGrp.RecalculateBounds();

        GameObjectUtility.SetStaticEditorFlags(barnRoot,
            StaticEditorFlags.ContributeGI | StaticEditorFlags.OccludeeStatic);

        SavePrefab(barnRoot, "Environment");
    }

    static void AddBarnInterior(Transform parent)
    {
        // Тюки сіна у задньому лівому куті (стек 2 в висоту)
        Prim(PrimitiveType.Cube, "HayBale_1", new Vector3(-3.0f, 0.50f, -3.0f),
             new Vector3(1.0f, 1.0f, 0.85f), mat: matHay, parent: parent);
        Prim(PrimitiveType.Cube, "HayBale_2", new Vector3(-3.0f, 1.50f, -3.0f),
             new Vector3(1.0f, 1.0f, 0.85f), mat: matHay, parent: parent);
        Prim(PrimitiveType.Cube, "HayBale_3", new Vector3(-2.0f, 0.50f, -3.0f),
             new Vector3(1.0f, 1.0f, 0.85f), mat: matHay, parent: parent);
        // Тюк у задньому правому куті
        Prim(PrimitiveType.Cube, "HayBale_4", new Vector3(3.0f, 0.50f, -3.0f),
             new Vector3(1.0f, 1.0f, 0.85f), mat: matHay, parent: parent);

        // ── Годівниця (права стіна) ───────────────────────────────────────────
        Prim(PrimitiveType.Cube, "Trough_Bot", new Vector3( 3.40f, 0.38f, -1.2f),
             new Vector3(0.50f, 0.08f, 1.80f), mat: matWood, parent: parent);
        Prim(PrimitiveType.Cube, "Trough_SN",  new Vector3( 3.65f, 0.62f, -1.2f),
             new Vector3(0.08f, 0.52f, 1.80f), mat: matWood, parent: parent);
        Prim(PrimitiveType.Cube, "Trough_SF",  new Vector3( 3.15f, 0.62f, -1.2f),
             new Vector3(0.08f, 0.52f, 1.80f), mat: matWood, parent: parent);
        Prim(PrimitiveType.Cube, "Trough_E1",  new Vector3( 3.40f, 0.62f, -0.25f),
             new Vector3(0.50f, 0.52f, 0.08f), mat: matWood, parent: parent);
        Prim(PrimitiveType.Cube, "Trough_E2",  new Vector3( 3.40f, 0.62f, -2.15f),
             new Vector3(0.50f, 0.52f, 0.08f), mat: matWood, parent: parent);
        // Ніжки годівниці
        Prim(PrimitiveType.Cube, "Trough_Leg1", new Vector3(3.40f, 0.20f, -0.35f),
             new Vector3(0.35f, 0.40f, 0.08f), mat: matWood, parent: parent);
        Prim(PrimitiveType.Cube, "Trough_Leg2", new Vector3(3.40f, 0.20f, -2.05f),
             new Vector3(0.35f, 0.40f, 0.08f), mat: matWood, parent: parent);

        // ── Верстак (ліва стіна) ──────────────────────────────────────────────
        Prim(PrimitiveType.Cube, "Bench_Top", new Vector3(-3.6f, 0.95f, 1.5f),
             new Vector3(0.45f, 0.08f, 1.5f), mat: matWood, parent: parent);
        Prim(PrimitiveType.Cube, "Bench_LF",  new Vector3(-3.6f, 0.47f, 0.8f),
             new Vector3(0.08f, 0.95f, 0.08f), mat: matWood, parent: parent);
        Prim(PrimitiveType.Cube, "Bench_LB",  new Vector3(-3.6f, 0.47f, 2.2f),
             new Vector3(0.08f, 0.95f, 0.08f), mat: matWood, parent: parent);

        // ── Бочка всередині ───────────────────────────────────────────────────
        Prim(PrimitiveType.Cylinder, "Barrel_In",
             new Vector3(-2.8f, 0.50f, 1.8f),
             new Vector3(0.45f, 0.50f, 0.45f), mat: matBarrel, parent: parent);

        // ── Крокви (3 балки поперек хати — дають відчуття сараю) ────────────────
        for (int r = 0; r < 3; r++)
        {
            float rZ = -2.5f + r * 2.0f; // Z = -2.5, -0.5, 1.5
            Prim(PrimitiveType.Cube, "Rafter_" + r,
                 new Vector3(0f, 4.3f, rZ),
                 new Vector3(7.5f, 0.18f, 0.18f), mat: matDoorFrame, parent: parent);
        }
        // Підконькова балка (вздовж хати)
        Prim(PrimitiveType.Cube, "RidgeBeam",
             new Vector3(0f, 4.3f, -1f),
             new Vector3(0.18f, 0.18f, 6f), mat: matDoorFrame, parent: parent);

        // ── Ліхтар — прикріплений до центральної крокви ──────────────────────
        // Стрижень від крокви
        Prim(PrimitiveType.Cube, "LanternChain",
             new Vector3(0f, 4.0f, -0.5f),
             new Vector3(0.04f, 0.45f, 0.04f), mat: matMetal, parent: parent);
        // Корпус ліхтаря
        Prim(PrimitiveType.Cube, "LanternBody",
             new Vector3(0f, 3.72f, -0.5f),
             new Vector3(0.24f, 0.28f, 0.24f), mat: matMetal, parent: parent);
    }

    // ── Колодязь ──────────────────────────────────────────────────────────────

    static void CreateWell()
    {
        var root = new GameObject("Well");
        root.transform.position = new Vector3(-7f, 0f, 2f);

        Prim(PrimitiveType.Cylinder, "Base",
             new Vector3(-7f, 0.55f, 2f), new Vector3(1.4f, 0.55f, 1.4f), mat: matStone, parent: root.transform);
        Prim(PrimitiveType.Cylinder, "Inner_Wall",
             new Vector3(-7f, 0.80f, 2f), new Vector3(1.15f, 0.22f, 1.15f), mat: matStone, parent: root.transform);
        Prim(PrimitiveType.Cube, "Post_L",
             new Vector3(-7.62f, 1.75f, 2f), new Vector3(0.16f, 1.9f, 0.16f), mat: matWood, parent: root.transform);
        Prim(PrimitiveType.Cube, "Post_R",
             new Vector3(-6.38f, 1.75f, 2f), new Vector3(0.16f, 1.9f, 0.16f), mat: matWood, parent: root.transform);
        Prim(PrimitiveType.Cube, "Crossbar",
             new Vector3(-7f, 2.5f, 2f), new Vector3(1.4f, 0.12f, 0.12f), mat: matWood, parent: root.transform);
        Prim(PrimitiveType.Cylinder, "Roller",
             new Vector3(-7f, 2.32f, 2f),
             new Vector3(0.12f, 0.60f, 0.12f), Quaternion.Euler(0f, 0f, 90f), matMetal, root.transform);
        // Мінідах над колодязем
        Prim(PrimitiveType.Cube, "WellRoof_L",
             new Vector3(-7.58f, 3.0f, 2f),
             new Vector3(1.35f, 0.15f, 1.6f), Quaternion.Euler(0f, 0f, 30f), matWood, root.transform);
        Prim(PrimitiveType.Cube, "WellRoof_R",
             new Vector3(-6.42f, 3.0f, 2f),
             new Vector3(1.35f, 0.15f, 1.6f), Quaternion.Euler(0f, 0f, -30f), matWood, root.transform);

        var bc = root.AddComponent<BoxCollider>();
        bc.center = new Vector3(0f, 0.8f, 0f);
        bc.size   = new Vector3(1.5f, 1.6f, 1.5f);
        SavePrefab(root, "Environment");
    }

    // ── Справжній дерев'яний 4-колісний віз ──────────────────────────────────
    //    Позиція (8, 0, -3). Оглобні вказують у +Z (до гравця).
    //    Обертання Euler(0,0,90): вісь циліндра (local Y) → world -X.
    //    Для диска колеса: scale(radius, half_thickness, radius).

    static void CreateCart()
    {
        var root = new GameObject("Cart");
        root.transform.position = new Vector3(8f, 0f, -3f);

        var wheelRot = Quaternion.Euler(0f, 0f, 90f);
        // scale: x=radius у world YZ, y=пів-товщина вздовж world X, z=radius
        var wScale    = new Vector3(0.44f, 0.06f, 0.44f);
        float axleH   = 0.80f;     // пів-довжина осі → колеса на X = 8±0.80
        float axleY   = 0.44f;     // центр колеса = радіус (0.44 м від землі)
        float bodyY   = 0.56f;     // висота підлоги кузова
        float bL      = 2.80f;     // довжина кузова (Z)
        float bW      = 1.20f;     // ширина кузова  (X)
        float sH      = 0.34f;     // висота бортів
        float rx = 8f, rz = -3f;

        // Підлога кузова
        Prim(PrimitiveType.Cube, "Body_Floor",
             new Vector3(rx, bodyY, rz),
             new Vector3(bW, 0.14f, bL), mat: matWood, parent: root.transform);

        // Борти кузова
        float bSX = bW / 2f + 0.07f;
        float bSY = bodyY + 0.07f + sH / 2f;
        Prim(PrimitiveType.Cube, "Board_L",
             new Vector3(rx - bSX, bSY, rz),
             new Vector3(0.10f, sH, bL), mat: matWood, parent: root.transform);
        Prim(PrimitiveType.Cube, "Board_R",
             new Vector3(rx + bSX, bSY, rz),
             new Vector3(0.10f, sH, bL), mat: matWood, parent: root.transform);
        Prim(PrimitiveType.Cube, "Board_Back",
             new Vector3(rx, bSY, rz - bL / 2f - 0.06f),
             new Vector3(bW + 0.26f, sH, 0.10f), mat: matWood, parent: root.transform);

        // Осі (вздовж world X)
        float fAxZ = rz + 1.0f;
        float rAxZ = rz - 1.0f;
        var axSc   = new Vector3(0.04f, axleH, 0.04f);
        Prim(PrimitiveType.Cylinder, "Axle_F",
             new Vector3(rx, axleY, fAxZ), axSc, wheelRot, matMetal, root.transform);
        Prim(PrimitiveType.Cylinder, "Axle_R",
             new Vector3(rx, axleY, rAxZ), axSc, wheelRot, matMetal, root.transform);

        // Чотири колеса + маточини
        float[] azArr = { fAxZ, fAxZ, rAxZ, rAxZ };
        string[] wn   = { "FL", "FR", "RL", "RR" };
        float[] xOff  = { -axleH, axleH, -axleH, axleH };
        for (int i = 0; i < 4; i++)
        {
            float wx = rx + xOff[i];
            Prim(PrimitiveType.Cylinder, "Wheel_" + wn[i],
                 new Vector3(wx, axleY, azArr[i]), wScale, wheelRot, matWood, root.transform);
            Prim(PrimitiveType.Cylinder, "Hub_" + wn[i],
                 new Vector3(wx, axleY, azArr[i]),
                 new Vector3(0.10f, 0.08f, 0.10f), wheelRot, matMetal, root.transform);
        }

        // Оглобні (вздовж +Z, місце для коня)
        float shL  = 2.4f;
        float shMZ = fAxZ + shL / 2f;
        Prim(PrimitiveType.Cube, "Shaft_L",
             new Vector3(rx - 0.30f, axleY - 0.05f, shMZ),
             new Vector3(0.07f, 0.07f, shL), mat: matWood, parent: root.transform);
        Prim(PrimitiveType.Cube, "Shaft_R",
             new Vector3(rx + 0.30f, axleY - 0.05f, shMZ),
             new Vector3(0.07f, 0.07f, shL), mat: matWood, parent: root.transform);
        Prim(PrimitiveType.Cube, "Shaft_Bar",
             new Vector3(rx, axleY - 0.05f, fAxZ + shL),
             new Vector3(0.65f, 0.07f, 0.07f), mat: matWood, parent: root.transform);

        // Сіно у кузові
        Prim(PrimitiveType.Cube, "CartHay",
             new Vector3(rx, bodyY + 0.22f, rz),
             new Vector3(bW - 0.12f, 0.40f, bL - 0.2f), mat: matHay, parent: root.transform);

        var bc = root.AddComponent<BoxCollider>();
        bc.center = new Vector3(0f, bodyY / 2f, 0f);
        bc.size   = new Vector3(bW + 0.30f, bodyY + sH, bL);
        SavePrefab(root, "Environment");
    }

    // ── Копиці сіна ───────────────────────────────────────────────────────────

    static void CreateHayStacks()
    {
        var spots = new Vector3[] {
            new Vector3(4.8f, 0f, -0.8f),
            new Vector3(5.8f, 0f, -0.8f),
            new Vector3(5.3f, 0f, -2.0f),
        };
        for (int i = 0; i < spots.Length; i++)
        {
            var root = new GameObject("HayStack_" + (i + 1));
            root.transform.position = spots[i];
            Prim(PrimitiveType.Cube, "Hay",
                 spots[i] + Vector3.up * 0.55f,
                 new Vector3(1.1f, 1.1f, 0.9f), mat: matHay, parent: root.transform);
            root.AddComponent<BoxCollider>();
            if (i == 0) SavePrefab(root, "Environment");
        }
    }

    // ── Вітряк ────────────────────────────────────────────────────────────────

    static void CreateWindmill()
    {
        var root = new GameObject("Windmill");
        root.transform.position = new Vector3(-22f, 0f, -10f);

        Prim(PrimitiveType.Cylinder, "Tower_Base", new Vector3(-22f, 1.5f, -10f),
             new Vector3(1.5f, 1.5f, 1.5f), mat: matStone, parent: root.transform);
        Prim(PrimitiveType.Cylinder, "Tower_Top",  new Vector3(-22f, 4.5f, -10f),
             new Vector3(1.2f, 1.5f, 1.2f), mat: matStone, parent: root.transform);
        Prim(PrimitiveType.Cube,     "Cap",         new Vector3(-22f, 6.5f, -10f),
             new Vector3(1.6f, 0.9f, 1.6f), mat: matWood, parent: root.transform);

        var axle = new GameObject("Axle");
        axle.transform.position = new Vector3(-22f, 6.2f, -9.3f);
        axle.transform.SetParent(root.transform, true);

        for (int i = 0; i < 4; i++)
        {
            float a     = i * 90f;
            float aRad  = a * Mathf.Deg2Rad;
            var blade = Prim(PrimitiveType.Cube, "Blade_" + i,
                             Vector3.zero, new Vector3(0.18f, 2.5f, 0.10f),
                             Quaternion.Euler(0f, 0f, a), matWindmillBlade, axle.transform);
            blade.transform.localPosition = new Vector3(
                Mathf.Sin(aRad) * 1.25f, Mathf.Cos(aRad) * 1.25f, 0f);
        }

        var ro = axle.AddComponent<RotatingObject>();
        ro.rotationAxis  = Vector3.forward;
        ro.rotationSpeed = 30f;

        var bc = root.AddComponent<BoxCollider>();
        bc.center = new Vector3(0f, 3.5f, 0f);
        bc.size   = new Vector3(1.8f, 7f, 1.8f);
        SavePrefab(root, "Environment");
    }

    // ── Огорожа (замкнений периметр 26×22 м, ворота 6 м на півдні) ──────────

    static void CreateFenceSections()
    {
        var pClean     = BuildFenceSection("Fence_Clean",     matFenceClean);
        var pBroken    = BuildFenceSection("Fence_Broken",    matFenceBroken,    broken: true);
        var pWeathered = BuildFenceSection("Fence_Weathered", matFenceWeathered);

        // Північ: Z=-11, зліва направо (13 секцій → X=-13..13)
        PlaceFenceRow(pClean,     new Vector3(-13f, 0f, -11f), Vector3.right,   13);
        // Схід: X=13, з півдня на північ (11 секцій → Z=-11..12)
        PlaceFenceRow(pWeathered, new Vector3( 13f, 0f, -11f), Vector3.forward, 11);
        // Захід: X=-13, те саме
        PlaceFenceRow(pClean,     new Vector3(-13f, 0f, -11f), Vector3.forward, 11);
        // Південь-ліво: Z=11, X=-13..-3.6 (5 секцій)
        PlaceFenceRow(pBroken,    new Vector3(-13f, 0f,  11f), Vector3.right,    5);
        // Південь-право: Z=11, X=3..13 (5 секцій)
        PlaceFenceRow(pWeathered, new Vector3(  3f, 0f,  11f), Vector3.right,    5);

        // Ворота (стовпи + перекладини над проїздом)
        Prim(PrimitiveType.Cube, "GatePost_L",
             new Vector3(-3f, 1.5f, 11f), new Vector3(0.28f, 3.0f, 0.28f), mat: matDoorFrame);
        Prim(PrimitiveType.Cube, "GatePost_R",
             new Vector3( 3f, 1.5f, 11f), new Vector3(0.28f, 3.0f, 0.28f), mat: matDoorFrame);
        // Тільки верхня перекладина (Y=2.9) — нижня блокувала б гравця ростом 1.8 м
        Prim(PrimitiveType.Cube, "GateBar_Top",
             new Vector3(0f, 2.9f, 11f), new Vector3(6.3f, 0.20f, 0.20f), mat: matWood);
    }

    static GameObject BuildFenceSection(string name, Material mat, bool broken = false)
    {
        var root = new GameObject(name);
        Prim(PrimitiveType.Cube, "Post_L", new Vector3(-1f, 0.6f, 0f),
             new Vector3(0.15f, 1.2f, 0.15f), mat: mat, parent: root.transform);
        Prim(PrimitiveType.Cube, "Post_R", new Vector3( 1f, 0.6f, 0f),
             new Vector3(0.15f, 1.2f, 0.15f), mat: mat, parent: root.transform);
        Prim(PrimitiveType.Cube, "Rail_Top", new Vector3(0f, 0.92f, 0f),
             new Vector3(2f, 0.10f, 0.08f), mat: mat, parent: root.transform);
        if (!broken)
        {
            Prim(PrimitiveType.Cube, "Rail_Mid", new Vector3(0f, 0.63f, 0f),
                 new Vector3(2f, 0.10f, 0.08f), mat: mat, parent: root.transform);
            Prim(PrimitiveType.Cube, "Rail_Bot", new Vector3(0f, 0.35f, 0f),
                 new Vector3(2f, 0.10f, 0.08f), mat: mat, parent: root.transform);
        }
        var bc = root.AddComponent<BoxCollider>();
        bc.center = new Vector3(0f, 0.6f, 0f);
        bc.size   = new Vector3(2f, 1.2f, 0.2f);
        var prefab = SavePrefab(root, "Environment");
        Object.DestroyImmediate(root);
        return prefab;
    }

    static void PlaceFenceRow(GameObject prefab, Vector3 start, Vector3 dir, int count)
    {
        if (prefab == null) return;
        for (int i = 0; i < count; i++)
        {
            var inst = (GameObject)PrefabUtility.InstantiatePrefab(prefab);
            inst.transform.position = start + dir * (i * 2.1f) + Vector3.up * 0.1f;
            if (dir == Vector3.forward)
                inst.transform.rotation = Quaternion.Euler(0f, 90f, 0f);
            // Розпаковуємо → звичайний GameObject, матеріали в сцені, не через GUID
            PrefabUtility.UnpackPrefabInstance(inst, PrefabUnpackMode.Completely,
                InteractionMode.AutomatedAction);
        }
    }

    // ── Дерева ────────────────────────────────────────────────────────────────

    static void CreateTrees()
    {
        var spots = new Vector3[] {
            new Vector3(-18f, 0f,  5f),  new Vector3(-16f, 0f, 14f),
            new Vector3(-20f, 0f,-14f),  new Vector3( 18f, 0f,  9f),
            new Vector3( 20f, 0f, -6f),  new Vector3( 16f, 0f, 16f),
            new Vector3(-10f, 0f, 20f),  new Vector3(  6f, 0f, 22f),
            new Vector3(-22f, 0f,  2f),  new Vector3( 24f, 0f,-10f),
            new Vector3(-14f, 0f,-16f),  new Vector3(  8f, 0f,-18f),
        };
        foreach (var pos in spots)
        {
            float h    = 4.0f + (Mathf.Abs(pos.x * 0.3f) % 2.0f);
            var tree   = new GameObject("Tree");
            tree.transform.position = pos;
            Prim(PrimitiveType.Cylinder, "Trunk",
                 pos + Vector3.up * (h * 0.38f),
                 new Vector3(0.28f, h * 0.38f, 0.28f), mat: matWood, parent: tree.transform);
            Prim(PrimitiveType.Sphere, "Crown",
                 pos + Vector3.up * (h * 0.72f),
                 new Vector3(h * 0.48f, h * 0.52f, h * 0.48f), mat: matFoliage, parent: tree.transform);
            // Друга сфера на верхівці для об'єму
            Prim(PrimitiveType.Sphere, "Crown2",
                 pos + Vector3.up * (h * 0.92f),
                 new Vector3(h * 0.28f, h * 0.32f, h * 0.28f), mat: matFoliage, parent: tree.transform);
        }
    }

    // ── Storytelling деталі (5+ об'єктів — вимога ТЗ) ───────────────────────

    static void CreateStorytellingProps()
    {
        // 1. Бочки біля входу в хату
        CreateBarrel(new Vector3(-5.2f, 0f, 2.2f));
        CreateBarrel(new Vector3(-5.9f, 0f, 1.4f));
        CreateBarrel(new Vector3(-4.5f, 0f, 1.0f));

        // 2. Відро поруч із колодязем
        Prim(PrimitiveType.Cylinder, "Bucket",
             new Vector3(-7.9f, 0.32f, 3.2f),
             new Vector3(0.28f, 0.32f, 0.28f), mat: matMetal);

        // 3. Лопата біля правої стіни хати
        Prim(PrimitiveType.Cylinder, "Shovel_Handle",
             new Vector3(4.30f, 1.0f, 2.3f),
             new Vector3(0.05f, 1.0f, 0.05f),
             Quaternion.Euler(0f, 0f, -16f), matWood);
        Prim(PrimitiveType.Cube, "Shovel_Blade",
             new Vector3(4.65f, 2.05f, 2.3f),
             new Vector3(0.27f, 0.40f, 0.05f),
             Quaternion.Euler(0f, 0f, -16f), matMetal);

        // 4. Ліхтарний стовп біля воріт
        Prim(PrimitiveType.Cylinder, "LanternPost",
             new Vector3(3.5f, 1.5f, 9.8f),
             new Vector3(0.08f, 1.5f, 0.08f), mat: matMetal);
        Prim(PrimitiveType.Cube, "Lantern",
             new Vector3(3.5f, 3.2f, 9.8f),
             new Vector3(0.30f, 0.38f, 0.30f), mat: matMetal);
        var ll = new GameObject("LanternLight");
        ll.transform.position = new Vector3(3.5f, 3.0f, 9.8f);
        var llc = ll.AddComponent<Light>();
        llc.type      = LightType.Point;
        llc.intensity = 2.5f;
        llc.range     = 7f;
        llc.color     = new Color(1f, 0.85f, 0.42f);

        // 5. Вивіска біля воріт (FloatingLabel)
        Prim(PrimitiveType.Cube, "Sign_Post",
             new Vector3(-3.8f, 0.9f, 10.2f),
             new Vector3(0.10f, 1.8f, 0.10f), mat: matWood);
        var sb = Prim(PrimitiveType.Cube, "Sign_Board",
                      new Vector3(-3.8f, 1.9f, 10.2f),
                      new Vector3(1.1f, 0.48f, 0.07f), mat: matWood);
        sb.AddComponent<FloatingLabel>();

        // 6. Каміння (розкидане по подвір'ю)
        Prim(PrimitiveType.Sphere, "Rock_1", new Vector3( 2f, 0.14f, -1.5f), new Vector3(0.44f, 0.28f, 0.36f), mat: matStone);
        Prim(PrimitiveType.Sphere, "Rock_2", new Vector3(-2f, 0.10f,  5.5f), new Vector3(0.30f, 0.20f, 0.28f), mat: matStone);
        Prim(PrimitiveType.Sphere, "Rock_3", new Vector3( 6f, 0.12f,  6.5f), new Vector3(0.36f, 0.22f, 0.34f), mat: matStone);
        Prim(PrimitiveType.Sphere, "Rock_4", new Vector3(-9f, 0.14f, -4.5f), new Vector3(0.50f, 0.30f, 0.44f), mat: matStone);

        // 7. Гриби (vertex color — вимога бонус 2)
        CreateMushrooms();

        // 8. Поліно-запас біля лівої стіни
        for (int i = 0; i < 3; i++)
            Prim(PrimitiveType.Cylinder, "Log_" + i,
                 new Vector3(-4.5f + i * 0.4f, 0.18f, 2.3f),
                 new Vector3(0.18f, 0.65f, 0.18f),
                 Quaternion.Euler(90f, i * 25f, 0f), matWood);

        // 9. Пеньки поза парканом
        Prim(PrimitiveType.Cylinder, "Stump1",
             new Vector3(-17f, 0.28f, 1f),
             new Vector3(0.56f, 0.28f, 0.56f), mat: matWood);
        Prim(PrimitiveType.Cylinder, "Stump2",
             new Vector3( 17f, 0.28f, 4f),
             new Vector3(0.50f, 0.28f, 0.50f), mat: matWood);
    }

    static void CreateBarrel(Vector3 pos)
    {
        var root = new GameObject("Barrel");
        root.transform.position = pos;
        Prim(PrimitiveType.Cylinder, "Body",   pos + Vector3.up * 0.48f,
             new Vector3(0.48f, 0.48f, 0.48f), mat: matBarrel, parent: root.transform);
        // Металеві обручі
        Prim(PrimitiveType.Cylinder, "Hoop_T", pos + Vector3.up * 0.80f,
             new Vector3(0.52f, 0.04f, 0.52f), mat: matMetal, parent: root.transform);
        Prim(PrimitiveType.Cylinder, "Hoop_B", pos + Vector3.up * 0.20f,
             new Vector3(0.52f, 0.04f, 0.52f), mat: matMetal, parent: root.transform);
        root.AddComponent<CapsuleCollider>();
    }

    static void CreateMushrooms()
    {
        Material[] mats = { matMushroom1, matMushroom2, matMushroom3 };
        var spots = new Vector3[] {
            new Vector3(-8.2f, 0f, 6.0f),
            new Vector3(-9.1f, 0f, 5.4f),
            new Vector3(-7.6f, 0f, 6.8f),
        };
        for (int i = 0; i < spots.Length; i++)
        {
            var mr = new GameObject("Mushroom_" + (i + 1));
            mr.transform.position = spots[i];
            Prim(PrimitiveType.Cylinder, "Stem", spots[i] + Vector3.up * 0.15f,
                 new Vector3(0.05f, 0.15f, 0.05f), mat: matDirt, parent: mr.transform);
            Prim(PrimitiveType.Sphere,   "Cap",  spots[i] + Vector3.up * 0.35f,
                 new Vector3(0.25f, 0.15f, 0.25f), mat: mats[i], parent: mr.transform);
        }
    }

    // ── Густа хаотична трава (крок 1.5 м, 4 стебла, без колайдерів) ─────────
    // Без колайдерів трава не блокує гравця і не навантажує фізику.
    // Мікс висот: короткі пучки 0.10–0.28 м + середні 0.30–0.48 м + високі 0.50–0.65 м.

    static void CreateGrass()
    {
        const float STEP  = 1.5f;
        const float RANGE = 36.0f;

        var grassRoot = new GameObject("Grass_Root");

        for (float gx = -RANGE; gx <= RANGE; gx += STEP)
        {
            for (float gz = -RANGE; gz <= RANGE; gz += STEP)
            {
                // Подвір'я (бруд) — без трави
                if (gx > -14f && gx < 14f && gz > -12f && gz < 12f) continue;

                for (int t = 0; t < 4; t++)
                {
                    // Хаотичне зміщення ±0.6 м — сусідні пучки перекриваються
                    float ox = ((gx * 17.3f + gz * 11.7f + t * 31.1f) % (STEP * 0.82f)) - STEP * 0.41f;
                    float oz = ((gx *  7.9f + gz * 23.3f + t * 13.7f) % (STEP * 0.82f)) - STEP * 0.41f;

                    // Три зони висоти: 35% короткі, 45% середні, 20% високі
                    float hs = Mathf.Abs((gx * 5.3f + gz * 3.7f + t * 11.1f) % 1.0f);
                    float h;
                    if      (hs < 0.35f) h = 0.10f + hs * 0.54f;          // 0.10–0.29 м
                    else if (hs < 0.80f) h = 0.30f + (hs - 0.35f) * 0.4f; // 0.30–0.48 м
                    else                 h = 0.50f + (hs - 0.80f) * 0.75f; // 0.50–0.65 м

                    // Коротші = ширші (пучок), вищі = тонші (стебло)
                    float w = 0.085f - h * 0.07f;
                    if (w < 0.040f) w = 0.040f;

                    float tilt = 4f  + Mathf.Abs((gx + gz * 1.4f + t * 8.3f) % 24f);
                    float yRot = (gx * 13.1f + gz * 8.7f + t * 89.3f) % 360f;

                    var pos = new Vector3(gx + ox, h * 0.5f, gz + oz);
                    var go  = Prim(PrimitiveType.Cylinder, "Grass",
                                   pos, new Vector3(w, h * 0.5f, w),
                                   Quaternion.Euler(0f, yRot, tilt),
                                   matGrass, grassRoot.transform);
                    // Трава без колайдера — не блокує гравця, не впливає на фізику
                    Object.DestroyImmediate(go.GetComponent<CapsuleCollider>());
                }
            }
        }
    }

    // ── Капуста розкидана по всій карті (завдання — знайти!) ─────────────────

    static void CreateCollectibles()
    {
        var positions = new Vector3[] {
            // Грядки на заході (3 шт)
            new Vector3(-16.4f, 0.30f, 15.5f),
            new Vector3(-14.0f, 0.30f, 14.8f),
            new Vector3(-11.6f, 0.30f, 15.5f),
            // Схід (2 шт)
            new Vector3(15.5f, 0.30f,  5.5f),
            new Vector3(15.5f, 0.30f, 12.0f),
            // Всередині хати (1 шт — захована!)
            new Vector3(-1.5f, 0.22f, -2.5f),
            // За хатою (1 шт)
            new Vector3(-3.5f, 0.30f, -10.5f),
            // Поруч зі стовпом вітряка (1 шт)
            new Vector3(-21.5f, 0.30f, -9.0f),
        };
        var cabRoot = new GameObject("Collectibles_Root");
        foreach (var pos in positions)
        {
            var go = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            go.name = "Cabbage";
            go.transform.position   = pos;
            go.transform.localScale = new Vector3(0.42f, 0.36f, 0.42f);
            go.transform.SetParent(cabRoot.transform);
            go.GetComponent<Renderer>().sharedMaterial = matCabbage;
            var col = go.GetComponent<SphereCollider>();
            col.isTrigger = true;
            col.radius    = 1.2f;
            go.AddComponent<Collectible>();
        }
        SavePrefab(cabRoot, "Collectibles");
    }

    // ── Гравець (старт поза воротами, дивиться на хату) ──────────────────────

    static void CreatePlayer()
    {
        var player = new GameObject("Player");
        player.tag  = "Player";
        player.transform.position = new Vector3(0f, 0.5f, 13f);
        player.transform.rotation = Quaternion.Euler(0f, 180f, 0f);

        var cc = player.AddComponent<CharacterController>();
        cc.height = 1.8f;
        cc.center = new Vector3(0f, 0.9f, 0f);
        cc.radius = 0.3f;

        var camGo = new GameObject("PlayerCamera");
        camGo.transform.SetParent(player.transform);
        camGo.transform.localPosition = new Vector3(0f, 1.65f, 0f);

        var cam = camGo.AddComponent<Camera>();
        cam.fieldOfView   = 70f;
        cam.nearClipPlane = 0.05f;
        camGo.AddComponent<AudioListener>();
        camGo.AddComponent<UnityEngine.Rendering.Universal.UniversalAdditionalCameraData>();

        player.AddComponent<PlayerController>().cameraTransform = camGo.transform;

        var interact = player.AddComponent<InteractionSystem>();
        interact.cameraTransform     = camGo.transform;
        interact.interactionLayer    = ~0;
        interact.interactionDistance = 3f;
    }

    // ── UI Canvas ──────────────────────────────────────────────────────────────

    static void CreateUI()
    {
        var canvasGo = new GameObject("Canvas_UI");
        var canvas   = canvasGo.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 10;

        var scaler = canvasGo.AddComponent<UnityEngine.UI.CanvasScaler>();
        scaler.uiScaleMode         = UnityEngine.UI.CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920, 1080);
        scaler.matchWidthOrHeight  = 0.5f;

        canvasGo.AddComponent<UnityEngine.UI.GraphicRaycaster>();

        // ── HUD (ліворуч зверху) ──────────────────────────────────────────────
        var hud = Panel(canvasGo.transform, "HUD",
                        AMin(0,1), AMax(0,1), AP(20,-20), SD(260, 112),
                        new Color(0f, 0f, 0f, 0.50f));
        var timerTmp = Txt(hud.transform, "TimerText", "02:00", 40,
                           AMin(0,1), AMax(0,1), AP(14,-12), SD(232,50));
        timerTmp.fontStyle = TMPro.FontStyles.Bold;
        var collectiblesTmp = Txt(hud.transform, "CollectiblesText", "Капуста: 0/0", 26,
                                  AMin(0,1), AMax(0,1), AP(14,-66), SD(232,38));

        // ── Підказка взаємодії (знизу по центру) ─────────────────────────────
        var promptPanel = Panel(canvasGo.transform, "InteractionPromptRoot",
                                AMin(.5f,0), AMax(.5f,0), AP(0,55), SD(340,52),
                                new Color(0f, 0f, 0f, 0.60f));
        var promptTmp = Txt(promptPanel.transform, "InteractionPrompt", "[E] Взаємодіяти", 24,
                            Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
        promptTmp.alignment = TMPro.TextAlignmentOptions.Center;

        // ── Win Panel ─────────────────────────────────────────────────────────
        var winPanel = BuildResultPanel(canvasGo.transform, "WinPanel",
                                        new Color(0.02f, 0.28f, 0.04f, 0.97f),
                                        new Color(0.20f, 0.85f, 0.22f, 1f),
                                        "ПЕРЕМОГА!", new Color(0.72f, 1.00f, 0.30f),
                                        out var winTimeTmp,
                                        out var winBtn, "Грати знову",
                                        new Color(0.12f, 0.60f, 0.15f, 1f));

        // ── Lose Panel ────────────────────────────────────────────────────────
        var losePanel = BuildResultPanel(canvasGo.transform, "LosePanel",
                                         new Color(0.28f, 0.02f, 0.02f, 0.97f),
                                         new Color(0.90f, 0.18f, 0.10f, 1f),
                                         "ЧАС ВИЙШОВ!", new Color(1f, 0.62f, 0.30f),
                                         out _,
                                         out var loseBtn, "Спробувати знову",
                                         new Color(0.60f, 0.10f, 0.10f, 1f));

        winPanel.SetActive(false);
        losePanel.SetActive(false);

        // ── Start Menu (повноекранне) ─────────────────────────────────────────
        var startMenu = BuildStartMenu(canvasGo.transform);

        // ── Pause Menu (повноекранний оверлей) ────────────────────────────────
        var pauseMenu = BuildPauseMenu(canvasGo.transform);

        // ── UIManager ─────────────────────────────────────────────────────────
        var ui = canvasGo.AddComponent<UIManager>();
        ui.timerText             = timerTmp;
        ui.collectiblesText      = collectiblesTmp;
        ui.interactionPromptRoot = promptPanel;
        ui.interactionPrompt     = promptTmp;
        ui.winPanel              = winPanel;
        ui.winTimeText           = winTimeTmp;
        ui.winRestartButton      = winBtn;
        ui.losePanel             = losePanel;
        ui.loseRestartButton     = loseBtn;

        // ── MenuManager ───────────────────────────────────────────────────────
        var mm = canvasGo.AddComponent<MenuManager>();
        mm.startMenuPanel = startMenu;
        mm.pauseMenuPanel = pauseMenu;

        // ── EventSystem ───────────────────────────────────────────────────────
        var evGo = new GameObject("EventSystem");
        evGo.AddComponent<UnityEngine.EventSystems.EventSystem>();
        evGo.AddComponent<UnityEngine.EventSystems.StandaloneInputModule>();
    }

    // ── Стартове меню (фермерський темний дизайн) ────────────────────────────
    // Усі елементи — top-anchor (AMin(.5,1) AMax(.5,1)), pivot=(0.5,1).
    // anchoredPos.y = відстань від верху карточки (від'ємна = вниз).

    static GameObject BuildStartMenu(Transform canvasT)
    {
        var root = Panel(canvasT, "StartMenu",
                         Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero,
                         new Color(0.04f, 0.10f, 0.04f, 1f));

        // Верхня акцентна смуга
        Panel(root.transform, "TopStripe",
              AMin(0,1), AMax(1,1), AP(0, -4), SD(0, 8),
              new Color(0.28f, 0.72f, 0.14f, 1f));

        // Рамка карточки (border-ефект)
        var border = Panel(root.transform, "Card_Border",
                           AMin(.5f,.5f), AMax(.5f,.5f), AP(0, 20), SD(676, 542),
                           new Color(0.22f, 0.58f, 0.10f, 0.90f));

        // Внутрішня карточка
        var card = Panel(border.transform, "Card_Inner",
                         AMin(.5f,.5f), AMax(.5f,.5f), AP(0, 0), SD(660, 528),
                         new Color(0.07f, 0.17f, 0.07f, 0.98f));

        // ── Вертикальний стек від верху карточки (pivot top, anchor top) ──────
        // Y = відстань TOP елемента від TOP карточки (від'ємне = вниз)

        // Заголовок 1: "ЗНАЙДИ"  top=-18, h=92
        var t1 = Txt(card.transform, "Title1", "ЗНАЙДИ", 76,
                     AMin(.5f,1), AMax(.5f,1), AP(0,-18), SD(620, 92));
        t1.alignment = TMPro.TextAlignmentOptions.Center;
        t1.fontStyle = TMPro.FontStyles.Bold;
        t1.color     = Color.white;

        // Заголовок 2: "КАПУСТУ!"  top=-114, h=108  (18+92+4gap)
        var t2 = Txt(card.transform, "Title2", "КАПУСТУ!", 88,
                     AMin(.5f,1), AMax(.5f,1), AP(0,-114), SD(620, 108));
        t2.alignment = TMPro.TextAlignmentOptions.Center;
        t2.fontStyle = TMPro.FontStyles.Bold;
        t2.color     = new Color(0.72f, 0.98f, 0.22f);

        // Роздільник  top=-236  (114+108+14gap)
        Panel(card.transform, "Separator",
              AMin(.1f,1), AMax(.9f,1), AP(0,-236), SD(0, 3),
              new Color(0.30f, 0.72f, 0.14f, 0.80f));

        // Підзаголовок  top=-253  (236+3+14gap), h=36
        var sub = Txt(card.transform, "Subtitle", "Фермерська пригода", 26,
                      AMin(.5f,1), AMax(.5f,1), AP(0,-253), SD(580, 36));
        sub.alignment = TMPro.TextAlignmentOptions.Center;
        sub.fontStyle = TMPro.FontStyles.Italic;
        sub.color     = new Color(0.78f, 0.92f, 0.68f);

        // Опис  top=-299  (253+36+10gap), h=32
        var info = Txt(card.transform, "InfoText", "Збери всю капусту за 2 хвилини!", 22,
                       AMin(.5f,1), AMax(.5f,1), AP(0,-299), SD(580, 32));
        info.alignment = TMPro.TextAlignmentOptions.Center;
        info.color     = new Color(0.62f, 0.82f, 0.52f);

        // Кнопка ГРАТИ  top=-367  (299+32+36gap), h=76
        Btn(card.transform, "PlayButton", "ГРАТИ",
            AMin(.5f,1), AMax(.5f,1), AP(0,-367), SD(280, 76),
            new Color(0.82f, 0.65f, 0.08f), 34, Color.black);

        // Підказки  top=-463  (367+76+20gap), h=26
        var hints = Txt(card.transform, "HintsText",
                        "WASD — рух    E — взяти    Esc — пауза", 17,
                        AMin(.5f,1), AMax(.5f,1), AP(0,-463), SD(600, 26));
        hints.alignment = TMPro.TextAlignmentOptions.Center;
        hints.color     = new Color(0.50f, 0.70f, 0.42f);

        return root;
    }

    // ── Меню паузи ────────────────────────────────────────────────────────────
    // Усі елементи — top-anchor, без змішування з center-anchor.

    static GameObject BuildPauseMenu(Transform canvasT)
    {
        var root = Panel(canvasT, "PauseMenu",
                         Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero,
                         new Color(0f, 0f, 0f, 0.78f));

        // Рамка карточки
        var border = Panel(root.transform, "Pause_Border",
                           AMin(.5f,.5f), AMax(.5f,.5f), AP(0, 0), SD(404, 406),
                           new Color(0.28f, 0.72f, 0.14f, 0.85f));

        // Внутрішня карточка
        var card = Panel(border.transform, "Pause_Card",
                         AMin(.5f,.5f), AMax(.5f,.5f), AP(0, 0), SD(390, 392),
                         new Color(0.06f, 0.10f, 0.08f, 0.98f));

        // ── Вертикальний стек від верху ────────────────────────────────────
        // Заголовок  top=-16, h=78
        var title = Txt(card.transform, "PauseTitle", "ПАУЗА", 62,
                        AMin(.5f,1), AMax(.5f,1), AP(0,-16), SD(360, 78));
        title.alignment = TMPro.TextAlignmentOptions.Center;
        title.fontStyle = TMPro.FontStyles.Bold;
        title.color     = new Color(0.82f, 1.00f, 0.62f);

        // Роздільник  top=-100  (16+78+6gap)
        Panel(card.transform, "Pause_Sep",
              AMin(.1f,1), AMax(.9f,1), AP(0,-100), SD(0, 3),
              new Color(0.30f, 0.72f, 0.14f, 0.75f));

        // Продовжити  top=-118  (100+3+15gap), h=68
        Btn(card.transform, "ResumeButton", "Продовжити",
            AMin(.5f,1), AMax(.5f,1), AP(0,-118), SD(300, 68),
            new Color(0.14f, 0.54f, 0.16f), 26, Color.white);

        // Перезапустити  top=-200  (118+68+14gap), h=68
        Btn(card.transform, "PauseRestartButton", "Перезапустити",
            AMin(.5f,1), AMax(.5f,1), AP(0,-200), SD(300, 68),
            new Color(0.70f, 0.42f, 0.04f), 26, Color.white);

        // Вийти  top=-282  (200+68+14gap), h=68
        Btn(card.transform, "QuitButton", "Вийти",
            AMin(.5f,1), AMax(.5f,1), AP(0,-282), SD(300, 68),
            new Color(0.52f, 0.07f, 0.07f), 26, Color.white);

        return root;
    }

    // ── Win/Lose панель (уніфікована) ────────────────────────────────────────
    // Root = border-панель з акцентним кольором; UIManager отримує root —
    // SetActive(false) на root ховає і рамку, і вміст.

    static GameObject BuildResultPanel(Transform canvasT, string name,
        Color bgColor, Color accentColor, string titleText, Color titleColor,
        out TMPro.TextMeshProUGUI timeTmp,
        out UnityEngine.UI.Button restartBtn, string btnLabel, Color btnColor)
    {
        bool isWin = name == "WinPanel";
        int  h     = isWin ? 320 : 280;

        // Root = рамка (UIManager toggle-ить цю панель)
        var root = Panel(canvasT, name,
                         AMin(.5f,.5f), AMax(.5f,.5f), AP(0, 0), SD(454, h + 14),
                         accentColor);

        // Внутрішній фон (трохи менший → border-ефект)
        var inner = Panel(root.transform, name + "_Inner",
                          AMin(.5f,.5f), AMax(.5f,.5f), AP(0, 0), SD(440, h),
                          bgColor);

        // Заголовок
        var ttl = Txt(inner.transform, name + "Title", titleText, 54,
                      AMin(.5f,1), AMax(.5f,1), AP(0,-22), SD(400, 70));
        ttl.alignment = TMPro.TextAlignmentOptions.Center;
        ttl.fontStyle = TMPro.FontStyles.Bold;
        ttl.color     = titleColor;

        // Час (тільки для Win)
        timeTmp = null;
        if (isWin)
        {
            timeTmp = Txt(inner.transform, "WinTimeText", "Залишилось: 00:00", 24,
                          AMin(.5f,1), AMax(.5f,1), AP(0,-105), SD(400, 36));
            timeTmp.alignment = TMPro.TextAlignmentOptions.Center;
            timeTmp.color     = new Color(0.80f, 1.00f, 0.60f);
        }

        // Кнопка рестарту
        var btnGo = Btn(inner.transform, isWin ? "WinRestartButton" : "LoseRestartButton",
                        btnLabel,
                        AMin(.5f,0), AMax(.5f,0), AP(0, 26), SD(240, 60),
                        btnColor, 22, Color.white);
        restartBtn = btnGo.GetComponent<UnityEngine.UI.Button>();

        return root; // UIManager отримує root — SetActive ховає все разом
    }

    // ── Короткі alias-методи для чистоти коду ────────────────────────────────

    static Vector2 AMin(float x, float y) => new Vector2(x, y);
    static Vector2 AMax(float x, float y) => new Vector2(x, y);
    static Vector2 AP(float x, float y)   => new Vector2(x, y);
    static Vector2 SD(float x, float y)   => new Vector2(x, y);

    static Vector2 AutoPivot(Vector2 anchorMin, Vector2 anchorMax) =>
        new Vector2(
            Mathf.Approximately(anchorMin.x, anchorMax.x) ? anchorMin.x : 0.5f,
            Mathf.Approximately(anchorMin.y, anchorMax.y) ? anchorMin.y : 0.5f);

    static GameObject Panel(Transform parent, string name,
        Vector2 aMin, Vector2 aMax, Vector2 aPos, Vector2 size, Color color)
    {
        var go = new GameObject(name);
        go.transform.SetParent(parent, false);
        var rt = go.AddComponent<RectTransform>();
        rt.pivot            = AutoPivot(aMin, aMax);
        rt.anchorMin        = aMin; rt.anchorMax = aMax;
        rt.anchoredPosition = aPos; rt.sizeDelta = size;
        go.AddComponent<UnityEngine.UI.Image>().color = color;
        return go;
    }

    static TMPro.TextMeshProUGUI Txt(Transform parent, string name, string text, int fontSize,
        Vector2 aMin, Vector2 aMax, Vector2 aPos, Vector2 size)
    {
        var go = new GameObject(name);
        go.transform.SetParent(parent, false);
        var rt = go.AddComponent<RectTransform>();
        rt.pivot            = AutoPivot(aMin, aMax);
        rt.anchorMin        = aMin; rt.anchorMax = aMax;
        rt.anchoredPosition = aPos; rt.sizeDelta = size;
        var tmp = go.AddComponent<TMPro.TextMeshProUGUI>();
        tmp.text      = text;
        tmp.fontSize  = fontSize;
        tmp.color     = Color.white;
        tmp.alignment = TMPro.TextAlignmentOptions.MidlineLeft;
        return tmp;
    }

    static GameObject Btn(Transform parent, string name, string label,
        Vector2 aMin, Vector2 aMax, Vector2 aPos, Vector2 size,
        Color bgColor, int fontSize = 22, Color textColor = default)
    {
        var go = new GameObject(name);
        go.transform.SetParent(parent, false);
        var rt = go.AddComponent<RectTransform>();
        rt.pivot            = AutoPivot(aMin, aMax);
        rt.anchorMin        = aMin; rt.anchorMax = aMax;
        rt.anchoredPosition = aPos; rt.sizeDelta = size;
        go.AddComponent<UnityEngine.UI.Image>().color = bgColor;

        var btn = go.AddComponent<UnityEngine.UI.Button>();
        var cb = btn.colors;
        cb.highlightedColor = new Color(
            Mathf.Min(bgColor.r + 0.15f, 1f),
            Mathf.Min(bgColor.g + 0.15f, 1f),
            Mathf.Min(bgColor.b + 0.15f, 1f));
        cb.pressedColor = new Color(
            Mathf.Max(bgColor.r - 0.12f, 0f),
            Mathf.Max(bgColor.g - 0.12f, 0f),
            Mathf.Max(bgColor.b - 0.12f, 0f));
        btn.colors = cb;

        var lGo = new GameObject("Label");
        lGo.transform.SetParent(go.transform, false);
        var lrt = lGo.AddComponent<RectTransform>();
        lrt.anchorMin = Vector2.zero; lrt.anchorMax = Vector2.one;
        lrt.offsetMin = lrt.offsetMax = Vector2.zero;
        var tmp = lGo.AddComponent<TMPro.TextMeshProUGUI>();
        tmp.text      = label;
        tmp.fontSize  = fontSize;
        tmp.color     = textColor == default ? Color.white : textColor;
        tmp.fontStyle = TMPro.FontStyles.Bold;
        tmp.alignment = TMPro.TextAlignmentOptions.Center;

        return go;
    }

    // Зберігся старий CreateUIPanel/Text/Button — замінено на Panel/Txt/Btn вище

    // ── GameManager ────────────────────────────────────────────────────────────

    static void CreateGameManager()
    {
        var go = new GameObject("GameManager");
        go.AddComponent<GameManager>().timeLimit = 120f;
    }

    // ── Збереження Prefab (БЕЗ Connect — scene-objects залишаються GameObjects) ─

    static GameObject SavePrefab(GameObject go, string subfolder)
    {
        string path = $"Assets/Prefabs/{subfolder}/{go.name}.prefab";
        return PrefabUtility.SaveAsPrefabAsset(go, path);
    }
}
