using System;
using System.Linq;
using System.Reflection;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace SDKTest.EditorTools
{
    /// <summary>
    /// Tự cấu hình project cho màn test SDK (chạy 1 lần khi mở project, hoặc qua menu SDK Test > Setup Project):
    ///  - Tạo scene Assets/Scenes/SDKTest.unity và đặt làm scene đầu tiên trong Build Settings
    ///  - Ghi App ID test vào GoogleMobileAdsSettings
    ///  - Ghi SDK Key vào AppLovinSettings (nếu có điền trong SDKConfig)
    ///  - Đặt package name, min SDK, IL2CPP + ARM64 cho Android
    /// </summary>
    [InitializeOnLoad]
    public static class SDKTestSetup
    {
        const string ScenePath = "Assets/Scenes/SDKTest.unity";
        const string DoneKey = "SDKTest.SetupDone.v1";

        static SDKTestSetup()
        {
            if (SessionState.GetBool(DoneKey, false) || EditorPrefs.GetBool(Application.dataPath + DoneKey, false)) return;
            EditorApplication.delayCall += () =>
            {
                if (EditorApplication.isPlayingOrWillChangePlaymode || EditorApplication.isCompiling) return;
                SessionState.SetBool(DoneKey, true);
                Run();
                EditorPrefs.SetBool(Application.dataPath + DoneKey, true);
            };
        }

        [MenuItem("SDK Test/Setup Project")]
        public static void Run()
        {
            CreateScene();
            ConfigureAdMob();
            ConfigureAppLovin();
            ConfigurePlayer();
            AssetDatabase.SaveAssets();
            Debug.Log("[SDKTest] Setup xong. Mở Assets/Scenes/SDKTest.unity và bấm Play.");
        }

        [MenuItem("SDK Test/Open Test Scene")]
        public static void OpenScene()
        {
            if (EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo())
                EditorSceneManager.OpenScene(ScenePath);
        }

        static void CreateScene()
        {
            if (!System.IO.File.Exists(ScenePath))
            {
                var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Additive);
                var go = new GameObject("SDKTest");
                go.AddComponent<SDKTestUI>();
                SceneManager.MoveGameObjectToScene(go, scene);
                EditorSceneManager.SaveScene(scene, ScenePath);
                EditorSceneManager.CloseScene(scene, true);
                Debug.Log("[SDKTest] Đã tạo " + ScenePath);
            }

            var scenes = EditorBuildSettings.scenes.Where(s => s.path != ScenePath).ToList();
            scenes.Insert(0, new EditorBuildSettingsScene(ScenePath, true));
            EditorBuildSettings.scenes = scenes.ToArray();

            var active = SceneManager.GetActiveScene();
            if (!active.isDirty && active.path != ScenePath)
                EditorSceneManager.OpenScene(ScenePath);
        }

        static void ConfigureAdMob()
        {
            // GoogleMobileAdsSettings là internal → dùng reflection để gọi LoadInstance().
            var type = FindType("GoogleMobileAds.Editor.GoogleMobileAdsSettings");
            if (type == null) { Debug.LogWarning("[SDKTest] Không tìm thấy GoogleMobileAdsSettings."); return; }
            var settings = type.GetMethod("LoadInstance", BindingFlags.Static | BindingFlags.NonPublic | BindingFlags.Public)
                ?.Invoke(null, null) as ScriptableObject;
            if (settings == null) return;

            var so = new SerializedObject(settings);
            var android = so.FindProperty("adMobAndroidAppId");
            var ios = so.FindProperty("adMobIOSAppId");
            if (android != null && string.IsNullOrEmpty(android.stringValue)) android.stringValue = SDKConfig.AdMobAndroidAppId;
            if (ios != null && string.IsNullOrEmpty(ios.stringValue)) ios.stringValue = SDKConfig.AdMobIOSAppId;
            so.ApplyModifiedPropertiesWithoutUndo();
            EditorUtility.SetDirty(settings);
            Debug.Log("[SDKTest] AdMob App ID (test) đã cấu hình.");
        }

        static void ConfigureAppLovin()
        {
            if (string.IsNullOrEmpty(SDKConfig.AppLovinSdkKey)) return;
            var type = FindType("AppLovinSettings");
            var instance = type?.GetProperty("Instance", BindingFlags.Static | BindingFlags.Public)?.GetValue(null) as ScriptableObject;
            var prop = type?.GetProperty("SdkKey");
            if (instance == null || prop == null) return;
            prop.SetValue(instance, SDKConfig.AppLovinSdkKey);
            EditorUtility.SetDirty(instance);
            Debug.Log("[SDKTest] AppLovin SDK Key đã cấu hình.");
        }

        static void ConfigurePlayer()
        {
            PlayerSettings.SetApplicationIdentifier(NamedBuildTarget.Android, SDKConfig.PackageName);
            PlayerSettings.SetApplicationIdentifier(NamedBuildTarget.iOS, SDKConfig.PackageName);
            PlayerSettings.SetScriptingBackend(NamedBuildTarget.Android, ScriptingImplementation.IL2CPP);
            PlayerSettings.Android.targetArchitectures = AndroidArchitecture.ARM64 | AndroidArchitecture.ARMv7;
            PlayerSettings.defaultInterfaceOrientation = UIOrientation.Portrait;
        }

        static Type FindType(string fullName) =>
            AppDomain.CurrentDomain.GetAssemblies()
                .Select(a => a.GetType(fullName, false))
                .FirstOrDefault(t => t != null);
    }
}
