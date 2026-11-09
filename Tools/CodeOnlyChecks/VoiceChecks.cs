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
        Check(NatureVoiceListPolicy.Classify(3,2,0,false)==NatureVoiceListState.Ready,"complete Korean choices are ready");
        Check(NatureVoiceListPolicy.Classify(0,0,0,false)==NatureVoiceListState.Empty,"successful empty enumeration differs from failure");
        Check(NatureVoiceListPolicy.Classify(3,0,0,false)==NatureVoiceListState.Empty,"English-only or uninstalled-only complete list has no Korean choices");
        Check(NatureVoiceListPolicy.Classify(0,0,0,true)==NatureVoiceListState.Failed,"null set or query exception is not an empty successful list");
        Check(NatureVoiceListPolicy.Classify(2,2,1,false)==NatureVoiceListState.Partial,"two healthy entries and one failed entry classify as partial");
        Check(NatureVoiceListPolicy.Classify(2,1,0,true)==NatureVoiceListState.Partial,"iterator failure after healthy entries is partial");
        Check(NatureVoiceListPolicy.Classify(0,0,2,false)==NatureVoiceListState.Failed,"all entries failed cannot claim successful enumeration");
        foreach(var state in new[]{NatureVoiceListState.Loading,NatureVoiceListState.Partial,NatureVoiceListState.Failed})
            Check(NatureVoiceListPolicy.PreserveSelection(state,"saved-voice","") && !NatureVoiceListPolicy.Complete(state),"incomplete "+state+" does not erase saved choice");
        Check(!NatureVoiceListPolicy.PreserveSelection(NatureVoiceListState.Ready,"removed","") &&
            !NatureVoiceListPolicy.PreserveSelection(NatureVoiceListState.Empty,"removed",""),"authoritative missing voice can restore default");
        Check(!NatureVoiceListPolicy.PreserveSelection(NatureVoiceListState.Partial,"saved","saved"),"successfully applied voice may persist even when other entries fail");
        Check(NatureVoiceListPolicy.Notice(NatureVoiceListState.Failed,0)!=NatureVoiceListPolicy.Notice(NatureVoiceListState.Empty,0) &&
            NatureVoiceListPolicy.Notice(NatureVoiceListState.Partial,2)!=NatureVoiceListPolicy.Notice(NatureVoiceListState.Ready,2),"lookup failure, unavailable choices and partial results have distinct notices");
        Check(tts.Contains("VoiceListState != NatureVoiceListState.Ready ? VoiceListNotice") && tts.Contains("NatureVoiceListPolicy.PreserveSelection"),"source: speech success preserves enumeration notice and transient saved preference");
        Check(tts.Contains("finally { voice?.Dispose(); }") && tts.Contains("retainCache") && tts.Contains("staged.Add(id, voice)"),"source: native enumeration isolates entries, stages ownership and retains compatible cache");
        Check(tts.Contains("if (!CanRefreshVoices) return") && tts.Contains("if (!focused || !refreshAfterSettings) return") &&
            tts.Contains("refreshAfterSettings = false") && tts.Contains("InitializeNativeTTS();"),"source: refresh bounded to explicit action/settings return and recreates changed default engine");
        Check(tts.Contains("com.android.settings.TTS_SETTINGS") && tts.Contains("android.settings.ACCESSIBILITY_SETTINGS"),"source: settings launch has OEM fallback");
        Check(tts.Contains("Time.realtimeSinceStartup > nativeInitDeadline") && tts.Contains("generation != nativeGeneration") &&
            tts.Contains("if (!nativeReady || ttsObject == null)"),"source: initialization timeout permits retry and rejects late callbacks");
        int noticeGetter=tts.IndexOf("public string VoiceNotice",StringComparison.Ordinal);
        int actionPriority=tts.IndexOf("!string.IsNullOrEmpty(actionableNotice) ? actionableNotice",noticeGetter,StringComparison.Ordinal);
        int listPriority=tts.IndexOf("VoiceListState != NatureVoiceListState.Ready ? VoiceListNotice",noticeGetter,StringComparison.Ordinal);
        Check(actionPriority>noticeGetter && listPriority>actionPriority && tts.Contains("actionableNotice = error;") &&
            tts.Contains("actionableNotice = applied.Ready ? null : applied.Notice;"),"source: speech/settings errors override list hints; successful apply clears only actionable error");
        Check(tts.Contains("using (AndroidJavaObject currentActivity =") &&
            tts.Contains("if (disposed || (generation >= 0 && generation != nativeGeneration)) return;") &&
            tts.Contains("mainThreadActions.Enqueue(() => { if (!disposed) CompleteSpeech(utteranceId); });"),"source: activity reference scoped and late init/completion closures reject disposal");
        int destroy=tts.IndexOf("private void OnDestroy()",StringComparison.Ordinal);
        int disposedFlag=tts.IndexOf("disposed = true;",destroy,StringComparison.Ordinal);
        int generationReset=tts.IndexOf("++nativeGeneration;",destroy,StringComparison.Ordinal);
        int clearQueue=tts.IndexOf("while (mainThreadActions.TryDequeue(out _))",destroy,StringComparison.Ordinal);
        int stop=tts.IndexOf("Stop();",destroy,StringComparison.Ordinal);
        Check(disposedFlag>destroy && generationReset>disposedFlag && clearQueue>generationReset && stop>clearQueue &&
            tts.Contains("try { ttsObject.Call(\"shutdown\"); }") && tts.Contains("try { ttsObject.Dispose(); }") &&
            tts.Contains("OnSpeechStarted = null; OnSpeechCompleted = null; OnSpeechError = null;"),"source: dispose invalidates callbacks before stopping and shutdown failure cannot skip reference/event cleanup");
        var manifest=System.Xml.Linq.XDocument.Parse("<manifest xmlns:android='http://schemas.android.com/apk/res/android'><queries><package android:name='preserve.package'/><intent><action android:name='preserve.action'/></intent></queries><application><activity android:name='preserve.Activity'/></application></manifest>");
        NatureAndroidManifest.Configure(manifest);NatureAndroidManifest.Configure(manifest);
        System.Xml.Linq.XNamespace ns="http://schemas.android.com/apk/res/android";
        Check(manifest.Descendants("action").Count(x=>(string)x.Attribute(ns+"name")=="android.intent.action.TTS_SERVICE")==1 &&
            manifest.Descendants("action").Any(x=>(string)x.Attribute(ns+"name")=="preserve.action") &&
            manifest.Descendants("package").Single().Attribute(ns+"name").Value=="preserve.package" &&
            manifest.Descendants("activity").Single().Attribute(ns+"name").Value=="preserve.Activity","TTS package visibility declaration is idempotent and preserves existing manifest contents");
        Console.WriteLine($"VOICE RESULT: {count} policy/source checks passed. No native voice enumeration or audio playback.");
    }
}
