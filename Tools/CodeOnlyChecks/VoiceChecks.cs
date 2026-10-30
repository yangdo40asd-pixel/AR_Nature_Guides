internal static class VoiceChecks
{
    private sealed class Engine : INatureVoiceEngine
    {
        public readonly List<string> Calls = new();
        public bool Korean=true,Voice=true,Pitch=true,Rate=true;
        public bool SetKorean(){Calls.Add("language");return Korean;}
        public bool SelectVoice(string id){Calls.Add("voice:"+id);return Voice;}
        public bool SetPitch(float value){Calls.Add("pitch:"+value);return Pitch;}
        public bool SetRate(float value){Calls.Add("rate:"+value);return Rate;}
    }
    public static void Run(string root)
    {
        int count=0;
        void Check(bool ok,string label){if(!ok)throw new InvalidOperationException("FAIL voice: "+label);count++;}
        Check(NatureVoicePolicy.Pitch(float.NaN)==1.2f && NatureVoicePolicy.Rate(float.PositiveInfinity)==.9f,"bad numeric preferences default");
        Check(NatureVoicePolicy.Pitch(-1)==.8f && NatureVoicePolicy.Rate(50)==1.2f,"numeric preferences clamp");
        var options=NatureVoicePolicy.Available(new[]{new NatureVoiceOption("engine","b","ko",true),new NatureVoiceOption("engine","a","ko-KR",false),new NatureVoiceOption("engine","a","ko",false),new NatureVoiceOption("other","x","ko",false),new NatureVoiceOption("engine","english","en",false),new NatureVoiceOption("engine","missing","ko",false,false)},"engine");
        Check(options.Count==2 && options[0].Id=="a" && options[1].Network,"filter, deduplicate, stable order, network metadata");
        var engine=new Engine();
        var result=NatureVoicePolicy.Apply(engine,options,"engine","engine","b",1.3f,.8f);
        Check(result.Ready && result.Voice=="b" && string.Join(",",engine.Calls).StartsWith("language,voice:b,pitch:"),"language then selected voice then pitch/rate");
        engine=new Engine();result=NatureVoicePolicy.Apply(engine,options,"engine","old-engine","b",1.2f,.9f);
        Check(result.Ready && result.Voice=="" && !engine.Calls.Any(x=>x.StartsWith("voice")),"changed engine falls back");
        engine=new Engine{Voice=false};result=NatureVoicePolicy.Apply(engine,options,"engine","engine","a",1.2f,.9f);
        Check(result.Ready && result.Voice=="" && engine.Calls.Count(x=>x=="language")==2,"failed selection restores Korean default");
        engine=new Engine{Korean=false};result=NatureVoicePolicy.Apply(engine,options,"engine","engine","a",1.2f,.9f);
        Check(!result.Ready && engine.Calls.Count==1,"unsupported Korean does not speak another language");
        engine=new Engine{Pitch=false};result=NatureVoicePolicy.Apply(engine,options,"engine","engine","",1.4f,.9f);
        Check(!result.Ready && engine.Calls.Count(x=>x.StartsWith("pitch"))==2,"parameter failure checked and retried once");
        Check(NatureVoicePolicy.Available(null,"engine").Count==0 && NatureVoicePolicy.IsPreview("preview_3") && !NatureVoicePolicy.IsPreview("character_3"),"empty voice set and preview ownership");
        string ui=File.ReadAllText(Path.Combine(root,"Assets/script/NatureScreens.cs"));
        string tts=File.ReadAllText(Path.Combine(root,"Assets/script/TTSManager.cs"));
        string prefs=File.ReadAllText(Path.Combine(root,"Assets/script/NatureUiTheme.cs"));
        string director=File.ReadAllText(Path.Combine(root,"Assets/script/CharacterDirector.cs"));
        Check(ui.Contains("BuildVoicePreferences(content)") && ui.Contains("Slider.Direction.LeftToRight") && ui.Contains("SetValueWithoutNotify(value)"),"profile voice controls linked");
        Check(tts.Contains("NatureVoicePolicy.Apply") && tts.Contains("ApplyVoicePreferences())") && tts.Contains("SpeakInternal(text, false)"),"manual/automatic speech uses real settings policy");
        Check(director.Split("NatureVoicePolicy.IsPreview(utteranceId)").Length==4 && !tts.Contains("AppendLine("),"preview excluded from character events and chat history");
        Check(prefs.Contains("voiceSaveAt = Time.unscaledTime + .4f") && prefs.Contains("NatureVoicePreferenceStore") && prefs.Contains("voice.Reset()"),"preferences use production store with debounce");
        Check(tts.Contains("OnApplicationPause(bool paused)") && tts.Contains("FlushVoiceSave(true)") && ui.Contains("value != screen"),"preview and preferences cleaned on leave/pause");
        var numbers=new Dictionary<string,float>();var texts=new Dictionary<string,string>{{"Nature_AutoVoice","0"},{"Nature_Plants","keep"}};
        NatureVoicePreferenceStore Store()=>new((k,f)=>numbers.TryGetValue(k,out var v)?v:f,k=>texts.GetValueOrDefault(k,""),(k,v)=>numbers[k]=v,(k,v)=>texts[k]=v,k=>{numbers.Remove(k);texts.Remove(k);});
        var store=Store();Check(store.Pitch==1.2f&&store.Rate==.9f&&store.Id=="","default store values");
        store.Pitch=1.4f;store.Rate=.8f;store.Select("engine","b");var restored=Store();
        Check(restored.Pitch==1.4f&&restored.Rate==.8f&&restored.Id=="b"&&restored.Engine=="engine","reconstructed store restores numeric and voice identity");
        numbers["Nature_VoicePitch"]=float.NaN;Check(Store().Pitch==1.2f,"corrupt stored number repaired on read");
        store.Reset();Check(Store().Id==""&&Store().Pitch==1.2f&&texts["Nature_AutoVoice"]=="0"&&texts["Nature_Plants"]=="keep","reset leaves automatic playback and records intact");
        Console.WriteLine($"VOICE RESULT: {count} policy/source checks passed. No native voice enumeration or audio playback.");
    }
}
