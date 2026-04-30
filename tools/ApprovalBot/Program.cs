using System;
using System.IO;
using System.Net.Http;

namespace ProLeak.ApprovalBot;

/// <summary>
/// The approval bot, run by the registry repository's workflow on issue and pull request events.
/// Reads GITHUB_EVENT_NAME, GITHUB_EVENT_PATH, GITHUB_REPOSITORY, BOT_TOKEN, BOT_LOGIN, BOT_EMAIL,
/// REGISTRY_DIR and REVIEWERS_TEAM (default <c>reviewers</c>).
/// </summary>
internal static class Program
{
    private static int Main()
    {
        string Env(string name) => Environment.GetEnvironmentVariable(name) is { Length: > 0 } v ? v : throw new InvalidOperationException($"{name} is not set");
        try
        {
            var gh = new GitHub(new HttpClient(), Env("BOT_TOKEN"), Env("GITHUB_REPOSITORY"));
            var team = Environment.GetEnvironmentVariable("REVIEWERS_TEAM") is { Length: > 0 } t ? t : "reviewers";
            var runner = new Runner(gh, Env("GITHUB_REPOSITORY"), Env("REGISTRY_DIR"), Env("BOT_LOGIN"), Env("BOT_EMAIL"), team, () => DateTime.UtcNow);
            runner.Run(Env("GITHUB_EVENT_NAME"), File.ReadAllText(Env("GITHUB_EVENT_PATH"))).GetAwaiter().GetResult();
            return 0;
        }
        catch (Exception e) when (e is GitHubException || e is InvalidOperationException || e is IOException || e is HttpRequestException)
        {
            Console.Error.WriteLine("approval bot: " + e.Message);
            return 1;
        }
    }
}
