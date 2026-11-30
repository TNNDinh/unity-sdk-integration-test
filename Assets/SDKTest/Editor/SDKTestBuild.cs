using System;
using System.IO;
using System.Linq;
using System.Reflection;
using UnityEditor;
using UnityEditor.Build.Reporting;
using UnityEngine;

namespace SDKTest.EditorTools
{
    /// <summary>
    /// Build APK Android để test.
    ///  - Menu: SDK Test > Build Android APK
    ///  - Hoặc tạo file Temp/sdktest_build_android.trigger: Editor đang mở sẽ tự build (dùng cho tự động hoá).
    /// Kết quả ghi vào Temp/sdktest_build_result.txt.
    /// </summary>
    [InitializeOnLoad]
    public static class SDKTestBuild
    {
        const string TriggerPath = "Temp/sdktest_build_android.trigger";
        const string ResultPath = "Temp/sdktest_build_result.txt";
        const string OutputPath = "Builds/Android/SDKTest.apk";

        static SDKTestBuild()
        {
            EditorApplication.update += PollTrigger;
        }

        static void PollTrigger()
        {
            if (!File.Exists(TriggerPath) || EditorApplication.isCompiling || EditorApplication.isUpdating) return;
            File.Delete(TriggerPath);
            EditorApplication.delayCall += BuildAndroidApk;
        }

        [MenuItem("SDK Test/Build Android APK")]
        public static void BuildAndroidApk()
        {
            if (EditorApplication.isPlaying) EditorApplication.isPlaying = false;
            WriteResult("STARTED " + DateTime.Now.ToString("HH:mm:ss"));
            try
            {
                if (!File.Exists("Assets/google-services.json"))
                    Debug.LogWarning("[SDKTest] Thiếu Assets/google-services.json → Firebase sẽ không khởi tạo được trên máy.");

                ResolveAndroidDependencies();

                EditorUserBuildSettings.buildAppBundle = false;
                Directory.CreateDirectory(Path.GetDirectoryName(OutputPath));

                var scenes = EditorBuildSettings.scenes.Where(s => s.enabled).Select(s => s.path).ToArray();
                if (scenes.Length == 0) scenes = new[] { "Assets/Scenes/SDKTest.unity" };

                var options = new BuildPlayerOptions
                {
                    scenes = scenes,
                    locationPathName = OutputPath,
                    target = BuildTarget.Android,
                    targetGroup = BuildTargetGroup.Android,
                    options = BuildOptions.Development,
                };

                Debug.Log("[SDKTest] Bắt đầu build APK: " + string.Join(", ", scenes));
                var report = BuildPipeline.BuildPlayer(options);
                var s = report.summary;

                string errors = string.Join("\n", report.steps
                    .SelectMany(st => st.messages)
                    .Where(m => m.type == LogType.Error || m.type == LogType.Exception)
                    .Select(m => "  " + m.content)
                    .Distinct()
                    .Take(30));

                string result = $"{s.result}\nOutput: {Path.GetFullPath(OutputPath)}\n" +
                                $"Size: {s.totalSize / (1024f * 1024f):0.0} MB\nTime: {s.totalTime}\n" +
                                $"Errors: {s.totalErrors}, Warnings: {s.totalWarnings}\n{errors}";
                WriteResult(result);
                Debug.Log("[SDKTest] Build " + s.result + " → " + OutputPath);
            }
            catch (Exception e)
            {
                WriteResult("Failed (exception)\n" + e);
                Debug.LogException(e);
            }
        }

        /// <summary>External Dependency Manager: resolve thư viện Android (Firebase, AdMob, MAX) trước khi build.</summary>
        static void ResolveAndroidDependencies()
        {
            var type = AppDomain.CurrentDomain.GetAssemblies()
                .Select(a => a.GetType("GooglePlayServices.PlayServicesResolver", false))
                .FirstOrDefault(t => t != null);
            var method = type?.GetMethod("ResolveSync", BindingFlags.Public | BindingFlags.Static, null,
                new[] { typeof(bool) }, null);
            if (method == null)
            {
                Debug.LogWarning("[SDKTest] Không tìm thấy PlayServicesResolver.ResolveSync — bỏ qua bước resolve.");
                return;
            }
            Debug.Log("[SDKTest] EDM: Android Resolver (force)...");
            var ok = method.Invoke(null, new object[] { true });
            Debug.Log("[SDKTest] EDM resolve: " + ok);
        }

        static void WriteResult(string text)
        {
            Directory.CreateDirectory("Temp");
            File.WriteAllText(ResultPath, text);
        }
    }
}
