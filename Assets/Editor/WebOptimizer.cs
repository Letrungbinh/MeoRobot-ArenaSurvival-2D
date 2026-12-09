using System;
using System.IO;
using System.IO.Compression;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;
using UnityEngine;

namespace ArenaSurvival.Editor
{
    /// <summary>
    /// Applies Unity 6 WebGL release optimization settings (adapted for itch.io hosting)
    /// and provides a one-click WebGL build + itch.io .zip packager.
    /// </summary>
    public static class WebOptimizer
    {
        private const string MainScenePath = "Assets/_Project/Scenes/MainGame.unity";
        private const string WebBuildOutputDir = "Builds/WebGL";
        private const string ItchZipOutputPath = "Builds/ArenaSurvival2D_WebGL_itch.zip";

        [MenuItem("Tools/ArenaSurvival/1. Apply WebGL Release Settings")]
        public static void Optimize()
        {
            NamedBuildTarget target = NamedBuildTarget.WebGL;

            PlayerSettings.productName = "Meo Robot Dai Chien Zombie";
            PlayerSettings.runInBackground = true;
            PlayerSettings.defaultWebScreenWidth = 1280;
            PlayerSettings.defaultWebScreenHeight = 720;

            // Code size & stripping optimizations
            PlayerSettings.stripEngineCode = true;
            PlayerSettings.SetIl2CppCodeGeneration(target, Il2CppCodeGeneration.OptimizeSize);
            PlayerSettings.SetManagedStrippingLevel(target, ManagedStrippingLevel.High);
            PlayerSettings.SetApiCompatibilityLevel(target, ApiCompatibilityLevel.NET_Standard);
            PlayerSettings.stripUnusedMeshComponents = true;

            // WebGL runtime & itch.io-safe compression settings
            // Gzip + Decompression Fallback ensures smooth loading on itch.io and local HTTP servers alike.
            PlayerSettings.WebGL.compressionFormat = WebGLCompressionFormat.Gzip;
            PlayerSettings.WebGL.decompressionFallback = true;
            PlayerSettings.WebGL.dataCaching = true;
            PlayerSettings.WebGL.exceptionSupport = WebGLExceptionSupport.None;
            PlayerSettings.WebGL.debugSymbolMode = WebGLDebugSymbolMode.Off;
            PlayerSettings.WebGL.wasm2023 = true;

#if UNITY_WEBGL || UNITY_EDITOR
            // DiskSize optimizes size (-Os) while linking 5-10x faster than DiskSizeLTO on local Windows machines
            UnityEditor.WebGL.UserBuildSettings.codeOptimization =
                UnityEditor.WebGL.WasmCodeOptimization.DiskSize;
#endif

            // Browser drives frame pacing via requestAnimationFrame
            QualitySettings.vSyncCount = 0;

            // Ensure MainGame.unity is registered as scene 0
            if (File.Exists(Path.GetFullPath(MainScenePath)))
            {
                EditorBuildSettings.scenes = new[]
                {
                    new EditorBuildSettingsScene(MainScenePath, true)
                };
            }

            // Persist all ProjectSettings changes to disk immediately
            AssetDatabase.SaveAssets();

            Debug.Log(
                "[WebOptimizer] WebGL release settings applied and saved to ProjectSettings:\n"
                + $"  stripEngineCode = {PlayerSettings.stripEngineCode}\n"
                + $"  il2cppCodeGeneration = {PlayerSettings.GetIl2CppCodeGeneration(target)}\n"
                + $"  managedStrippingLevel = {PlayerSettings.GetManagedStrippingLevel(target)}\n"
                + $"  apiCompatibilityLevel = {PlayerSettings.GetApiCompatibilityLevel(target)}\n"
                + $"  stripUnusedMeshComponents = {PlayerSettings.stripUnusedMeshComponents}\n"
                + $"  compressionFormat = {PlayerSettings.WebGL.compressionFormat}\n"
                + $"  decompressionFallback = {PlayerSettings.WebGL.decompressionFallback}\n"
                + $"  dataCaching = {PlayerSettings.WebGL.dataCaching}\n"
                + $"  exceptionSupport = {PlayerSettings.WebGL.exceptionSupport}\n"
                + $"  debugSymbolMode = {PlayerSettings.WebGL.debugSymbolMode}\n"
                + $"  wasm2023 = {PlayerSettings.WebGL.wasm2023}\n"
                + $"  codeOptimization = {UnityEditor.WebGL.UserBuildSettings.codeOptimization}\n"
                + $"  resolution = {PlayerSettings.defaultWebScreenWidth}x{PlayerSettings.defaultWebScreenHeight}");
        }

        [MenuItem("Tools/ArenaSurvival/2. Build WebGL & Package itch.io ZIP")]
        public static void BuildWebGLForItch()
        {
            Optimize();

            if (EditorUserBuildSettings.activeBuildTarget != BuildTarget.WebGL)
            {
                bool switched = EditorUserBuildSettings.SwitchActiveBuildTarget(BuildTargetGroup.WebGL, BuildTarget.WebGL);
                if (!switched)
                {
                    Debug.LogError("[WebOptimizer] Failed to switch build target to WebGL. Verify Web Build Support is installed.");
                    return;
                }
            }

            string fullOutputDir = Path.GetFullPath(WebBuildOutputDir);
            if (Directory.Exists(fullOutputDir))
            {
                Directory.Delete(fullOutputDir, recursive: true);
            }

            Directory.CreateDirectory(fullOutputDir);

            var buildOptions = new BuildPlayerOptions
            {
                scenes = new[] { MainScenePath },
                locationPathName = fullOutputDir,
                target = BuildTarget.WebGL,
                options = BuildOptions.None
            };

            BuildReport report = BuildPipeline.BuildPlayer(buildOptions);
            BuildSummary summary = report.summary;

            if (summary.result != BuildResult.Succeeded)
            {
                Debug.LogError($"[WebOptimizer] WebGL build failed: {summary.result} (Errors: {summary.totalErrors})");
                return;
            }

            long totalBytes = ComputeDirectorySize(fullOutputDir);
            double totalMb = totalBytes / (1024.0 * 1024.0);

            string fullZipPath = Path.GetFullPath(ItchZipOutputPath);
            if (File.Exists(fullZipPath))
            {
                File.Delete(fullZipPath);
            }

            System.IO.Compression.ZipFile.CreateFromDirectory(
                fullOutputDir,
                fullZipPath,
                System.IO.Compression.CompressionLevel.Optimal,
                includeBaseDirectory: false);

            double zipMb = new FileInfo(fullZipPath).Length / (1024.0 * 1024.0);

            Debug.Log(
                $"[WebOptimizer] WebGL build SUCCEEDED!\n"
                + $"  Build time: {summary.totalTime.TotalSeconds:F1}s\n"
                + $"  Output folder: {fullOutputDir} ({totalMb:F2} MB)\n"
                + $"  itch.io ZIP ready: {fullZipPath} ({zipMb:F2} MB)");

            EditorUtility.RevealInFinder(fullZipPath);
        }

        private static long ComputeDirectorySize(string dirPath)
        {
            long size = 0;
            foreach (string file in Directory.GetFiles(dirPath, "*", SearchOption.AllDirectories))
            {
                size += new FileInfo(file).Length;
            }

            return size;
        }
    }
}
