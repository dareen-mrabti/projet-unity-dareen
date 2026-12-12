using System;
using System.IO;
using System.Reflection;
using System.Runtime.InteropServices;
using UnityEditor;
using UnityEditor.Events;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

[InitializeOnLoad]
public static class ArtGalleryARSetup
{
    private const string LicenseKey =
        "ATbvVpv/////AAABmbAF3HDa6E0yk0S7FsmzXXggrX/agVspzeYH3eyUM8Le6Tfs8bkOMHCUrOr2M0E3jserbua4w2+Cgulec0rbWLSfqJDdts4icoDpU2QATiGCXauBJm/40zJ1nSIM78KHDBRamqE82bU7KHLUMprQTeemYPgk73QTIOUCyYL8QSC52lCxSRap33SZNLWR8clEvp8CvCgIyXt+3yqczlSvWgZYrdIigHvrbXsrti08gLaXG9YBKnfJtiCAbeIpJbPjxCZLuPSLyEQhLouREROuQmQdh3WlpIhide9x1FgUVjk+9JxWb6KxNhlyPB0mzuz776C6uPLB5nnlghOg/9HsiavW3QZMLMVyOC3Idm/TyQOZ";

    private const string DoneFlag = "Assets/Editor/ArtGalleryARSetup_v7.done";

    [DllImport("kernel32.dll", SetLastError = true, CharSet = CharSet.Unicode)]
    private static extern IntPtr LoadLibrary(string lpFileName);

    [DllImport("kernel32.dll", SetLastError = true, CharSet = CharSet.Unicode)]
    private static extern bool SetDllDirectory(string lpPathName);

    static ArtGalleryARSetup()
    {
        PreloadVuforiaDriver();
        EditorApplication.delayCall += TryAutoSetup;
    }

    private static void PreloadVuforiaDriver()
    {
#if UNITY_EDITOR_WIN
        try
        {
            string pkgCache = Path.GetFullPath(Path.Combine(Application.dataPath, "..", "Library", "PackageCache"));
            if (!Directory.Exists(pkgCache)) return;
            foreach (var dir in Directory.GetDirectories(pkgCache, "com.ptc.vuforia.engine*"))
            {
                string x64Dir = Path.Combine(dir, "Vuforia", "Plugins", "Windows", "x64");
                string driverPath = Path.Combine(x64Dir, "UnityDriver.dll");
                if (File.Exists(driverPath))
                {
                    SetDllDirectory(x64Dir);
                    LoadLibrary(driverPath);
                    break;
                }
            }
        }
        catch { }
#endif
    }

    private static void TryAutoSetup()
    {
        if (Application.isBatchMode || Application.isPlaying)
            return;
        if (File.Exists(DoneFlag))
            return;
        if (FindType("Vuforia.VuforiaBehaviour") == null)
            return;

        SetupScene();
    }

