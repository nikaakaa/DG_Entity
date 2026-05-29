using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using Unity.Scenes;
using Unity.Scenes.Editor;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;

public static class MovePushDebugPlaytestSetup
{
    private const string BootstrapScenePath = "Assets/Scenes/BootStrap.unity";
    private const string DebugScenePath = "Assets/Scenes/Sandbox/MovePushDebug.unity";
    private const string PresentationSubScenePath = "Assets/Scenes/Sandbox/MovePushDebugPresentationSubScene.unity";
    private const string MaterialPath = "Assets/Game/Runtime/AOT/Presentation/Debug/MovePushDebugNode.mat";
    private const string PrefabPath = "Assets/Game/Runtime/AOT/Presentation/Debug/MovePushDebugNode.prefab";
    public static readonly Vector3 DebugCameraPosition = new Vector3(1.5f, 10f, 1.5f);
    public static readonly Vector3 DebugCameraEulerAngles = new Vector3(90f, 0f, 0f);
    public const float DebugCameraOrthographicSize = 5.5f;

    [MenuItem("DG Entity/Debug/Setup Move Push Playtest")]
    public static void Setup()
    {
        EnsureFolders();
        var nodePrefab = EnsureNodePrefab();
        EnsureBootstrapScene();
        EnsureDebugScene(nodePrefab);
        ConfigureBuildSettings();
        AssetDatabase.SaveAssets();
        AssetDatabase.Refresh();
        EditorSceneManager.OpenScene(BootstrapScenePath);
        Debug.Log("Move Push Playtest configured. Play BootStrap to load MovePushDebug.");
    }

    private static void EnsureFolders()
    {
        EnsureFolder("Assets/Scenes", "Sandbox");
        EnsureFolder("Assets/Game/Runtime/AOT/Presentation", "Debug");
    }

    private static void EnsureFolder(string parent, string name)
    {
        var path = parent + "/" + name;

        if (!AssetDatabase.IsValidFolder(path))
        {
            AssetDatabase.CreateFolder(parent, name);
        }
    }

    private static GameObject EnsureNodePrefab()
    {
        var material = AssetDatabase.LoadAssetAtPath<Material>(MaterialPath);

        if (material == null)
        {
            material = new Material(Shader.Find("Universal Render Pipeline/Lit") ?? Shader.Find("Standard"));
            material.name = "MovePushDebugNode";
            material.color = new Color(0.2f, 0.72f, 1f, 1f);
            AssetDatabase.CreateAsset(material, MaterialPath);
        }

        var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(PrefabPath);

        if (prefab != null)
        {
            return prefab;
        }

        var cube = GameObject.CreatePrimitive(PrimitiveType.Cube);
        cube.name = "MovePushDebugNode";
        cube.transform.localScale = new Vector3(0.82f, 0.18f, 0.82f);
        var renderer = cube.GetComponent<Renderer>();

        if (renderer != null)
        {
            renderer.sharedMaterial = material;
        }

        prefab = PrefabUtility.SaveAsPrefabAsset(cube, PrefabPath);
        Object.DestroyImmediate(cube);
        return prefab;
    }

    private static void EnsureBootstrapScene()
    {
        var scene = File.Exists(Path.Combine(Directory.GetCurrentDirectory(), BootstrapScenePath))
            ? EditorSceneManager.OpenScene(BootstrapScenePath)
            : EditorSceneManager.NewScene(NewSceneSetup.DefaultGameObjects, NewSceneMode.Single);

        var loaderObject = GameObject.Find("BootStrapLoader");

        if (loaderObject == null)
        {
            loaderObject = new GameObject("BootStrapLoader");
        }

        var loader = loaderObject.GetComponent<BootstrapSceneLoader>();

        if (loader == null)
        {
            loader = loaderObject.AddComponent<BootstrapSceneLoader>();
        }

        loader.TargetSceneName = "MovePushDebug";
        EditorSceneManager.SaveScene(scene, BootstrapScenePath);
    }

