using System;
using System.Diagnostics;
using System.IO;

namespace ProLeak.ApprovalBot;

/// <summary>
/// A request's branch in the registry repository, built from main with git: the registry file and
/// the plugin's submodule pinned to its commit. The plugin's code is never fetched.
/// </summary>
internal static class PrBranch
{
    public const string RegistryFile = "approved.json";

    /// <summary>The registry file on origin's main, fetched first.</summary>
    public static string MainRegistry(string dir)
    {
        Git(dir, "fetch", "origin", "main");
        return Git(dir, "show", "origin/main:" + RegistryFile);
    }

    /// <summary>Builds <paramref name="branch"/> from origin's main and force-pushes it.</summary>
    public static void Build(string dir, string branch, string id, string repo, string commit, string registryJson, string message,
        string authorName, string authorEmail)
    {
        Git(dir, "fetch", "origin", "main");
        Git(dir, "checkout", "-B", branch, "origin/main");
        File.WriteAllText(Path.Combine(dir, RegistryFile), registryJson);
        var path = "plugins/" + id;
        Git(dir, "config", "-f", ".gitmodules", $"submodule.{path}.path", path);
        Git(dir, "config", "-f", ".gitmodules", $"submodule.{path}.url", "https://github.com/" + repo);
        Git(dir, "update-index", "--add", "--cacheinfo", $"160000,{commit},{path}");
        Git(dir, "add", RegistryFile, ".gitmodules");
        Git(dir, "-c", "user.name=" + authorName, "-c", "user.email=" + authorEmail, "commit", "-m", message);
        Git(dir, "push", "--force", "origin", "HEAD:refs/heads/" + branch);
        Git(dir, "fetch", "origin", branch);
    }

    /// <summary>Whether <paramref name="branch"/> on origin is built on origin's main as it is now; both are fetched first.</summary>
    public static bool IsOnMain(string dir, string branch)
    {
        Git(dir, "fetch", "origin", "main", branch);
        return Run(dir, "merge-base", "--is-ancestor", "origin/main", "origin/" + branch).ExitCode == 0;
    }

    private static string Git(string dir, params string[] args)
    {
        var (exit, output, error) = Run(dir, args);
        if (exit != 0) { throw new InvalidOperationException($"git {string.Join(" ", args)}: {error.Trim()}"); }
        return output;
    }

    private static (int ExitCode, string Output, string Error) Run(string dir, params string[] args)
    {
        var psi = new ProcessStartInfo("git") { WorkingDirectory = dir, RedirectStandardOutput = true, RedirectStandardError = true };
        foreach (var a in args) { psi.ArgumentList.Add(a); }
        using var p = Process.Start(psi) ?? throw new InvalidOperationException("git did not start");
        var output = p.StandardOutput.ReadToEnd();
        var error = p.StandardError.ReadToEnd();
        p.WaitForExit();
        return (p.ExitCode, output, error);
    }
}
