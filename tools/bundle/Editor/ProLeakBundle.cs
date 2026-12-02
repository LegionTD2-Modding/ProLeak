using System;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEngine;

// Builds every asset under Assets (a plugin's bundle folder) into one bundle for Windows,
// BUNDLE_OUT/plugin.bundle (by default the project's out folder). Editor folders and scripts
// never go into it.
public static class ProLeakBundle
{
    public static void Build()
    {
        AssetDatabase.Refresh();
        var assets = AssetDatabase.FindAssets("", new[] { "Assets" })
            .Select(AssetDatabase.GUIDToAssetPath)
            .Where(p => !AssetDatabase.IsValidFolder(p) && !p.Contains("/Editor/") && !p.EndsWith(".cs", StringComparison.Ordinal))
            .Distinct()
            .OrderBy(p => p, StringComparer.Ordinal)
            .ToArray();
        if (assets.Length == 0) { throw new Exception("the bundle folder holds no asset"); }
        var outDir = Environment.GetEnvironmentVariable("BUNDLE_OUT") ?? Path.Combine(Path.GetDirectoryName(Application.dataPath)!, "out");
        Directory.CreateDirectory(outDir);
        var built = BuildPipeline.BuildAssetBundles(outDir,
            new[] { new AssetBundleBuild { assetBundleName = "plugin.bundle", assetNames = assets } },
            BuildAssetBundleOptions.ChunkBasedCompression, BuildTarget.StandaloneWindows64);
        if (built == null) { throw new Exception("Unity built no bundle"); }
        // The registry builds bundles with game-ci, which takes this line in the log as the build's result.
        Console.WriteLine("Build succeeded!");
    }
}
