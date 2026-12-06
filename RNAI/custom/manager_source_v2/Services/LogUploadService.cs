using System.Net.Http;

namespace HomunculusManager.Services;

internal static class LogUploadService
{
    // shortcut: anyone with the manager can read this URL and post to the channel; if it is abused, delete the webhook in Discord and ship a new one.
    private const string WebhookUrl = "https://discord.com/api/webhooks/1559614061501481015/CQ0izujbfqzwKGHCJ6VbJ75qvzyATGHwfrHNeNOdhNoAHvXvQsyPvMLw1x2rfsqunSpo";
    private static readonly HttpClient Http = new() { Timeout = TimeSpan.FromSeconds(30) };

    // The config and lists live in RNAI/custom; the AI writes RNAI/ai.log.
    internal static string LogPath(string configPath) =>
        Path.Combine(Path.GetDirectoryName(Path.GetDirectoryName(configPath)!)!, "ai.log");

    // Everything needed to explain a log: the log, the settings and both lists. Missing files are left out.
    internal static IReadOnlyList<string> Files(string configPath)
    {
        var dir = Path.GetDirectoryName(configPath)!;
        return new[] { LogPath(configPath), configPath, Path.Combine(dir, "friends_list.lua"), Path.Combine(dir, "enemies_list.lua") }
            .Where(File.Exists).ToList();
    }

    internal static async Task Upload(IReadOnlyList<string> paths, string message)
    {
        using var form = new MultipartFormDataContent { { new StringContent(message), "content" } };
        var stamp = DateTime.Now.ToString("yyyyMMdd_HHmmss");
        for (var i = 0; i < paths.Count; i++)
        {
            // The game keeps its files open for writing, so share them while reading.
            using var stream = new FileStream(paths[i], FileMode.Open, FileAccess.Read, FileShare.ReadWrite | FileShare.Delete);
            using var memory = new MemoryStream();
            await stream.CopyToAsync(memory);
            var name = Path.GetFileNameWithoutExtension(paths[i]) + "_" + stamp + Path.GetExtension(paths[i]);
            form.Add(new ByteArrayContent(memory.ToArray()), $"files[{i}]", name);
        }
        using var response = await Http.PostAsync(WebhookUrl, form);
        response.EnsureSuccessStatusCode();
    }
}
