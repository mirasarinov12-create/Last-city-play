using System;
using System.Collections.Generic;
using System.IO;
using System.Reflection;
using UnityEditor;
using UnityEditor.Build;
using UnityEngine;
using UnityEngine.Rendering;

namespace LastCity.EditorTools
{
    /// <summary>
    /// Автоматическая настройка проекта под LAST CITY:
    /// создаёт URP-ассеты, ставит правильные настройки игрока, добавляет сцену в сборку
    /// и создаёт сцену, если её ещё нет.
    ///
    /// Всё сделано через Reflection и try/catch, чтобы одинаково работать
    /// в разных версиях Unity и не ломать проект, если какого-то модуля нет.
    /// </summary>
    public static class LastCityProjectSetup
    {
        private const string UrpAssetPath = "Assets/LastCity/Settings/LastCityURPAsset.asset";
        private const string RendererDataPath = "Assets/LastCity/Settings/LastCityRenderer.asset";
        private const string ScenePath = "Assets/LastCity/Scenes/LastCity.unity";
        private const string SettingsFolder = "Assets/LastCity/Settings";

        private static bool _ranThisSession;

        [MenuItem("LAST CITY/Настроить проект", false, 10)]
        public static void RunSetupMenu()
        {
            RunSetup(true);
            EditorUtility.DisplayDialog("LAST CITY", "Проект настроен.", "ОК");
        }

        [MenuItem("LAST CITY/Пересоздать сцену", false, 20)]
        public static void RecreateScene()
        {
            CreateScene(true);
            AssetDatabase.SaveAssets();
        }

        [InitializeOnLoadMethod]
        private static void ScheduleAutoSetup()
        {
            if (_ranThisSession) return;
            _ranThisSession = true;
            EditorApplication.delayCall += () => RunSetup(false);
        }

        private static void RunSetup(bool verbose)
        {
            // Каждый шаг выполняется отдельно: если, например, URP недоступен,
            // настройки игрока и сборки всё равно должны примениться.
            RunStep("папки", () =>
            {
                EnsureFolder("Assets/LastCity");
                EnsureFolder(SettingsFolder);
            });

            RunStep("URP", CreateUrpAssets);
            RunStep("шейдеры", AddAlwaysIncludedShaders);
            RunStep("настройки игрока", ConfigurePlayerSettings);
            RunStep("сцены сборки", ConfigureBuildSettings);
            RunStep("сцена", () => CreateScene(false));

            try
            {
                AssetDatabase.SaveAssets();
                AssetDatabase.Refresh();
            }
            catch (Exception e)
            {
                Debug.LogWarning($"[LAST CITY] Не удалось сохранить настройки: {e.Message}");
            }

            if (verbose) Debug.Log("[LAST CITY] Настройка проекта завершена.");
        }

        /// <summary>Выполняет один шаг настройки и не даёт ему сломать остальные.</summary>
        private static void RunStep(string name, Action action)
        {
            try
            {
                action();
            }
            catch (Exception e)
            {
                Debug.LogWarning($"[LAST CITY] Шаг настройки «{name}» не выполнен: {e.Message}");
            }
        }

        // ---------------------------------------------------------------- URP

        private static void CreateUrpAssets()
        {
            if (GraphicsSettings.defaultRenderPipeline != null)
            {
                // Пайплайн уже назначен — ничего не трогаем.
                return;
            }

            Type urpAssetType = FindType("UnityEngine.Rendering.Universal.UniversalRenderPipelineAsset");
            Type rendererDataType = FindType("UnityEngine.Rendering.Universal.UniversalRendererData");

            if (urpAssetType == null || rendererDataType == null)
            {
                Debug.LogWarning("[LAST CITY] Пакет URP не найден. Создайте ассет вручную: " +
                                 "Create > Rendering > URP Pipeline Asset (Universal Renderer) и назначьте его в " +
                                 "Project Settings > Graphics > Scriptable Render Pipeline Settings.");
                return;
            }

            ScriptableObject rendererData = CreateInstance(rendererDataType);
            if (rendererData == null) return;

            AssetDatabase.CreateAsset(rendererData, RendererDataPath);
            EnsureShaderResources(rendererData, rendererDataType);

            MethodInfo create = urpAssetType.GetMethod("Create", BindingFlags.Public | BindingFlags.Static,
                null, new[] { rendererDataType }, null);
            if (create == null)
            {
                create = urpAssetType.GetMethod("Create", BindingFlags.Public | BindingFlags.Static,
                    null, new[] { FindType("UnityEngine.Rendering.ScriptableRendererData") }, null);
            }

            ScriptableObject urpAsset = null;
            if (create != null)
            {
                urpAsset = create.Invoke(null, new object[] { rendererData }) as ScriptableObject;
            }

            if (urpAsset == null)
            {
                // Запасной путь: создаём ассет вручную и прописываем список рендереров.
                urpAsset = ScriptableObject.CreateInstance(urpAssetType);
                SetRendererList(urpAsset, urpAssetType, rendererData);
            }

            if (urpAsset == null) return;

            AssetDatabase.CreateAsset(urpAsset, UrpAssetPath);
            AssignRenderPipeline(urpAsset);
        }

