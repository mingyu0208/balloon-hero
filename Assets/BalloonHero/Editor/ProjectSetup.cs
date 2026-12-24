using System.Linq;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace BalloonHero.EditorTools
{
    /// <summary>프로젝트를 처음 열 때 게임 씬을 만들고 필요한 설정을 맞춘다.</summary>
    [InitializeOnLoad]
    public static class ProjectSetup
    {
        const string ScenePath = "Assets/BalloonHero/Game.unity";

        static ProjectSetup() => EditorApplication.delayCall += FirstRun;

        static void FirstRun()
        {
            if (Application.isBatchMode || EditorApplication.isPlayingOrWillChangePlaymode) return;
            if (AssetDatabase.LoadAssetAtPath<SceneAsset>(ScenePath) == null) CreateScene();
        }

        [MenuItem("물풍선 히어로/게임 씬 열기")]
        static void OpenScene()
        {
            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
            if (AssetDatabase.LoadAssetAtPath<SceneAsset>(ScenePath) == null) CreateScene();
            else EditorSceneManager.OpenScene(ScenePath);
        }

        [MenuItem("물풍선 히어로/최고 점수·진행 단계·설정 초기화")]
        static void ResetPrefs()
        {
            foreach (var k in new[] { "BalloonHero.Best", "BalloonHero.Best3D", "BalloonHero.Look", "BalloonHero.FirstPerson", "BalloonHero.Music", "BalloonHero.Sfx", "BalloonHero.Unlocked", "BalloonHero.Cleared", "BalloonHero.Chapter" }) PlayerPrefs.DeleteKey(k);
            PlayerPrefs.Save();
        }

        /// <summary>메뉴와 명령줄(-executeMethod) 양쪽에서 쓰는 윈도우용 빌드.</summary>
        [MenuItem("물풍선 히어로/윈도우용 실행 파일 만들기")]
        public static void BuildWindows()
        {
            if (AssetDatabase.LoadAssetAtPath<SceneAsset>(ScenePath) == null) CreateScene();
            PlayerSettings.fullScreenMode = FullScreenMode.Windowed;
            PlayerSettings.defaultScreenWidth = 1280;
            PlayerSettings.defaultScreenHeight = 720;
            PlayerSettings.resizableWindow = true;
            AssetDatabase.SaveAssets();
            Build(BuildTarget.StandaloneWindows64, "Builds/Windows/BalloonHero.exe");
        }

        [MenuItem("물풍선 히어로/안드로이드 앱(APK) 만들기")]
        public static void BuildAndroid()
        {
            var target = NamedBuildTarget.Android;
            PlayerSettings.SetApplicationIdentifier(target, "com.balloonhero.game");
            PlayerSettings.SetScriptingBackend(target, ScriptingImplementation.IL2CPP);
            PlayerSettings.Android.targetArchitectures = AndroidArchitecture.ARM64;
            LandscapeOnly();
            SetIcon(target);
            EditorUserBuildSettings.buildAppBundle = false;
            Build(BuildTarget.Android, "Builds/Android/BalloonHero.apk");
        }

        [MenuItem("물풍선 히어로/웹(아이폰) 게임 만들기")]
        public static void BuildWeb()
        {
            PlayerSettings.WebGL.template = "PROJECT:BalloonHero";
            PlayerSettings.WebGL.compressionFormat = WebGLCompressionFormat.Gzip;
            // 압축 설정을 모르는 서버에 올려도 실행되게 한다
            PlayerSettings.WebGL.decompressionFallback = true;
            Build(BuildTarget.WebGL, "Builds/Web");
        }

        static void LandscapeOnly()
        {
            PlayerSettings.defaultInterfaceOrientation = UIOrientation.AutoRotation;
            PlayerSettings.allowedAutorotateToPortrait = PlayerSettings.allowedAutorotateToPortraitUpsideDown = false;
            PlayerSettings.allowedAutorotateToLandscapeLeft = PlayerSettings.allowedAutorotateToLandscapeRight = true;
        }

        static void SetIcon(NamedBuildTarget target)
        {
            var icon = AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/BalloonHero/Icon.png");
            if (icon == null) return;
            int count = PlayerSettings.GetIconSizes(target, IconKind.Application).Length;
            PlayerSettings.SetIcons(target, Enumerable.Repeat(icon, count).ToArray(), IconKind.Application);
        }

        static void Build(BuildTarget target, string path)
        {
            if (AssetDatabase.LoadAssetAtPath<SceneAsset>(ScenePath) == null) CreateScene();
            AssetDatabase.SaveAssets();
            var report = BuildPipeline.BuildPlayer(new BuildPlayerOptions
            {
                scenes = new[] { ScenePath },
                locationPathName = path,
                target = target,
                targetGroup = BuildPipeline.GetBuildTargetGroup(target)
            });
            if (report.summary.result != UnityEditor.Build.Reporting.BuildResult.Succeeded)
                throw new System.Exception("빌드 실패: 오류 " + report.summary.totalErrors + "개");
            Debug.Log("물풍선 히어로: 빌드 완료 - " + report.summary.outputPath);
        }

        static void CreateScene()
        {
            if (!Application.isBatchMode && !EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            var cam = new GameObject("Main Camera") { tag = "MainCamera" };
            cam.AddComponent<Camera>();
            cam.AddComponent<AudioListener>();
            cam.transform.position = new Vector3(0f, 0f, -14f);
            new GameObject("Game").AddComponent<GameManager>();
            EditorSceneManager.SaveScene(scene, ScenePath);
            var others = EditorBuildSettings.scenes.Where(s => s.path != ScenePath);
            EditorBuildSettings.scenes = new[] { new EditorBuildSettingsScene(ScenePath, true) }.Concat(others).ToArray();
            PlayerSettings.productName = "물풍선 히어로";
            // 색과 셰이더를 감마 기준으로 만들었다. Linear로 바꾸면 색이 두 번 변환돼 어두워진다.
            PlayerSettings.colorSpace = ColorSpace.Gamma;
            Debug.Log("물풍선 히어로: 게임 씬을 만들었습니다. 재생(▶) 버튼을 누르면 시작합니다.");
            CheckInput();
        }

        static void CheckInput()
        {
#if !ENABLE_LEGACY_INPUT_MANAGER
            EditorUtility.DisplayDialog("입력 설정이 필요합니다",
                "Edit > Project Settings > Player > Other Settings > Active Input Handling을 'Both'로 바꾸고 에디터를 다시 시작하세요.", "확인");
#endif
        }
    }
}