    [MenuItem("ARArtGallery/Configurer la Scène AR")]
    public static void SetupScene()
    {
        var vuforiaBehType = FindType("Vuforia.VuforiaBehaviour");
        if (vuforiaBehType == null)
        {
            Debug.LogError("[ARArtGallery] Vuforia Engine n'est pas encore chargé.");
            return;
        }

        // 1. Remove Main Camera if present
        var mainCam = GameObject.Find("Main Camera");
        if (mainCam != null && mainCam.GetComponent(vuforiaBehType) == null)
            Undo.DestroyObjectImmediate(mainCam);

        // 2. Ensure ARCamera exists
        if (UnityEngine.Object.FindFirstObjectByType(vuforiaBehType) == null)
            EditorApplication.ExecuteMenuItem("GameObject/Vuforia Engine/AR Camera");

        // 3. Configure License Key & Android Settings
        ConfigureLicenseKey();
        ConfigureAndroidPlayerSettings();

        // 4. Create AppManager + AudioSource + ArtGalleryManager
        var appManagerGO = GameObject.Find("AppManager") ?? new GameObject("AppManager");
        var audioSource = GetOrAdd<AudioSource>(appManagerGO);
        audioSource.playOnAwake = false;
        audioSource.volume = 1f;
        audioSource.spatialBlend = 0f;

        var manager = GetOrAdd<ArtGalleryManager>(appManagerGO);
        manager.audioSource = audioSource;
        manager.sounds = new AudioClip[3]
        {
            AssetDatabase.LoadAssetAtPath<AudioClip>("Assets/Sounds/MonaLisa.ogg"),
            AssetDatabase.LoadAssetAtPath<AudioClip>("Assets/Sounds/StarryNight.ogg"),
            AssetDatabase.LoadAssetAtPath<AudioClip>("Assets/Sounds/TheScream.ogg")
        };

        // 5. Setup UI Canvas + 3 Buttons + InfoText
        manager.infoText = SetupUI(manager);

        // 6. Setup 3 ImageTargets matching Vuforia Target Names:
        //    01_mona_lisa = Mona Lisa, 02_starry_night = The Starry Night, 03_the_scream = The Scream
        SetupImageTarget("ImageTarget_MonaLisa", "01_mona_lisa", 1.25f, new Vector3(-1.3f, 0f, 0f),
            "Assets/Models/MonaLisa/MonaLisa.obj", 0, manager);
        SetupImageTarget("ImageTarget_StarryNight", "02_starry_night", 1.25f, new Vector3(0f, 0f, 0f),
            "Assets/Models/StarryNight/StarryNight.obj", 1, manager);
        SetupImageTarget("ImageTarget_TheScream", "03_the_scream", 1.25f, new Vector3(1.3f, 0f, 0f),
            "Assets/Models/TheScream/TheScream.obj", 2, manager);

        EditorUtility.SetDirty(manager);
        EditorSceneManager.MarkSceneDirty(EditorSceneManager.GetActiveScene());
        EditorSceneManager.SaveOpenScenes();

        File.WriteAllText(DoneFlag, "Configured on " + DateTime.Now.ToString("O"));
        AssetDatabase.Refresh();
        Debug.Log("[ARArtGallery] Scène AR Art Gallery configurée avec succès !");
    }

    [MenuItem("ARArtGallery/Build Android APK")]
    public static void BuildAndroidAPK()
    {
        if (EditorUserBuildSettings.activeBuildTarget != BuildTarget.Android)
        {
            bool switched = EditorUserBuildSettings.SwitchActiveBuildTarget(BuildTargetGroup.Android, BuildTarget.Android);
            if (!switched)
            {
                EditorUtility.DisplayDialog("ARArtGallery", "Impossible de passer en mode Android.", "OK");
                return;
            }
        }

        ConfigureAndroidPlayerSettings();
        string outPath = Path.GetFullPath(Path.Combine(Application.dataPath, "..", "..", "AR_Art_Gallery_Dareen.apk"));
        var options = new BuildPlayerOptions
        {
            scenes = new[] { "Assets/Scenes/SampleScene.unity" },
            locationPathName = outPath,
            target = BuildTarget.Android,
            options = BuildOptions.None
        };
        var report = BuildPipeline.BuildPlayer(options);
        if (report.summary.result == UnityEditor.Build.Reporting.BuildResult.Succeeded)
        {
            EditorUtility.RevealInFinder(outPath);
            Debug.Log("[ARArtGallery] APK créé avec succès : " + outPath);
        }
        else
        {
            Debug.LogError("[ARArtGallery] Échec du build Android : " + report.summary.result);
        }
    }

    private static void ConfigureLicenseKey()
    {
        var cfgType = FindType("Vuforia.VuforiaConfiguration");
        if (cfgType == null) return;
        var instanceProp = cfgType.GetProperty("Instance", BindingFlags.Public | BindingFlags.Static);
        var cfgObj = instanceProp?.GetValue(null) as UnityEngine.Object;
        if (cfgObj == null) return;

        var so = new SerializedObject(cfgObj);
        var sp = so.FindProperty("vuforia.vuforiaLicenseKey");
        if (sp != null) sp.stringValue = LicenseKey;
        var sim = so.FindProperty("vuforia.maxSimultaneousImageTargets");
        if (sim != null) sim.intValue = 1;
        so.ApplyModifiedPropertiesWithoutUndo();
        EditorUtility.SetDirty(cfgObj);
        AssetDatabase.SaveAssets();
    }

