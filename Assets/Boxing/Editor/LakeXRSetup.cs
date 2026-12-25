using System;
using System.Linq;
using UnityEditor;
using UnityEditor.Compilation;
using UnityEditor.PackageManager;
using UnityEditor.PackageManager.Requests;
using UnityEngine;
#if FUJI_OPENXR_AVAILABLE
using UnityEditor.XR.Management;
using UnityEditor.XR.Management.Metadata;
using UnityEngine.XR.Management;
using UnityEngine.XR.OpenXR;
using UnityEngine.XR.OpenXR.Features.Interactions;
#endif

namespace FujiBoxing.EditorTools
{
    /// <summary>Package Manager and public XR settings setup for the existing Unity 2022.3 project.</summary>
    [InitializeOnLoad]
    public static class LakeXRSetup
    {
        const string PendingKey = "FujiBoxing.XRSetup.Pending";
        const string ExitKey = "FujiBoxing.XRSetup.ExitWhenDone";
        const string StartedKey = "FujiBoxing.XRSetup.Started";
        const string Define = "FUJI_OPENXR_AVAILABLE";
        const string LoaderName = "UnityEngine.XR.OpenXR.OpenXRLoader";
        static AddRequest request;

        static LakeXRSetup()
        {
            if (SessionState.GetBool(PendingKey, false)) EditorApplication.update += ContinueInstall;
        }

        [MenuItem("Fuji Boxing/Install and Configure PC VR")]
        public static void BeginInstall()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode)
                throw new InvalidOperationException("Stop Play mode before changing XR packages.");
            SessionState.SetBool(PendingKey, true);
            SessionState.SetFloat(StartedKey, (float)EditorApplication.timeSinceStartup);
            request = Client.Add("com.unity.xr.openxr");
            EditorApplication.update -= ContinueInstall;
            EditorApplication.update += ContinueInstall;
        }

        // Run without -quit: package imports and script domain reloads are asynchronous.
        public static void InstallBatch()
        {
            SessionState.SetBool(ExitKey, true);
            BeginInstall();
        }

        static void ContinueInstall()
        {
            if (!SessionState.GetBool(PendingKey, false))
            {
                EditorApplication.update -= ContinueInstall;
                return;
            }
            if (EditorApplication.isCompiling || EditorApplication.isUpdating) return;
            if (EditorApplication.timeSinceStartup - SessionState.GetFloat(StartedKey, 0) > 600)
            {
                Finish(false, "Package import/configuration exceeded ten minutes.");
                return;
            }
            if (request != null)
            {
                if (!request.IsCompleted) return;
                if (request.Status != StatusCode.Success)
                {
                    Finish(false, request.Error != null ? request.Error.message : "OpenXR package add failed.");
                    return;
                }
                request = null;
            }
            // This also recovers the continuation after a package-triggered domain reload.
            var packages = UnityEditor.PackageManager.PackageInfo.GetAllRegisteredPackages();
            if (!packages.Any(p => p.name == "com.unity.xr.openxr")
                || !packages.Any(p => p.name == "com.unity.xr.management")) return;
            var target = UnityEditor.Build.NamedBuildTarget.Standalone;
            var defines = PlayerSettings.GetScriptingDefineSymbols(target).Split(';');
            if (!defines.Contains(Define))
            {
                PlayerSettings.SetScriptingDefineSymbols(target,
                    string.Join(";", defines.Where(s => !string.IsNullOrWhiteSpace(s)).Concat(new[] { Define })));
                CompilationPipeline.RequestScriptCompilation();
                return;
            }
#if FUJI_OPENXR_AVAILABLE
            try
            {
                Configure();
                Finish(true, "OpenXR loader and HTC Vive interaction profile saved for Windows Standalone.");
            }
            catch (Exception exception) { Finish(false, exception.ToString()); }
#else
            // Wait for the define change to trigger compilation; never reference missing assemblies.
            CompilationPipeline.RequestScriptCompilation();
#endif
        }

        [MenuItem("Fuji Boxing/Configure Installed PC VR")]
        public static void Configure()
        {
#if FUJI_OPENXR_AVAILABLE
            EnsureFolder("Assets/XR");
            EnsureFolder("Assets/XR/Settings");
            XRGeneralSettingsPerBuildTarget perTarget;
            if (!EditorBuildSettings.TryGetConfigObject(XRGeneralSettings.k_SettingsKey, out perTarget)
                || perTarget == null)
            {
                perTarget = ScriptableObject.CreateInstance<XRGeneralSettingsPerBuildTarget>();
                AssetDatabase.CreateAsset(perTarget, AssetDatabase.GenerateUniqueAssetPath("Assets/XR/Settings/XRGeneralSettingsPerBuildTarget.asset"));
                EditorBuildSettings.AddConfigObject(XRGeneralSettings.k_SettingsKey, perTarget, true);
            }
            var group = BuildTargetGroup.Standalone;
            if (perTarget.SettingsForBuildTarget(group) == null)
                perTarget.CreateDefaultSettingsForBuildTarget(group);
            if (!perTarget.HasManagerSettingsForBuildTarget(group))
                perTarget.CreateDefaultManagerSettingsForBuildTarget(group);
            var general = perTarget.SettingsForBuildTarget(group);
            if (general == null || general.Manager == null)
                throw new InvalidOperationException("XR general/manager settings were not created.");
            general.InitManagerOnStart = true;
            general.Manager.automaticLoading = true;
            general.Manager.automaticRunning = true;
            if (!general.Manager.activeLoaders.Any(loader => loader is OpenXRLoader)
                && !XRPackageMetadataStore.AssignLoader(general.Manager, LoaderName, group))
                throw new InvalidOperationException("Could not assign the OpenXR loader.");

            UnityEditor.XR.OpenXR.Features.FeatureHelpers.RefreshFeatures(group);
            // Instance is explicitly the Standalone settings while running in the Editor.
            var settings = OpenXRSettings.Instance;
            if (settings == null) throw new InvalidOperationException("OpenXR Standalone settings are missing.");
            var vive = settings.GetFeature<HTCViveControllerProfile>();
            if (vive == null) throw new InvalidOperationException("HTC Vive interaction feature is missing; reopen XR settings and retry.");
            vive.enabled = true;
            // The existing Built-in custom shaders need a conservative stereo baseline first.
            settings.renderMode = OpenXRSettings.RenderMode.MultiPass;
            EditorUtility.SetDirty(vive);
            EditorUtility.SetDirty(settings);
            EditorUtility.SetDirty(general.Manager);
            EditorUtility.SetDirty(general);
            EditorUtility.SetDirty(perTarget);
            EnableBothInputBackends();
            AssetDatabase.SaveAssets();
            if (!general.Manager.activeLoaders.Any(loader => loader is OpenXRLoader) || !vive.enabled)
                throw new InvalidOperationException("Saved XR configuration did not read back correctly.");
            Debug.Log("FUJI_XR_CONFIGURED: OpenXR; HTC Vive; MultiPass; both input backends. Restart the Editor after input backend changes.");
#else
            throw new InvalidOperationException("Run Install and Configure PC VR first; OpenXR assemblies are not yet enabled.");
#endif
        }

