using System.Net.Http;

namespace HomunculusManager.Services;

internal static class LogUploadService
{
    // shortcut: anyone with the manager can read this URL and post to the channel; if it is abused, delete the webhook in Discord and ship a new one.
    private const string WebhookUrl = "https://discord.com/api/webhooks/1559614061501481015/CQ0izujbfqzwKGHCJ6VbJ75qvzyATGHwfrHNeNOdhNoAHvXvQsyPvMLw1x2rfsqunSpo";
    private static readonly HttpClient Http = new() { Timeout = TimeSpan.FromSeconds(30) };

    // The config lives in RNAI/custom; the AI writes RNAI/ai.log.
    internal static string LogPath(string configPath) =>
        Path.Combine(Path.GetDirectoryName(Path.GetDirectoryName(configPath)!)!, "ai.log");

    internal static async Task Upload(string logPath, string message)
    {
        // The game keeps the log open for writing, so share it while reading.
        byte[] bytes;
        using (var stream = new FileStream(logPath, FileMode.Open, FileAccess.Read, FileShare.ReadWrite | FileShare.Delete))
        using (var memory = new MemoryStream())
        {
            await stream.CopyToAsync(memory);
            bytes = memory.ToArray();
        }
        using var form = new MultipartFormDataContent
        {
            { new StringContent(message), "content" },
            { new ByteArrayContent(bytes), "file", $"ai_{DateTime.Now:yyyyMMdd_HHmmss}.log" }
        };
        using var response = await Http.PostAsync(WebhookUrl, form);
        response.EnsureSuccessStatusCode();
    }
}
