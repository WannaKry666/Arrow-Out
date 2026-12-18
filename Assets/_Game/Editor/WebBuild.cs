using System.IO;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;
using UnityEngine;

namespace ArrowOut.Editor
{
    /// <summary>Builds the WebGL version into WebBuild/ for hosting on GitHub Pages.</summary>
    public static class WebBuild
    {
        // Not "docs": Windows paths ignore case, so that would land in the Docs/ folder.
        const string OutputFolder = "WebBuild";

        [MenuItem("Arrow Out/Build Web")]
        public static void Build()
        {
            // GitHub Pages cannot send Content-Encoding headers, so files are left uncompressed.
            PlayerSettings.WebGL.compressionFormat = WebGLCompressionFormat.Disabled;
            PlayerSettings.WebGL.decompressionFallback = false;
            PlayerSettings.WebGL.dataCaching = true;
            PlayerSettings.defaultWebScreenWidth = 540;
            PlayerSettings.defaultWebScreenHeight = 960;

            // Smaller download: strip unused code, optimise for size, skip the Unity logo splash.
            PlayerSettings.SetManagedStrippingLevel(NamedBuildTarget.WebGL, ManagedStrippingLevel.High);
            PlayerSettings.SetIl2CppCodeGeneration(NamedBuildTarget.WebGL, Il2CppCodeGeneration.OptimizeSize);
            PlayerSettings.SplashScreen.show = false;
            ShrinkArtForWeb();

            var options = new BuildPlayerOptions
            {
                scenes = new[] { "Assets/_Game/Scenes/Game.unity" },
                locationPathName = OutputFolder,
                target = BuildTarget.WebGL,
                options = BuildOptions.None,
            };
            BuildReport report = BuildPipeline.BuildPlayer(options);

            BuildSummary summary = report.summary;
            bool built = summary.result == BuildResult.Succeeded && File.Exists(Path.Combine(OutputFolder, "index.html"));
            if (!built)
                throw new BuildFailedException($"Build web lỗi: {summary.result}, {summary.totalErrors} lỗi, không có {OutputFolder}/index.html.");

            FitPageToWindow(Path.Combine(OutputFolder, "index.html"));
            Debug.Log($"Build web xong: {summary.totalSize / (1024 * 1024)} MB trong {OutputFolder}/.");
        }

        const string ArtFolder = "Assets/_Game/Art";
        const int BackgroundMaxSize = 1024;
        const int ArtMaxSize = 512;

        /// <summary>
        /// The art is packed uncompressed, so large images dominate the download. On a 1080-wide screen robots and
        /// buttons are drawn a few hundred pixels wide, so the web build caps them at 512 and full-screen backgrounds
        /// at 1024. Only the WebGL override changes: other platforms keep the full-size art.
        /// </summary>
        static void ShrinkArtForWeb()
        {
            foreach (string guid in AssetDatabase.FindAssets("t:Texture2D", new[] { ArtFolder }))
            {
                string path = AssetDatabase.GUIDToAssetPath(guid);
                if (AssetImporter.GetAtPath(path) is not TextureImporter importer) continue;

                int cap = Path.GetFileName(path).StartsWith("background") ? BackgroundMaxSize : ArtMaxSize;
                importer.GetSourceTextureWidthAndHeight(out int width, out int height);
                if (Mathf.Max(width, height) <= cap) continue;

                TextureImporterPlatformSettings web = importer.GetPlatformTextureSettings("WebGL");
                if (web.overridden && web.maxTextureSize == cap) continue;

                web.overridden = true;
                web.maxTextureSize = cap;
                web.format = TextureImporterFormat.RGBA32;
                importer.SetPlatformTextureSettings(web);
                importer.SaveAndReimport();
            }
        }

        const string FixedSize =
            "        canvas.style.width = \"540px\";\n" +
            "        canvas.style.height = \"960px\";\n";

        const string FitToWindow =
            "        // Fit the portrait 9:16 canvas to the window height (at most 540x960), leaving room for the footer.\n" +
            "        function fitCanvas() {\n" +
            "          var h = Math.min(960, window.innerHeight - 50);\n" +
            "          canvas.style.width = Math.round(h * 9 / 16) + \"px\";\n" +
            "          canvas.style.height = h + \"px\";\n" +
            "        }\n" +
            "        fitCanvas();\n" +
            "        window.addEventListener(\"resize\", fitCanvas);\n";

        /// <summary>The default template uses a fixed 540x960 canvas, which laptop screens cut off at the bottom.</summary>
        static void FitPageToWindow(string indexPath)
        {
            string page = File.ReadAllText(indexPath).Replace("\r\n", "\n");
            if (!page.Contains(FixedSize))
                throw new BuildFailedException("index.html không còn đoạn đặt khung 540x960, cần sửa lại WebBuild.FitPageToWindow.");

            page = page.Replace(FixedSize, FitToWindow)
                       .Replace("<title>Unity Web Player | Arrow Out</title>", "<title>Arrow Out</title>");
            File.WriteAllText(indexPath, page);
        }
    }
}