#if FUJI_OPENXR_AVAILABLE
        static void EnsureFolder(string path)
        {
            if (AssetDatabase.IsValidFolder(path)) return;
            int split = path.LastIndexOf('/');
            AssetDatabase.CreateFolder(path.Substring(0, split), path.Substring(split + 1));
        }

        static void EnableBothInputBackends()
        {
            // Unity 2022 exposes this Player setting through its SerializedObject editor API.
            var player = AssetDatabase.LoadAllAssetsAtPath("ProjectSettings/ProjectSettings.asset").FirstOrDefault();
            if (player == null) throw new InvalidOperationException("Player settings asset not found.");
            var serialized = new SerializedObject(player);
            var input = serialized.FindProperty("activeInputHandler");
            if (input == null) throw new InvalidOperationException("Input backend setting unavailable in this Editor.");
            input.intValue = 2; // Both: OpenXR Input System plus desktop mouse/keyboard preview.
            serialized.ApplyModifiedPropertiesWithoutUndo();
        }
#endif

        static void Finish(bool success, string message)
        {
            SessionState.SetBool(PendingKey, false);
            EditorApplication.update -= ContinueInstall;
            if (success) Debug.Log("FUJI_XR_SETUP_OK: " + message);
            else Debug.LogError("FUJI_XR_SETUP_FAILED: " + message);
            bool exit = SessionState.GetBool(ExitKey, false);
            SessionState.SetBool(ExitKey, false);
            if (exit && Application.isBatchMode) EditorApplication.Exit(success ? 0 : 1);
        }
    }
}