        private static void EnsureShaderResources(ScriptableObject rendererData, Type rendererDataType)
        {
            Type resourcesType = FindType("UnityEngine.Rendering.Universal.UniversalRendererShaderResources");
            if (resourcesType == null) return;

            PropertyInfo property = rendererDataType.GetProperty("shaderResources",
                BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance);
            if (property == null || !property.CanWrite) return;

            object resources = typeof(ScriptableObject).IsAssignableFrom(resourcesType)
                ? ScriptableObject.CreateInstance(resourcesType)
                : Activator.CreateInstance(resourcesType);

            if (resources != null) property.SetValue(rendererData, resources);
        }

        private static void SetRendererList(ScriptableObject urpAsset, Type urpAssetType, ScriptableObject rendererData)
        {
            FieldInfo field = urpAssetType.GetField("m_RendererDataList", BindingFlags.NonPublic | BindingFlags.Instance);
            if (field == null) return;

            Type listType = typeof(List<>).MakeGenericType(FindType("UnityEngine.Rendering.ScriptableRendererData"));
            if (listType == null) return;

            var list = (System.Collections.IList)Activator.CreateInstance(listType);
            list.Add(rendererData);
            field.SetValue(urpAsset, list);
        }

        private static void AssignRenderPipeline(ScriptableObject urpAsset)
        {
            PropertyInfo property = typeof(GraphicsSettings).GetProperty("defaultRenderPipeline",
                BindingFlags.Public | BindingFlags.Static);
            if (property != null && property.CanWrite)
            {
                property.SetValue(null, urpAsset);
            }
            else
            {
                Debug.LogWarning("[LAST CITY] Не удалось назначить URP автоматически. " +
                                 "Project Settings > Graphics > Scriptable Render Pipeline Settings.");
            }

            try
            {
                QualitySettings.renderPipeline = urpAsset;
            }
            catch
            {
                // Не критично.
            }
        }

        private static void AddAlwaysIncludedShaders()
        {
            // GraphicsSettings.alwaysIncludedShaders не является публичным API в Unity 6,
            // поэтому правим сериализованный ассет настроек графики.
            GraphicsSettings graphicsSettings = LoadGraphicsSettings();
            if (graphicsSettings == null)
            {
                Debug.LogWarning("[LAST CITY] Не найден ProjectSettings/GraphicsSettings.asset — " +
                                 "шейдеры URP не добавлены в Always Included Shaders.");
                return;
            }

            var serialized = new SerializedObject(graphicsSettings);
            SerializedProperty shaders = serialized.FindProperty("m_AlwaysIncludedShaders");
            if (shaders == null || !shaders.isArray)
            {
                Debug.LogWarning("[LAST CITY] Не найден сериализованный список Always Included Shaders.");
                return;
            }

            AddShader(shaders, "Universal Render Pipeline/Lit");
            AddShader(shaders, "Universal Render Pipeline/Unlit");

            serialized.ApplyModifiedProperties();
            AssetDatabase.SaveAssets();
        }

        private static GraphicsSettings LoadGraphicsSettings()
        {
            const string path = "ProjectSettings/GraphicsSettings.asset";

            UnityEngine.Object[] assets = AssetDatabase.LoadAllAssetsAtPath(path);
            foreach (UnityEngine.Object asset in assets)
            {
                if (asset is GraphicsSettings settings) return settings;
            }

            return AssetDatabase.LoadAssetAtPath<GraphicsSettings>(path);
        }

