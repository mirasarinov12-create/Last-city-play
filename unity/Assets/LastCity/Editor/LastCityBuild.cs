using System;
using System.IO;
using UnityEditor;
using UnityEditor.Build.Reporting;
using UnityEngine;

namespace LastCity.EditorTools
{
    /// <summary>
    /// Сборка игры под Android и Windows.
    /// Запускается из меню Unity или через GitHub Actions.
    /// </summary>
    public static class LastCityBuild
    {
        private const string ScenePath = "Assets/LastCity/Scenes/LastCity.unity";
        private const string BuildsRoot = "Builds";

        [MenuItem("LAST CITY/Собрать/Android (APK)", false, 40)]
        public static void BuildAndroid()
        {
            try
            {
                PlayerSettings.Android.targetArchitectures = AndroidArchitecture.ARM64 | AndroidArchitecture.ARMv7;
                PlayerSettings.Android.bundleVersionCode = 1;
                EditorUserBuildSettings.buildAppBundle = false;
            }
            catch (Exception e)
            {
                Debug.LogWarning($"[LAST CITY] Настройки Android не применились: {e.Message}");
            }

            string path = BuildPath("Android", "LastCity.apk");
            BuildReport report = BuildPipeline.BuildPlayer(new BuildPlayerOptions
            {
                scenes = new[] { ScenePath },
                locationPathName = path,
                target = BuildTarget.Android,
                targetGroup = BuildTargetGroup.Android,
                options = BuildOptions.None
            });

            Report("Android", path, report);
        }

        [MenuItem("LAST CITY/Собрать/Windows (x64)", false, 41)]
        public static void BuildWindows()
        {
            string path = BuildPath("Windows", "LastCity.exe");
            BuildReport report = BuildPipeline.BuildPlayer(new BuildPlayerOptions
            {
                scenes = new[] { ScenePath },
                locationPathName = path,
                target = BuildTarget.StandaloneWindows64,
                targetGroup = BuildTargetGroup.Standalone,
                options = BuildOptions.None
            });

            Report("Windows", path, report);
        }

        [MenuItem("LAST CITY/Собрать/Открыть папку сборок", false, 60)]
        public static void OpenBuildsFolder()
        {
            string root = Path.GetFullPath(Path.Combine(Directory.GetCurrentDirectory(), BuildsRoot));
            Directory.CreateDirectory(root);
            EditorUtility.RevealInFinder(root);
        }

        private static string BuildPath(string platform, string fileName)
        {
            string folder = Path.GetFullPath(Path.Combine(Directory.GetCurrentDirectory(), BuildsRoot, platform));
            Directory.CreateDirectory(folder);
            return Path.Combine(folder, fileName);
        }

        private static void Report(string platform, string path, BuildReport report)
        {
            if (report == null)
            {
                Debug.LogError($"[LAST CITY] Сборка {platform} не запустилась.");
                EditorApplication.Exit(1);
                return;
            }

            BuildSummary summary = report.summary;
            if (summary.result == BuildResult.Succeeded)
            {
                Debug.Log($"[LAST CITY] Сборка {platform} готова: {path} " +
                          $"({summary.totalSize / (1024 * 1024)} МБ, {summary.totalTime.TotalSeconds:F0} с).");
                return;
            }

            Debug.LogError($"[LAST CITY] Сборка {platform} не удалась: {summary.result}, ошибок: {summary.totalErrors}.");
            // GameCI должен получить ненулевой код завершения, иначе ошибочная сборка
            // будет отмечена как успешная и workflow может опубликовать пустой артефакт.
            EditorApplication.Exit(1);
        }
    }
}
