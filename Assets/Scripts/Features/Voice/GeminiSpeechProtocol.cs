using System;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;

/// <summary>Gemini TTS wire format, separate from Unity playback and credentials.</summary>
public static class GeminiSpeechProtocol
{
    public const string Endpoint = "https://generativelanguage.googleapis.com/v1beta/interactions";
    public const int TimeoutSeconds = 30;
    public static string CreateRequest(string text, string voiceId, float pitch, float rate)
    {
        if (string.IsNullOrWhiteSpace(text)) throw new ArgumentException("Speech text is empty.", nameof(text));
        return new JObject
        {
            ["model"] = GeminiSpeechPolicy.Model,
            ["input"] = new JArray(new JObject
            {
                ["type"] = "user_input",
                ["content"] = new JArray(new JObject
                {
                    ["type"] = "text", ["text"] = text,
                    ["annotations"] = new JArray(new JObject
                    { ["type"] = "speech_metadata", ["style"] = GeminiSpeechPolicy.Style(pitch, rate) })
                })
            }),
            ["response_format"] = new JObject { ["type"] = "audio", ["mime_type"] = "audio/wav" },
            ["generation_config"] = new JObject
            { ["speech_config"] = new JArray(new JObject { ["voice"] = GeminiSpeechPolicy.Find(voiceId).Id }) }
        }.ToString(Formatting.None);
    }

    public static bool TryReadAudio(string json, out WavePcmData audio, out string error)
    {
        audio = null; error = "음성 데이터를 읽지 못했어요. 다시 들어 볼까요?";
        if (string.IsNullOrEmpty(json) || json.Length > 48 * 1024 * 1024) return false;
        try
        {
            var root = JObject.Parse(json);
            string status = (string)root["status"];
            if (status != null && status != "completed") return false;
            JToken lastAudio = null;
            if (root["steps"] is JArray steps)
                foreach (var step in steps)
                    if ((string)step["type"] == "model_output" && step["content"] is JArray parts)
                        foreach (var part in parts)
                            if ((string)part["type"] == "audio") lastAudio = part;
            string data = (string)lastAudio?["data"];
            string mime = (string)lastAudio?["mime_type"];
            if (string.IsNullOrWhiteSpace(data) || data.Length > 44 * 1024 * 1024 ||
                (!string.IsNullOrEmpty(mime) && mime != "audio/wav" && mime != "audio/x-wav")) return false;
            return WavePcmDecoder.TryDecode(Convert.FromBase64String(data), out audio, out error);
        }
        catch (Exception ex) when (ex is JsonException || ex is FormatException || ex is InvalidCastException || ex is ArgumentException || ex is InvalidOperationException)
        { return false; } // Never return the remote response, speech text, or credentials as an error.
    }

    public static string FailureNotice(long status) => status == 401 || status == 403
        ? "음성 서비스 연결을 확인해 주세요. 글로는 계속 볼 수 있어요."
        : status == 429 ? "목소리 요청이 잠시 많아요. 조금 뒤에 다시 들어 주세요."
        : "목소리를 불러오지 못했어요. 연결을 확인하고 다시 들어 주세요.";
}