        private static void AddShader(SerializedProperty shaders, string shaderName)
        {
            Shader shader = Shader.Find(shaderName);
            if (shader == null)
            {
                Debug.LogWarning("[LAST CITY] Не найден шейдер: " + shaderName);
                return;
            }

            for (int i = 0; i < shaders.arraySize; i++)
            {
                if (shaders.GetArrayElementAtIndex(i).objectReferenceValue == shader) return;
            }

            int index = shaders.arraySize;
            shaders.InsertArrayElementAtIndex(index);
            shaders.GetArrayElementAtIndex(index).objectReferenceValue = shader;
        }

        // ---------------------------------------------------------------- настройки игрока

        private static void ConfigurePlayerSettings()
        {
            try
            {
                PlayerSettings.productName = "LAST CITY";
                PlayerSettings.companyName = "LastCity Studio";
                PlayerSettings.bundleVersion = "0.1.0";
                PlayerSettings.colorSpace = ColorSpace.Linear;
                PlayerSettings.runInBackground = true;
                PlayerSettings.resizableWindow = true;
                PlayerSettings.fullScreenMode = FullScreenMode.FullScreenWindow;
                PlayerSettings.defaultScreenWidth = 1920;
                PlayerSettings.defaultScreenHeight = 1080;
                PlayerSettings.defaultIsNativeResolution = false;
                PlayerSettings.gpuSkinning = true;
            }
            catch (Exception e)
            {
                Debug.LogWarning($"[LAST CITY] Часть настроек игрока не применилась: {e.Message}");
            }

            // Многопоточность на мобильных — заметно поднимает FPS.
            TryPlayerSetting(() => PlayerSettings.SetMobileMTRendering(NamedBuildTarget.Android, true));

            // Игра рассчитана на горизонтальный экран — на телефоне удобнее ездить так.
            TryPlayerSetting(() =>
            {
                PlayerSettings.defaultInterfaceOrientation = UIOrientation.LandscapeLeft;
                PlayerSettings.allowedAutorotateToPortrait = false;
                PlayerSettings.allowedAutorotateToPortraitUpsideDown = false;
                PlayerSettings.allowedAutorotateToLandscapeLeft = true;
                PlayerSettings.allowedAutorotateToLandscapeRight = true;
            });

            TrySetIdentifier("Android", "com.lastcity.game");
            TrySetIdentifier("Standalone", "com.lastcity.game");

            ConfigureAndroid();
            ConfigureWindows();
        }

        private static void ConfigureAndroid()
        {
            TryPlayerSetting(() =>
            {
                PlayerSettings.Android.bundleVersionCode = 1;
                PlayerSettings.Android.minSdkVersion = AndroidSdkVersions.AndroidApiLevel24;
                PlayerSettings.Android.targetSdkVersion = AndroidSdkVersions.AndroidApiLevelAuto;
                PlayerSettings.Android.targetArchitectures = AndroidArchitecture.ARM64 | AndroidArchitecture.ARMv7;
                PlayerSettings.Android.androidTVCompatibility = false;
            });

            // IL2CPP — обязателен для Android в магазинах.
            TryPlayerSetting(() => PlayerSettings.SetScriptingBackend(NamedBuildTarget.Android, ScriptingImplementation.IL2CPP));
            TryPlayerSetting(() => PlayerSettings.SetIl2CppCompilerConfiguration(NamedBuildTarget.Android, Il2CppCompilerConfiguration.Release));
            TryPlayerSetting(() => PlayerSettings.SetManagedStrippingLevel(NamedBuildTarget.Android, ManagedStrippingLevel.Low));
            TryPlayerSetting(() => PlayerSettings.SetApiCompatibilityLevel(NamedBuildTarget.Android, ApiCompatibilityLevel.NET_Standard_2_0));

            // Графика: сначала Vulkan, при его отсутствии — OpenGL ES 3.
            TryPlayerSetting(() =>
            {
                PlayerSettings.SetUseDefaultGraphicsAPIs(NamedBuildTarget.Android, false);
                PlayerSettings.SetGraphicsAPIs(NamedBuildTarget.Android, new[]
                {
                    GraphicsDeviceType.Vulkan,
                    GraphicsDeviceType.OpenGLES3
                });
            });
        }

