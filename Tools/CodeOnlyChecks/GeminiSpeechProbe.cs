using System.Text;
using System.Text.Json;

/// <summary>Explicit opt-in live check; never runs as part of the ordinary code-only checks.</summary>
internal static class GeminiSpeechProbe
{
    public static async Task Run(string root)
    {
        try
        {
            string key = Environment.GetEnvironmentVariable("GEMINI_API_KEY");
            if (string.IsNullOrWhiteSpace(key)) key = Environment.GetEnvironmentVariable("GEMINI_API_KEY", EnvironmentVariableTarget.User);
            if (string.IsNullOrWhiteSpace(key))
            {
                using var config = JsonDocument.Parse(await File.ReadAllTextAsync(Path.Combine(root, "Assets/Resources/gemini_config.json")));
                key = config.RootElement.GetProperty("apiKey").GetString();
            }
            if (string.IsNullOrWhiteSpace(key)) throw new InvalidOperationException();
            using var handler = new HttpClientHandler { AllowAutoRedirect = false };
            using var client = new HttpClient(handler) { Timeout = TimeSpan.FromSeconds(GeminiSpeechProtocol.TimeoutSeconds + 5) };
            using var request = new HttpRequestMessage(HttpMethod.Post, GeminiSpeechProtocol.Endpoint);
            request.Headers.Add("x-goog-api-key", key.Trim());
            var voice = GeminiSpeechPolicy.Voices[0];
            request.Content = new StringContent(GeminiSpeechProtocol.CreateRequest(
                "안녕! 오늘은 민들레를 함께 살펴보자. 노란 꽃이 지면 하얀 솜털 씨앗이 생겨.", voice.Id, 1.2f, .9f), Encoding.UTF8, "application/json");
            var clock = System.Diagnostics.Stopwatch.StartNew();
            using var response = await client.SendAsync(request);
            string body = response.IsSuccessStatusCode ? await response.Content.ReadAsStringAsync() : "";
            bool passed = response.IsSuccessStatusCode && GeminiSpeechProtocol.TryReadAudio(body, out _, out _);
            WavePcmData pcm = null;
            if (passed) GeminiSpeechProtocol.TryReadAudio(body, out pcm, out _);
            var report = new
            {
                passed, http_status = (int)response.StatusCode, model = GeminiSpeechPolicy.Model, voice = voice.Id,
                seconds = pcm?.DurationSeconds ?? 0, frequency = pcm?.Frequency ?? 0, channels = pcm?.Channels ?? 0,
                non_silent = pcm != null && pcm.Samples.Any(v => Math.Abs(v) > .001f),
                elapsed_seconds = Math.Round(clock.Elapsed.TotalSeconds, 2),
                scope = "Production request serializer and response decoder over HTTP. Unity playback and Android device not tested."
            };
            string output = Path.Combine(root, "output/tts/gemini_integration_probe_2026.11.04.json");
            Directory.CreateDirectory(Path.GetDirectoryName(output));
            await File.WriteAllTextAsync(output, JsonSerializer.Serialize(report, new JsonSerializerOptions { WriteIndented = true }));
            Console.WriteLine(JsonSerializer.Serialize(report));
            if (!passed || !report.non_silent) Environment.ExitCode = 1;
        }
        catch (Exception ex)
        {
            // Exception messages from transports/config files can contain private data.
            Console.WriteLine("GEMINI TTS PROBE FAILED: " + ex.GetType().Name);
            Environment.ExitCode = 1;
        }
    }
}
