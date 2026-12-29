using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering.Universal;

/// <summary>착지·반사 측정용 씬을 생성한다. 빌드 목록에는 넣지 않는다.</summary>
public static class LandingTestSceneBuilder
{
    private const string ScenePath = "Assets/00_Scenes/LandingTestScene.unity";
    private const string PrefabDir = "Assets/02_Resource/Prefab/";

    [MenuItem("Tools/Landing Test/Create Scene")]
    public static void CreateScene()
    {
        if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;

        var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

        var cameraObject = new GameObject("Main Camera", typeof(Camera), typeof(AudioListener)) { tag = "MainCamera" };
        cameraObject.transform.position = new Vector3(0f, 0f, -10f);
        var camera = cameraObject.GetComponent<Camera>();
        camera.orthographic = true;
        camera.orthographicSize = 6f;
        camera.clearFlags = CameraClearFlags.SolidColor;
        camera.backgroundColor = new Color(0.15f, 0.2f, 0.3f);

        var light = new GameObject("Global Light 2D").AddComponent<Light2D>();
        light.lightType = Light2D.LightType.Global;

        // FrogController가 참조한다. 게임 시작 전 상태로 남아 입력과 점수 처리는 일어나지 않는다
        new GameObject("GameManager").AddComponent<GameManager>();

        var platform = Spawn("PlatformObject.prefab");
        platform.transform.position = Vector3.zero;

        var movingPlatform = Spawn("MovingPlatformObject.prefab");
        movingPlatform.transform.position = new Vector3(0f, -4f, 0f);

        var walls = Spawn("TileGrid.prefab");

        var frog = Spawn("Frog Character.prefab");
        frog.transform.position = new Vector3(0f, 2f, 0f);

        var test = frog.AddComponent<LandingBounceTest>();
        test.platform = platform.GetComponent<Platform>();
        test.movingPlatform = movingPlatform.GetComponent<MovingPlatform>();
        test.wall = walls.GetComponentInChildren<CompositeCollider2D>();
        test.nonBounceMaterial = Load<PhysicsMaterial2D>("Assets/07_Materials/Frog_NonBounciness.physicsMaterial2D");

        // 점프 상태로 들어갈 때 필요한 이펙트 자리. 보이지 않는 빈 오브젝트로 대신한다
        var jumpVfx = new GameObject("JumpVFX").AddComponent<Animator>();
        jumpVfx.runtimeAnimatorController = frog.GetComponent<Animator>().runtimeAnimatorController;
        var frogObject = new SerializedObject(frog.GetComponent<FrogController>());
        frogObject.FindProperty("jumpVFX").objectReferenceValue = jumpVfx;
        frogObject.ApplyModifiedPropertiesWithoutUndo();

        EditorSceneManager.SaveScene(scene, ScenePath);
        Debug.Log("[착지 테스트] 씬 생성: " + ScenePath);
    }

    /// <summary>명령줄 실행용. 씬을 새로 만들고 측정하며, 끝나면 LandingBounceTest가 에디터를 종료한다(모두 통과 0, 실패 1).</summary>
    public static void RunFromCommandLine()
    {
        CreateScene();
        EditorApplication.EnterPlaymode();
    }

    private static GameObject Spawn(string prefabName)
    {
        return (GameObject)PrefabUtility.InstantiatePrefab(Load<GameObject>(PrefabDir + prefabName));
    }

    private static T Load<T>(string path) where T : Object
    {
        var asset = AssetDatabase.LoadAssetAtPath<T>(path);
        if (asset == null) throw new System.IO.FileNotFoundException("에셋을 찾을 수 없음", path);
        return asset;
    }
}