    private static void ConfigureAndroidPlayerSettings()
    {
        PlayerSettings.companyName = "Dareen Mrabti";
        PlayerSettings.productName = "AR Art Gallery";
        PlayerSettings.SetApplicationIdentifier(UnityEditor.Build.NamedBuildTarget.Android, "com.DareenMrabti.ARArtGallery");
        PlayerSettings.SetScriptingBackend(UnityEditor.Build.NamedBuildTarget.Android, ScriptingImplementation.IL2CPP);
        PlayerSettings.Android.targetArchitectures = AndroidArchitecture.ARM64;
        PlayerSettings.Android.minSdkVersion = (AndroidSdkVersions)29;
        // Vuforia 11 crashes on some Android phones when Vulkan is enabled; force OpenGLES3
        PlayerSettings.SetUseDefaultGraphicsAPIs(BuildTarget.Android, false);
        PlayerSettings.SetGraphicsAPIs(BuildTarget.Android, new[] { UnityEngine.Rendering.GraphicsDeviceType.OpenGLES3 });
        EditorBuildSettings.scenes = new[] { new EditorBuildSettingsScene("Assets/Scenes/SampleScene.unity", true) };
        AssetDatabase.SaveAssets();
    }

    private static void SetupImageTarget(string goName, string targetName, float height, Vector3 pos, string modelPath, int index, ArtGalleryManager manager)
    {
        GameObject targetGO = GameObject.Find(goName);
        if (targetGO == null)
        {
            Selection.activeGameObject = null;
            EditorApplication.ExecuteMenuItem("GameObject/Vuforia Engine/Image Target");
            targetGO = Selection.activeGameObject ?? new GameObject(goName);
            targetGO.name = goName;
        }
        targetGO.transform.position = pos;
        targetGO.transform.rotation = Quaternion.identity;
        targetGO.transform.localScale = Vector3.one;

        var itType = FindType("Vuforia.ImageTargetBehaviour");
        if (itType != null)
        {
            var itComp = targetGO.GetComponent(itType);
            if (itComp != null)
            {
                var so = new SerializedObject(itComp);
                SetProp(so, "mDataSetPath", "Vuforia/AR_art_gallery.xml");
                SetProp(so, "mTrackableName", targetName);
                SetProp(so, "mAspectRatio", height);
                SetProp(so, "mWidth", 1f);
                SetProp(so, "mHeight", height);
                var typeProp = so.FindProperty("mImageTargetType");
                if (typeProp != null)
                {
                    if (typeProp.propertyType == SerializedPropertyType.Enum) typeProp.enumValueIndex = 0;
                    else if (typeProp.propertyType == SerializedPropertyType.Integer) typeProp.intValue = 0;
                }
                var initProp = so.FindProperty("mInitializedInEditor");
                if (initProp != null && initProp.propertyType == SerializedPropertyType.Boolean)
                    initProp.boolValue = true;
                so.ApplyModifiedPropertiesWithoutUndo();
                EditorUtility.SetDirty(itComp);
            }
        }

        var handler = targetGO.GetComponent<DefaultObserverEventHandler>();
        if (handler != null)
        {
            handler.StatusFilter = DefaultObserverEventHandler.TrackingStatusFilter.Tracked;
            while (handler.OnTargetFound.GetPersistentEventCount() > 0)
                UnityEventTools.RemovePersistentListener(handler.OnTargetFound, 0);
            while (handler.OnTargetLost.GetPersistentEventCount() > 0)
                UnityEventTools.RemovePersistentListener(handler.OnTargetLost, 0);

            UnityEventTools.AddIntPersistentListener(handler.OnTargetFound, manager.SelectArtwork, index);
            EditorUtility.SetDirty(handler);
        }

        string modelChildName = Path.GetFileNameWithoutExtension(modelPath) + "_Model";
        if (targetGO.transform.Find(modelChildName) == null)
        {
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(modelPath);
            if (prefab != null)
            {
                var inst = (GameObject)PrefabUtility.InstantiatePrefab(prefab, targetGO.transform);
                inst.name = modelChildName;
                inst.transform.localPosition = Vector3.zero;
                inst.transform.localRotation = Quaternion.identity;
                inst.transform.localScale = Vector3.one;
                if (inst.GetComponent<AutoRotate>() == null)
                    inst.AddComponent<AutoRotate>();
                EnsureUrpMaterials(inst);
            }
        }
    }