    private static void EnsureDebugScene(GameObject nodePrefab)
    {
        var scene = File.Exists(Path.Combine(Directory.GetCurrentDirectory(), DebugScenePath))
            ? EditorSceneManager.OpenScene(DebugScenePath)
            : EditorSceneManager.NewScene(NewSceneSetup.DefaultGameObjects, NewSceneMode.Single);

        EnsureCamera(scene);
        EnsureLight(scene);
        EnsureDebugConsole(scene);
        var presentationSubScene = EnsurePresentationSubScene(nodePrefab);
        EnsurePresentationSubSceneReference(presentationSubScene);
        RemoveLegacyMainSceneCatalog();
        EditorSceneManager.SaveScene(scene, DebugScenePath);
    }

    private static void EnsureCamera(Scene scene)
    {
        var cameraObject = FindRootObject(scene, "Main Camera");

        if (cameraObject == null)
        {
            cameraObject = new GameObject("Main Camera");
            SceneManager.MoveGameObjectToScene(cameraObject, scene);
        }

        var camera = cameraObject.GetComponent<Camera>();

        if (camera == null)
        {
            camera = cameraObject.AddComponent<Camera>();
        }

        if (cameraObject.GetComponent<AudioListener>() == null)
        {
            cameraObject.AddComponent<AudioListener>();
        }

        cameraObject.tag = "MainCamera";
        camera.transform.position = DebugCameraPosition;
        camera.transform.rotation = Quaternion.Euler(DebugCameraEulerAngles);
        camera.orthographic = true;
        camera.orthographicSize = DebugCameraOrthographicSize;
    }

    private static void EnsureLight(Scene scene)
    {
        var lightObject = FindRootObject(scene, "Directional Light");

        if (lightObject == null)
        {
            lightObject = new GameObject("Directional Light");
            SceneManager.MoveGameObjectToScene(lightObject, scene);
        }

        var light = lightObject.GetComponent<Light>();

        if (light == null)
        {
            light = lightObject.AddComponent<Light>();
        }

        light.type = LightType.Directional;
        light.transform.rotation = Quaternion.Euler(50f, 330f, 0f);
    }

    private static void EnsureDebugConsole(Scene scene)
    {
        var debugObject = FindRootObject(scene, "MovePushDebugConsole");

        if (debugObject == null)
        {
            debugObject = new GameObject("MovePushDebugConsole");
            SceneManager.MoveGameObjectToScene(debugObject, scene);
        }

        GameObjectUtility.RemoveMonoBehavioursWithMissingScript(debugObject);

        var worldEditor = debugObject.GetComponent<RuntimeWorldEditor>();

        if (worldEditor == null)
        {
            worldEditor = debugObject.AddComponent<RuntimeWorldEditor>();
        }

        worldEditor.DebugEnabled = true;
        worldEditor.GridPlane = RuntimeWorldEditorGridPlane.XZ;
        worldEditor.CellSize = 1f;
        worldEditor.LogInputDiagnostics = false;

        var playerControl = debugObject.GetComponent<MovePushDebugPlayerControl>();

        if (playerControl == null)
        {
            playerControl = debugObject.AddComponent<MovePushDebugPlayerControl>();
        }

        playerControl.DebugEnabled = true;
        playerControl.AutoFullTickAfterMove = true;
        playerControl.AutoRunPendingMovePushFullTicks = true;
        playerControl.PendingMovePushFullTickIntervalSeconds = 0.5f;
        playerControl.LogInputDiagnostics = false;
    }

    private static SceneAsset EnsurePresentationSubScene(GameObject nodePrefab)
    {
        var scene = EditorSceneManager.GetSceneByPath(PresentationSubScenePath);
        var openedForEdit = !scene.isLoaded;

        if (openedForEdit)
        {
            scene = File.Exists(Path.Combine(Directory.GetCurrentDirectory(), PresentationSubScenePath))
                ? EditorSceneManager.OpenScene(PresentationSubScenePath, OpenSceneMode.Additive)
                : EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Additive);
        }

