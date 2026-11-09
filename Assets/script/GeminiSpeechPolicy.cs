using System;
using System.Collections.Generic;

/// <summary>Stable public voice IDs; names describe comparison roles rather than real speaker identities.</summary>
public sealed class GeminiVoicePreset
{
    public readonly string Id, Name, Description, SampleResource;
    public GeminiVoicePreset(string id, string name, string description, string sampleResource)
    { Id = id; Name = name; Description = description; SampleResource = sampleResource; }
}

public static class GeminiSpeechPolicy
{
    public const string Engine = "gemini-tts";
    public const string Model = "gemini-3.8-flash-tts";
    public const string PreviewText = "안녕! 만나서 반가워. 오늘은 민들레를 함께 살펴볼까? 노란 꽃이 지면 하얀 솜털 씨앗이 생겨. 바람을 타고 어디로 날아가는지 함께 찾아보자!";
    private static readonly IReadOnlyList<GeminiVoicePreset> voices = Array.AsReadOnly(new[]
    {
        new GeminiVoicePreset("ko-kr-tutor-3", "여자 선생님 A", "또렷하고 경쾌한 설명", "VoiceSamples/teacher_female_a"),
        new GeminiVoicePreset("ko-kr-training-6", "여자 선생님 B", "밝고 가벼운 교육 진행", "VoiceSamples/teacher_female_b"),
        new GeminiVoicePreset("ko-kr-tutor-12", "남자 선생님 A", "또렷하고 의욕적인 설명", "VoiceSamples/teacher_male_a"),
        new GeminiVoicePreset("ko-kr-storyteller-10", "남자 선생님 B", "차분하고 친근한 자연 해설", "VoiceSamples/teacher_male_b"),
        new GeminiVoicePreset("ko-kr-storyteller-2", "연륜 있는 여성", "따뜻한 대화형 자연 이야기", "VoiceSamples/elder_female"),
        new GeminiVoicePreset("ko-kr-concierge-7", "연륜 있는 남성", "온화하고 여유 있는 안내", "VoiceSamples/elder_male")
    });
    public static IReadOnlyList<GeminiVoicePreset> Voices => voices;
    public static GeminiVoicePreset Find(string id)
    {
        foreach (var voice in voices) if (string.Equals(voice.Id, id, StringComparison.Ordinal)) return voice;
        return voices[0];
    }

    // Prompted delivery is an instruction, not a guarantee of exact Hz or words-per-minute.
    public static string Style(float pitch, float rate)
    {
        pitch = NatureVoicePolicy.Pitch(pitch); rate = NatureVoicePolicy.Rate(rate);
        string tone = pitch > 1.25f ? "Use a gently higher, brighter vocal pitch." :
            pitch < 1.0f ? "Use a gently lower, calmer vocal pitch." : "Keep a natural, comfortable vocal pitch.";
        string pace = rate < .85f ? "Speak slowly, with clear pauses between sentences." :
            rate > 1.05f ? "Speak at a slightly brisk but clearly understandable pace." : "Speak at a relaxed, clear pace.";
        return "Read only the supplied Korean text, exactly as written. Warm, friendly teacher explaining nature to an elementary-school student. " +
            "Keep the chosen adult voice identity. " + tone + " " + pace;
    }
}

public sealed class WavePcmData
{
    public readonly float[] Samples;
    public readonly int Channels, Frequency;
    public float DurationSeconds => Samples.Length / (float)(Channels * Frequency);
    public WavePcmData(float[] samples, int channels, int frequency)
    { Samples = samples; Channels = channels; Frequency = frequency; }
}

/// <summary>Bounded little-endian PCM16 WAV decoder. Skips metadata and RIFF padding, never treats a WAV header as audio.</summary>
public static class WavePcmDecoder
{
    public const int MaximumBytes = 32 * 1024 * 1024;
    public const int MaximumSeconds = 180;

    public static bool TryDecode(byte[] bytes, out WavePcmData audio, out string error)
    {
        audio = null; error = "지원하지 않거나 손상된 음성 파일이에요.";
        if (bytes == null || bytes.Length < 12 || bytes.Length > MaximumBytes ||
            !Tag(bytes, 0, "RIFF") || !Tag(bytes, 8, "WAVE")) return false;
        long end = U32(bytes, 4) + 8L;
        if (end < 12 || end > bytes.Length) return false;
        int channels = 0, frequency = 0, blockAlign = 0, dataStart = -1, dataSize = 0;
        bool format = false;
        long position = 12;
        while (position < end)
        {
            if (end - position < 8) return false;
            int offset = (int)position;
            uint size = U32(bytes, offset + 4);
            long payload = position + 8;
            long next = payload + size + (size & 1);
            if (next > end) return false;
            if (Tag(bytes, offset, "fmt ") && !format)
            {
                if (size < 16) return false;
                int start = (int)payload;
                if (U16(bytes, start) != 1 || U16(bytes, start + 14) != 16) return false;
                channels = U16(bytes, start + 2);
                uint sampleRate = U32(bytes, start + 4);
                blockAlign = U16(bytes, start + 12);
                if ((channels != 1 && channels != 2) || sampleRate < 8000 || sampleRate > 96000 ||
                    blockAlign != channels * 2 || U32(bytes, start + 8) != sampleRate * blockAlign) return false;
                frequency = (int)sampleRate; format = true;
            }
            else if (Tag(bytes, offset, "data") && dataStart < 0)
            { dataStart = (int)payload; dataSize = (int)size; }
            position = next;
        }
        if (!format || dataStart < 0 || dataSize == 0 || dataSize % blockAlign != 0 ||
            dataSize / blockAlign > (long)frequency * MaximumSeconds) return false;
        var samples = new float[dataSize / 2];
        for (int i = 0; i < samples.Length; i++)
            samples[i] = unchecked((short)U16(bytes, dataStart + i * 2)) / 32768f;
        audio = new WavePcmData(samples, channels, frequency); error = null;
        return true;
    }

    private static int U16(byte[] bytes, int start) => bytes[start] | bytes[start + 1] << 8;
    private static uint U32(byte[] bytes, int start) =>
        (uint)bytes[start] | (uint)bytes[start + 1] << 8 | (uint)bytes[start + 2] << 16 | (uint)bytes[start + 3] << 24;
    private static bool Tag(byte[] bytes, int start, string tag) =>
        bytes[start] == tag[0] && bytes[start + 1] == tag[1] && bytes[start + 2] == tag[2] && bytes[start + 3] == tag[3];
}