        private static void ConfigureWindows()
        {
            TryPlayerSetting(() => PlayerSettings.SetScriptingBackend(NamedBuildTarget.Standalone, ScriptingImplementation.IL2CPP));
            TryPlayerSetting(() => PlayerSettings.SetManagedStrippingLevel(NamedBuildTarget.Standalone, ManagedStrippingLevel.Low));
            TryPlayerSetting(() => PlayerSettings.SetApiCompatibilityLevel(NamedBuildTarget.Standalone, ApiCompatibilityLevel.NET_Standard_2_0));

            TryPlayerSetting(() =>
            {
                PlayerSettings.SetUseDefaultGraphicsAPIs(NamedBuildTarget.Standalone, false);
                PlayerSettings.SetGraphicsAPIs(NamedBuildTarget.Standalone, new[]
                {
                    GraphicsDeviceType.Direct3D11,
                    GraphicsDeviceType.Vulkan
                });
            });
        }

        /// <summary>Выполняет настройку и молча переживает её отсутствие в этой версии Unity.</summary>
        private static void TryPlayerSetting(Action action)
        {
            try
            {
                action();
            }
            catch (Exception e)
            {
                Debug.LogWarning($"[LAST CITY] Настройка не применилась: {e.Message}");
            }
        }

        private static void TrySetIdentifier(string targetName, string identifier)
        {
            try
            {
                NamedBuildTarget target = targetName == "Android"
                    ? NamedBuildTarget.Android
                    : NamedBuildTarget.Standalone;

                PlayerSettings.SetApplicationIdentifier(target, identifier);
            }
            catch (Exception e)
            {
                Debug.LogWarning($"[LAST CITY] Идентификатор приложения ({targetName}) не установлен: {e.Message}");
            }
        }

        // ---------------------------------------------------------------- сборка

        private static void ConfigureBuildSettings()
        {
            var scenes = new List<EditorBuildSettingsScene>();
            foreach (EditorBuildSettingsScene scene in EditorBuildSettings.scenes)
            {
                if (scene.path == ScenePath) continue;
                scenes.Add(scene);
            }
            scenes.Insert(0, new EditorBuildSettingsScene(ScenePath, true));
            EditorBuildSettings.scenes = scenes.ToArray();
        }

        private static void CreateScene(bool force)
        {
            if (!force && File.Exists(ScenePath)) return;

            var active = UnityEditor.SceneManagement.EditorSceneManager.GetActiveScene();
            if (!force && active.isDirty)
            {
                Debug.LogWarning("[LAST CITY] Сцена не создана: в редакторе есть несохранённые изменения. " +
                                 "Сохраните их или используйте LAST CITY > Пересоздать сцену.");
                return;
            }

            var scene = UnityEditor.SceneManagement.EditorSceneManager.NewScene(
                UnityEditor.SceneManagement.NewSceneSetup.EmptyScene,
                UnityEditor.SceneManagement.NewSceneMode.Single);

            var root = new GameObject("LastCity");
            root.AddComponent<GameBootstrap>();

            UnityEditor.SceneManagement.EditorSceneManager.SaveScene(scene, ScenePath);
            AssetDatabase.Refresh();
            Debug.Log("[LAST CITY] Сцена создана: " + ScenePath);
        }

        // ---------------------------------------------------------------- вспомогательное

        private static void EnsureFolder(string path)
        {
            if (AssetDatabase.IsValidFolder(path)) return;

            string[] parts = path.Split('/');
            string current = parts[0];
            for (int i = 1; i < parts.Length; i++)
            {
                string next = current + "/" + parts[i];
                if (!AssetDatabase.IsValidFolder(next)) AssetDatabase.CreateFolder(current, parts[i]);
                current = next;
            }
        }

        private static Type FindType(string fullName)
        {
            foreach (Assembly assembly in AppDomain.CurrentDomain.GetAssemblies())
            {
                Type type = assembly.GetType(fullName);
                if (type != null) return type;
            }
            return null;
        }
    }
}
