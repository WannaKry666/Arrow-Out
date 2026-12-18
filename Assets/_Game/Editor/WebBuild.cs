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