    private static void EnsureUrpMaterials(GameObject root)
    {
        var urpLit = Shader.Find("Universal Render Pipeline/Lit");
        if (urpLit == null) return;
        foreach (var r in root.GetComponentsInChildren<Renderer>(true))
        {
            foreach (var mat in r.sharedMaterials)
            {
                if (mat != null && mat.shader != null && mat.shader.name == "Standard")
                {
                    Texture tex = mat.GetTexture("_MainTex");
                    Color col = mat.HasProperty("_Color") ? mat.GetColor("_Color") : Color.white;
                    mat.shader = urpLit;
                    if (tex != null) mat.SetTexture("_BaseMap", tex);
                    mat.SetColor("_BaseColor", col);
                    EditorUtility.SetDirty(mat);
                }
            }
        }
    }

    private static Text SetupUI(ArtGalleryManager manager)
    {
        var es = UnityEngine.Object.FindFirstObjectByType<EventSystem>();
        if (es == null)
        {
            var esGO = new GameObject("EventSystem");
            esGO.AddComponent<EventSystem>();
            var inputModType = FindType("UnityEngine.InputSystem.UI.InputSystemUIInputModule");
            if (inputModType != null) esGO.AddComponent(inputModType);
            else esGO.AddComponent<StandaloneInputModule>();
        }

        var canvas = UnityEngine.Object.FindFirstObjectByType<Canvas>();
        GameObject canvasGO;
        if (canvas == null)
        {
            canvasGO = new GameObject("Canvas");
            canvas = canvasGO.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            var scaler = canvasGO.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920, 1080);
            scaler.matchWidthOrHeight = 0.5f;
            canvasGO.AddComponent<GraphicRaycaster>();
        }
        else canvasGO = canvas.gameObject;

        // Museum charcoal & gold top info panel
        var infoPanelTr = canvasGO.transform.Find("InfoPanel");
        GameObject infoPanel = infoPanelTr != null ? infoPanelTr.gameObject : new GameObject("InfoPanel");
        infoPanel.transform.SetParent(canvasGO.transform, false);
        var infoRect = GetOrAdd<RectTransform>(infoPanel);
        infoRect.anchorMin = new Vector2(0.08f, 0.80f);
        infoRect.anchorMax = new Vector2(0.92f, 0.96f);
        infoRect.offsetMin = Vector2.zero;
        infoRect.offsetMax = Vector2.zero;
        GetOrAdd<Image>(infoPanel).color = new Color(0.10f, 0.10f, 0.11f, 0.88f);

        var infoTextTr = infoPanel.transform.Find("InfoText");
        GameObject infoTextGO = infoTextTr != null ? infoTextTr.gameObject : new GameObject("InfoText");
        infoTextGO.transform.SetParent(infoPanel.transform, false);
        var txtRect = GetOrAdd<RectTransform>(infoTextGO);
        txtRect.anchorMin = new Vector2(0.03f, 0.1f);
        txtRect.anchorMax = new Vector2(0.97f, 0.9f);
        txtRect.offsetMin = Vector2.zero;
        txtRect.offsetMax = Vector2.zero;