        SubSceneInspectorUtility.SetSceneAsSubScene(scene);
        var previousActive = SceneManager.GetActiveScene();
        SceneManager.SetActiveScene(scene);
        EnsureCatalogInScene(scene, nodePrefab);
        EditorSceneManager.SaveScene(scene, PresentationSubScenePath);

        if (previousActive.IsValid())
        {
            SceneManager.SetActiveScene(previousActive);
        }

        if (openedForEdit)
        {
            EditorSceneManager.CloseScene(scene, true);
        }

        AssetDatabase.ImportAsset(PresentationSubScenePath);
        AssetDatabase.SaveAssets();
        return AssetDatabase.LoadAssetAtPath<SceneAsset>(PresentationSubScenePath);
    }

    private static void EnsureCatalogInScene(Scene scene, GameObject nodePrefab)
    {
        var catalogObject = FindRootObject(scene, "PresentationPrefabCatalog");

        if (catalogObject == null)
        {
            catalogObject = new GameObject("PresentationPrefabCatalog");
            SceneManager.MoveGameObjectToScene(catalogObject, scene);
        }

        var catalog = catalogObject.GetComponent<PresentationPrefabCatalogAuthoring>();

        if (catalog == null)
        {
            catalog = catalogObject.AddComponent<PresentationPrefabCatalogAuthoring>();
        }

        catalog.NodePresentationPrefab = nodePrefab;
        catalog.RelationPresentationPrefab = nodePrefab;

        var timingObject = FindRootObject(scene, "PresentationBodyAnimationTiming");

        if (timingObject == null)
        {
            timingObject = new GameObject("PresentationBodyAnimationTiming");
            SceneManager.MoveGameObjectToScene(timingObject, scene);
        }

        var timing = timingObject.GetComponent<PresentationBodyAnimationTimingAuthoring>();

        if (timing == null)
        {
            timing = timingObject.AddComponent<PresentationBodyAnimationTimingAuthoring>();
        }

        timing.SecondsPerTick = 0.02f;
        timing.TranslateDurationTicks = 6;
        timing.ReboundDurationTicks = 5;
        timing.ReboundDistanceCells = 0.25f;
    }

    private static void EnsurePresentationSubSceneReference(SceneAsset sceneAsset)
    {
        var activeScene = SceneManager.GetActiveScene();
        var subSceneObject = FindRootObject(activeScene, "MovePushDebugPresentationSubScene");

        if (subSceneObject == null)
        {
            subSceneObject = new GameObject("MovePushDebugPresentationSubScene");
            SceneManager.MoveGameObjectToScene(subSceneObject, activeScene);
        }

        var subScene = subSceneObject.GetComponent<SubScene>();

        if (subScene == null)
        {
            subScene = subSceneObject.AddComponent<SubScene>();
        }

        subScene.SceneAsset = sceneAsset;
        subScene.AutoLoadScene = true;
    }

    private static void RemoveLegacyMainSceneCatalog()
    {
        var activeScene = SceneManager.GetActiveScene();
        var catalogObject = FindRootObject(activeScene, "PresentationPrefabCatalog");

        if (catalogObject != null
            && catalogObject.GetComponent<PresentationPrefabCatalogAuthoring>() != null
            && catalogObject.transform.childCount == 0
            && catalogObject.GetComponents<Component>().Length <= 2)
        {
            Object.DestroyImmediate(catalogObject);
        }
    }

    private static GameObject FindRootObject(Scene scene, string name)
    {
        var roots = scene.GetRootGameObjects();

        for (int i = 0; i < roots.Length; i++)
        {
            if (roots[i].name == name)
            {
                return roots[i];
            }
        }

        return null;
    }

    private static void ConfigureBuildSettings()
    {
        EditorBuildSettings.scenes = new[]
        {
            new EditorBuildSettingsScene(BootstrapScenePath, true),
            new EditorBuildSettingsScene(DebugScenePath, true)
        };
    }
}
