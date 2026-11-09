using System.Text;
using Newtonsoft.Json.Linq;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;

internal static class GeminiSpeechChecks
{
    public static void Run(string root)
    {
        int count = 0;
        void Check(bool ok, string label)
        { if (!ok) throw new InvalidOperationException("FAIL Gemini speech: " + label); count++; }
        byte[] Chunk(string name, byte[] content)
        {
            using var memory = new MemoryStream(); using var writer = new BinaryWriter(memory);
            writer.Write(Encoding.ASCII.GetBytes(name)); writer.Write((uint)content.Length); writer.Write(content);
            if ((content.Length & 1) != 0) writer.Write((byte)0);
            return memory.ToArray();
        }
        byte[] Format(int channels = 1, int hz = 24000, int encoding = 1, int bits = 16, int? align = null)
        {
            using var memory = new MemoryStream(); using var writer = new BinaryWriter(memory);
            writer.Write((ushort)encoding); writer.Write((ushort)channels); writer.Write((uint)hz);
            writer.Write((uint)(hz * channels * bits / 8)); writer.Write((ushort)(align ?? channels * bits / 8)); writer.Write((ushort)bits);
            return memory.ToArray();
        }
        byte[] Wave(params byte[][] chunks)
        {
            using var memory = new MemoryStream(); using var writer = new BinaryWriter(memory);
            writer.Write(Encoding.ASCII.GetBytes("RIFF")); writer.Write((uint)(4 + chunks.Sum(c => c.Length)));
            writer.Write(Encoding.ASCII.GetBytes("WAVE")); foreach (var chunk in chunks) writer.Write(chunk);
            return memory.ToArray();
        }
        byte[] Data(params short[] samples)
        {
            using var memory = new MemoryStream(); using var writer = new BinaryWriter(memory);
            foreach (short sample in samples) writer.Write(sample);
            return memory.ToArray();
        }
        var voices = GeminiSpeechPolicy.Voices;
        Check(voices.Count == 6 && voices.Select(v => v.Id).Distinct().Count() == 6, "six stable adult voice identities");
        Check(voices[0].Id == "ko-kr-tutor-3" && voices[5].Id == "ko-kr-concierge-7", "comparison order preserved");
        Check(ReferenceEquals(GeminiSpeechPolicy.Find(null), voices[0]) && ReferenceEquals(GeminiSpeechPolicy.Find("bad"), voices[0]), "missing and corrupt selection default safely");
        foreach (var voice in voices)
            Check(ReferenceEquals(GeminiSpeechPolicy.Find(voice.Id), voice) && !string.IsNullOrWhiteSpace(voice.Name) &&
                !string.IsNullOrWhiteSpace(voice.Description), "voice lookup retains labelled catalogue identity");
        Check(GeminiSpeechPolicy.Style(float.NaN, float.PositiveInfinity) == GeminiSpeechPolicy.Style(1.2f, .9f), "style invalid preferences use existing defaults");
        Check(GeminiSpeechPolicy.Style(-100, -100).Contains("lower") && GeminiSpeechPolicy.Style(-100, -100).Contains("slowly"), "low settings request calm slow delivery");
        Check(GeminiSpeechPolicy.Style(100, 100).Contains("higher") && GeminiSpeechPolicy.Style(100, 100).Contains("brisk"), "high settings request brighter brisk delivery");
        var pcm = Data(short.MinValue, -1, 0, 1, short.MaxValue);
        var valid = Wave(Chunk("fmt ", Format()), Chunk("data", pcm));
        Check(WavePcmDecoder.TryDecode(valid, out var decoded, out var error) && error == null &&
            decoded.Channels == 1 && decoded.Frequency == 24000 && decoded.Samples.Length == 5, "mono PCM16 layout decoded");
        Check(decoded.Samples[0] == -1 && decoded.Samples[1] < 0 && decoded.Samples[2] == 0 && decoded.Samples[3] > 0 &&
            decoded.Samples[4] < 1 && decoded.Samples[4] > .999f, "signed little endian sample extremes normalize correctly");
        Check(Math.Abs(decoded.DurationSeconds - 5 / 24000f) < .000001, "duration uses frames and frequency");
        var stereo = Wave(Chunk("fmt ", Format(2)), Chunk("data", Data(0, 1, -1, 2)));
        Check(WavePcmDecoder.TryDecode(stereo, out decoded, out _) && decoded.Channels == 2 && decoded.Samples.Length == 4 &&
            decoded.DurationSeconds == 2 / 24000f, "stereo interleaved frames preserved");
        var metadata = Wave(Chunk("JUNK", new byte[] { 7, 8, 9 }), Chunk("data", pcm), Chunk("fmt ", Format()), Chunk("C2PA", new byte[17]));
        Check(WavePcmDecoder.TryDecode(metadata, out decoded, out _) && decoded.Samples.Length == 5,
            "unknown metadata, odd chunk padding and data-before-format supported");
        foreach (var invalid in new[] { null, Array.Empty<byte>(), new byte[11], new byte[44], valid.Take(valid.Length - 1).ToArray(),
            Wave(Chunk("data", pcm)), Wave(Chunk("fmt ", Format())), Wave(Chunk("fmt ", new byte[15]), Chunk("data", pcm)),
            Wave(Chunk("fmt ", Format()), Chunk("data", Array.Empty<byte>())), Wave(Chunk("fmt ", Format()), Chunk("data", new byte[3])) })
            Check(!WavePcmDecoder.TryDecode(invalid, out decoded, out error) && decoded == null && !string.IsNullOrEmpty(error), "incomplete or empty WAV rejected safely");
        foreach (var format in new[] { Format(encoding: 3), Format(bits: 8), Format(channels: 3), Format(hz: 7999), Format(hz: 96001), Format(align: 1) })
            Check(!WavePcmDecoder.TryDecode(Wave(Chunk("fmt ", format), Chunk("data", pcm)), out _, out _), "unsupported encoding and inconsistent format rejected");
        byte[] Mutate(int offset, params byte[] replacement) { var b = valid.ToArray(); replacement.CopyTo(b, offset); return b; }
        foreach (var invalid in new[] { Mutate(0, (byte)'R', (byte)'I', (byte)'F', (byte)'X'), Mutate(8, 0),
            Mutate(4, 255, 255, 255, 255), Mutate(40, 255, 255, 255, 255), Mutate(4, 3, 0, 0, 0), Mutate(28, 0, 0, 0, 0) })
            Check(!WavePcmDecoder.TryDecode(invalid, out _, out _), "wrong magic size overflow and inconsistent byte rate rejected");
        var tooLong = Wave(Chunk("fmt ", Format(hz: 8000)), Chunk("data", new byte[8000 * 2 * (WavePcmDecoder.MaximumSeconds + 1)]));
        Check(!WavePcmDecoder.TryDecode(tooLong, out _, out _), "duration allocation bound enforced");
        Check(!WavePcmDecoder.TryDecode(new byte[WavePcmDecoder.MaximumBytes + 1], out _, out _), "encoded size bound enforced before allocation");
        foreach (var voice in voices)
        {
            string path = Path.Combine(root, "Assets", "Resources", voice.SampleResource + ".wav");
            Check(File.Exists(path), "preview sample bundled for " + voice.Name);
            Check(WavePcmDecoder.TryDecode(File.ReadAllBytes(path), out decoded, out error) && decoded.Channels == 1 && decoded.Frequency == 24000 &&
                decoded.DurationSeconds > 10 && decoded.DurationSeconds < 25 && decoded.Samples.Any(s => Math.Abs(s) > .01f),
                "actual provider PCM and C2PA metadata decoded for " + voice.Name);
        }

        string quoted = "안녕, \"민들레\"야!\n꽃\\잎과 씨앗을 함께 살펴볼까? 🙂";
        var request = JObject.Parse(GeminiSpeechProtocol.CreateRequest(quoted, voices[3].Id, 1.4f, .7f));
        Check((string)request["model"] == GeminiSpeechPolicy.Model && (string)request["input"]?[0]?["type"] == "user_input" &&
            (string)request["input"]?[0]?["content"]?[0]?["type"] == "text" &&
            (string)request["input"]?[0]?["content"]?[0]?["text"] == quoted,
            "request serializer round-trips Korean quotes newline slash and emoji exactly");
        Check((string)request["generation_config"]?["speech_config"]?[0]?["voice"] == voices[3].Id &&
            (string)request["response_format"]?["type"] == "audio" && (string)request["response_format"]?["mime_type"] == "audio/wav",
            "request selects intended catalogue identity and WAV response");
        Check((string)request["input"]?[0]?["content"]?[0]?["annotations"]?[0]?["type"] == "speech_metadata" &&
            (string)request["input"]?[0]?["content"]?[0]?["annotations"]?[0]?["style"] == GeminiSpeechPolicy.Style(1.4f, .7f),
            "delivery annotation carries actual policy style");
        Check((string)JObject.Parse(GeminiSpeechProtocol.CreateRequest("민들레", "unknown", float.NaN, float.NaN))
            ["generation_config"]?["speech_config"]?[0]?["voice"] == voices[0].Id,
            "corrupt request voice and numeric preferences safely fall back");
        foreach (string empty in new[] { null, "", " \n " })
        {
            bool rejected = false;
            try { GeminiSpeechProtocol.CreateRequest(empty, voices[0].Id, 1, 1); } catch (ArgumentException) { rejected = true; }
            Check(rejected, "empty speech text cannot issue a synthesis request");
        }
        string encoded = Convert.ToBase64String(valid);
        JObject Part(string data, string mime = "audio/wav") => new() { ["type"] = "audio", ["data"] = data, ["mime_type"] = mime };
        JObject Step(string type, params JToken[] parts) => new() { ["type"] = type, ["content"] = new JArray(parts) };
        JObject Response(params JToken[] steps) => new() { ["status"] = "completed", ["steps"] = new JArray(steps) };
        var success = Response(Step("model_output", Part(encoded)));
        Check(GeminiSpeechProtocol.TryReadAudio(success.ToString(), out decoded, out error) && decoded.Samples.Length == 5 && error == null,
            "completed model output decodes production PCM");
        var lastWins = Response(Step("model_output", Part(Convert.ToBase64String(stereo))), Step("user_input", Part("invalid")),
            Step("model_output", new JObject { ["type"] = "text", ["text"] = "ignored" }, Part(encoded)));
        Check(GeminiSpeechProtocol.TryReadAudio(lastWins.ToString(), out decoded, out _) && decoded.Samples.Length == 5 && decoded.Channels == 1,
            "last model audio wins and user audio/text cannot override it");
        Check(!GeminiSpeechProtocol.TryReadAudio(Response(Step("user_input", Part(encoded))).ToString(), out _, out _),
            "user audio is never treated as synthesized answer");
        var withoutStatus = (JObject)success.DeepClone(); withoutStatus.Remove("status");
        Check(GeminiSpeechProtocol.TryReadAudio(withoutStatus.ToString(), out _, out _), "successful audio supports response without optional status");
        foreach (string state in new[] { "in_progress", "failed", "requires_action", "cancelled", "" })
        {
            var pending = (JObject)success.DeepClone(); pending["status"] = state;
            Check(!GeminiSpeechProtocol.TryReadAudio(pending.ToString(), out _, out _), "non-completed response rejected even when audio is present");
        }
        foreach (string mime in new[] { "audio/wav", "audio/x-wav", null, "" })
            Check(GeminiSpeechProtocol.TryReadAudio(Response(Step("model_output", Part(encoded, mime))).ToString(), out _, out _),
                "WAV MIME aliases and omitted optional MIME accepted");
        foreach (string bad in new[]
        {
            null, "", "{", "[]", "null", "1", "{}", "{\"steps\":{}}", "{\"steps\":[null]}",
            "{\"steps\":[1]}", "{\"steps\":[{\"type\":\"model_output\",\"content\":[null]}]}",
            "{\"status\":{},\"steps\":[]}",
            Response(Step("model_output", Part("not base64!"))).ToString(),
            Response(Step("model_output", Part(Convert.ToBase64String(new byte[] { 0, 1, 2 })))).ToString(),
            Response(Step("model_output", Part(encoded, "audio/mpeg"))).ToString(),
            Response(Step("model_output", Part(encoded, "audio/pcm"))).ToString(),
            Response(Step("model_output", Part(encoded), Part(null))).ToString(),
            Response(Step("model_output", new JObject { ["type"] = "audio", ["data"] = new JObject() })).ToString(),
            Response(Step("model_output", new JObject { ["type"] = "audio", ["data"] = encoded, ["mime_type"] = new JArray() })).ToString()
        })
            Check(!GeminiSpeechProtocol.TryReadAudio(bad, out decoded, out error) && decoded == null && !string.IsNullOrEmpty(error),
                "malformed or unsupported response returns a safe terminal error");
        var actualWav = File.ReadAllBytes(Path.Combine(root, "Assets", "Resources", voices[0].SampleResource + ".wav"));
        Check(GeminiSpeechProtocol.TryReadAudio(Response(Step("model_output", Part(Convert.ToBase64String(actualWav)))).ToString(), out decoded, out error) &&
            decoded.DurationSeconds > 14 && decoded.DurationSeconds < 15 && error == null,
            "real provider WAV including metadata survives JSON/base64 protocol pipeline");
        Check(GeminiSpeechProtocol.FailureNotice(401) == GeminiSpeechProtocol.FailureNotice(403) &&
            GeminiSpeechProtocol.FailureNotice(429) != GeminiSpeechProtocol.FailureNotice(500) &&
            GeminiSpeechProtocol.FailureNotice(0) == GeminiSpeechProtocol.FailureNotice(503), "auth rate limit and connection status map to sanitized messages");
        foreach (long status in new long[] { 0, 400, 401, 403, 404, 429, 500, 503 })
            Check(!GeminiSpeechProtocol.FailureNotice(status).Contains("http", StringComparison.OrdinalIgnoreCase) &&
                !GeminiSpeechProtocol.FailureNotice(status).Contains(status.ToString()) && !string.IsNullOrWhiteSpace(GeminiSpeechProtocol.FailureNotice(status)),
                "failure notice omits technical status and remote payload");

        string Method(string file, string name) => CSharpSyntaxTree.ParseText(File.ReadAllText(Path.Combine(root, "Assets/script", file + ".cs")))
            .GetRoot().DescendantNodes().OfType<MethodDeclarationSyntax>().Single(m => m.Identifier.ValueText == name).ToString();
        string stop = Method("TTSManager", "Stop"), complete = Method("TTSManager", "CompleteSpeech");
        Check(stop.Contains("CancelGeminiSpeech()") && stop.Contains("!string.IsNullOrEmpty(stoppedId)") && !complete.Contains("!IsSpeaking") &&
            complete.Contains("utteranceId != currentUtteranceId"), "cancel pending synthesis terminates current utterance and stale completion cannot replace new speech");
        string play = Method("TTSManager.Gemini", "PlayGeminiAudio");
        Check(play.IndexOf("TryStartAudio()", StringComparison.Ordinal) < play.IndexOf("BeginSpeech(id)", StringComparison.Ordinal) &&
            play.Contains("AudioDataLoadState.Loaded") && play.Contains("OwnsSpeech(id)"), "talking starts only after loaded audio playback and current ownership check");
        string cancel = Method("TTSManager.Gemini", "CancelGeminiSpeech");
        Check(cancel.Contains("Abort()") && cancel.Contains("Dispose()") && cancel.Contains("StopCoroutine") && cancel.Contains("ReleaseGeminiAudio()"),
            "cancel releases active request coroutine and audio");
        string preview = Method("TTSManager.Gemini", "PreviewGeminiVoice");
        Check(preview.Contains("Resources.Load<AudioClip>") && !preview.Contains("SelectCloudVoice") && !preview.Contains("PlayerPrefs") &&
            !preview.Contains("SendWebRequest"), "audition uses bundled sample without saving a voice or contacting service");
        string send = Method("TTSManager.Gemini", "TrySendGeminiRequest");
        Check(send.Contains("SetRequestHeader(\"x-goog-api-key\"") && send.Contains("redirectLimit = 0") && !send.Contains("Debug.Log"),
            "credential travels only in request header without redirect or diagnostic logs");
        Console.WriteLine($"GEMINI SPEECH RESULT: {count} production catalogue/audio/protocol and supplementary source checks passed. No Unity rendering or device playback.");
    }
}