        var uiText = GetOrAdd<Text>(infoTextGO);
        uiText.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
        uiText.text = "Scannez une œuvre (Mona Lisa, Starry Night ou The Scream) ou appuyez sur un bouton.";
        uiText.fontSize = 32;
        uiText.alignment = TextAnchor.MiddleCenter;
        uiText.horizontalOverflow = HorizontalWrapMode.Wrap;
        uiText.verticalOverflow = VerticalWrapMode.Overflow;
        uiText.color = new Color(0.96f, 0.92f, 0.82f, 1f);
        EditorUtility.SetDirty(uiText);

        var barTr = canvasGO.transform.Find("ButtonsPanel");
        GameObject barGO = barTr != null ? barTr.gameObject : new GameObject("ButtonsPanel");
        barGO.transform.SetParent(canvasGO.transform, false);
        var barRect = GetOrAdd<RectTransform>(barGO);
        barRect.anchorMin = new Vector2(0.10f, 0.04f);
        barRect.anchorMax = new Vector2(0.90f, 0.15f);
        barRect.offsetMin = Vector2.zero;
        barRect.offsetMax = Vector2.zero;
        var hlg = GetOrAdd<HorizontalLayoutGroup>(barGO);
        hlg.spacing = 30;
        hlg.childControlWidth = true;
        hlg.childControlHeight = true;
        hlg.childForceExpandWidth = true;
        hlg.childForceExpandHeight = true;

        CreateButton(barGO.transform, "Btn_MonaLisa", "Mona Lisa", 0, manager);
        CreateButton(barGO.transform, "Btn_StarryNight", "Starry Night", 1, manager);
        CreateButton(barGO.transform, "Btn_TheScream", "The Scream", 2, manager);

        return uiText;
    }

    private static void CreateButton(Transform parent, string goName, string label, int index, ArtGalleryManager manager)
    {
        var tr = parent.Find(goName);
        GameObject btnGO = tr != null ? tr.gameObject : new GameObject(goName);
        btnGO.transform.SetParent(parent, false);
        GetOrAdd<RectTransform>(btnGO);
        GetOrAdd<Image>(btnGO).color = new Color(0.76f, 0.60f, 0.28f, 0.95f);

        var btn = GetOrAdd<Button>(btnGO);
        while (btn.onClick.GetPersistentEventCount() > 0)
            UnityEventTools.RemovePersistentListener(btn.onClick, 0);
        UnityEventTools.AddIntPersistentListener(btn.onClick, manager.SelectArtwork, index);

        var txtTr = btnGO.transform.Find("Text");
        GameObject txtGO = txtTr != null ? txtTr.gameObject : new GameObject("Text");
        txtGO.transform.SetParent(btnGO.transform, false);
        var tRect = GetOrAdd<RectTransform>(txtGO);
        tRect.anchorMin = Vector2.zero;
        tRect.anchorMax = Vector2.one;
        tRect.offsetMin = Vector2.zero;
        tRect.offsetMax = Vector2.zero;

        var uiText = GetOrAdd<Text>(txtGO);
        uiText.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
        uiText.text = label;
        uiText.fontSize = 34;
        uiText.fontStyle = FontStyle.Bold;
        uiText.alignment = TextAnchor.MiddleCenter;
        uiText.color = new Color(0.08f, 0.08f, 0.09f, 1f);
        EditorUtility.SetDirty(uiText);
    }

    private static T GetOrAdd<T>(GameObject go) where T : Component
    {
        var c = go.GetComponent<T>();
        if (c == null) c = go.AddComponent<T>();
        return c;
    }

    private static void SetProp(SerializedObject so, string name, string val)
    {
        var p = so.FindProperty(name);
        if (p != null && p.propertyType == SerializedPropertyType.String) p.stringValue = val;
    }

    private static void SetProp(SerializedObject so, string name, float val)
    {
        var p = so.FindProperty(name);
        if (p != null && p.propertyType == SerializedPropertyType.Float) p.floatValue = val;
    }

    private static Type FindType(string fullName)
    {
        foreach (var asm in AppDomain.CurrentDomain.GetAssemblies())
        {
            var t = asm.GetType(fullName);
            if (t != null) return t;
        }
        return null;
    }
}
