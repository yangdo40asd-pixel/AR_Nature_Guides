using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;

// No Unity process or native Unity API is executed. Policy tests use linked production sources.
// Source contracts inspect the real method bodies; they do NOT prove runtime/UI behavior.
string root = Path.GetFullPath(args.Length > 0 ? args[0] : ".");
if (args.Contains("--probe-gemini-tts")) { await GeminiSpeechProbe.Run(root); return; }
int policyCount = 0, sourceCount = 0;
void Check(bool ok, string name, bool source = false)
{
    if (!ok) throw new InvalidOperationException("FAIL: " + name);
    if (source) sourceCount++; else policyCount++;
    Console.WriteLine($"PASS [{(source ? "source" : "policy")}] {name}");
}
var trees = new Dictionary<string, SyntaxNode>();
SyntaxNode Read(string file)
{
    if (!trees.TryGetValue(file, out var node))
    {
        var tree = CSharpSyntaxTree.ParseText(SourceFiles.Read(root, file),
            new CSharpParseOptions(preprocessorSymbols: new[] { "UNITY_ANDROID" }));
        if (tree.GetDiagnostics().Any(d => d.Severity == DiagnosticSeverity.Error))
            throw new InvalidOperationException("Syntax error: " + file);
        trees[file] = node = tree.GetRoot();
    }
    return node;
}
string Method(string file, string method) => Read(file).DescendantNodes().OfType<MethodDeclarationSyntax>()
    .Single(m => m.Identifier.ValueText == method).ToString();
bool Before(string body, string first, string second) => body.Contains(first) && body.Contains(second) &&
    body.IndexOf(first, StringComparison.Ordinal) < body.IndexOf(second, StringComparison.Ordinal);

Check(PlantCatalog.Count == 5 && PlantCatalog.TryGetLabel(1, out var name) && name == "민들레", "YOLO label mapping");
Check(!PlantCatalog.TryGetLabel(-1, out _) && !PlantCatalog.TryGetLabel(5, out _), "out-of-range labels rejected");
Check(PlantCatalog.Normalize(" 튤립 ") == "튤립" && PlantCatalog.Normalize(null) == null, "plant normalization");
foreach (var request in new[] { GeminiRequestType.Question, GeminiRequestType.Teacher })
    Check(!GeminiRequestPolicy.ShouldSaveToDictionary(request, false, "장미"), request + " does not save a discovery");
Check(GeminiRequestPolicy.ShouldSaveToDictionary(GeminiRequestType.Recognition, false, "민들레"), "recognition can save");
Check(!GeminiRequestPolicy.ShouldSaveToDictionary(GeminiRequestType.Recognition, true, "민들레"), "network fallback cannot save");
Check(!GeminiRequestPolicy.ShouldSaveToDictionary(GeminiRequestType.Recognition, false, "알 수 없는 식물"), "unknown cannot save");
Check(!GeminiRequestPolicy.ShouldShowDetailCard(GeminiRequestType.Question) && GeminiRequestPolicy.ShouldShowDetailCard(GeminiRequestType.Detail), "question/detail display policy");
var gate = new RecognitionRequestGate();
Check(gate.TryAcquire("민들레", 0, 8) && !gate.TryAcquire("민들레", 1, 8), "duplicate recognition throttled");
Check(gate.TryAcquire("장미", 2, 8) && gate.TryAcquire("장미", 10, 8), "new plant and cooldown boundary accepted");
gate.Reset();
Check(gate.TryAcquire("장미", 10, 8), "manual observation reset accepts same plant");
var response = new PlantCharacterResponse { emotion = "invalid", animation = "invalid" };
response.ApplySafeDefaults("장미");
Check(response.plantName == "장미" && response.Emotion == CharacterEmotion.Neutral && response.Animation == CharacterAnimation.Idle && !string.IsNullOrEmpty(response.dialogue), "invalid response fields default safely");
var fallback = PlantCharacterResponse.CreateNetworkFallback("민들레");
Check(fallback.Animation == CharacterAnimation.Encourage && fallback.Emotion == CharacterEmotion.Sad, "fallback encouragement policy");

string capture = Method("ARFrameProvider", "CaptureCurrentFrame");
Check(!capture.Contains("DisplayImagePreview") && capture.Contains("commands.Blit") && !Read("ARFrameProvider").ToString().Contains("m_IsCameraFrozen"), "camera capture stays live and is not gallery", true);
Check(Before(capture, "PlantContext.Clear(true)", "ExecuteInference") && capture.Contains("ReleaseTemporary") && capture.Contains("finally"), "capture resets context and releases GPU target", true);
Check(Method("AppScreenFlow", "PrepareScreenTransition").Contains("ResumeCamera") && Method("AppScreenFlow", "ShowMainExplore").Contains("NavigateTo") && !Method("AppScreenFlow", "OpenChat").Contains("ResumeCamera"), "root navigation releases observation; child chat preserves it", true);
Check(Method("GalleryManager", "DisplayImagePreview").Contains("ScreenSpaceOverlay") && Method("GalleryManager", "ClearGalleryPreview").Contains("Destroy(ownedPreviewTexture)"), "gallery uses own canvas and frees photos", true);
Check(Method("GalleryManager", "ExecuteGalleryPicker").Contains("IsCurrentPicker(generation)"), "late gallery callbacks guarded", true);
string cached = Method("GeminiManager", "DisplayCachedPlantInfo");
Check(cached.Contains("OpenDetail(entry)") && Method("AppScreenFlow", "OpenDetail").Contains("SelectNamedPlant(entry.plantName, entry.capturedPhotoBase64)"), "selected dictionary card supplies name and photo", true);
Check(Before(Method("PlantContext", "SelectNamedPlant"), "Clear()", "UpdateResolvedPlantName") && Method("PlantContext", "SelectNamedPlant").Contains("FormatException"), "named selection drops old AR/image context and handles corrupt photo", true);
var snapshot = Read("PlantContext").DescendantNodes().OfType<MethodDeclarationSyntax>().Single(m => m.Identifier.ValueText == "CaptureCurrentFrame");
var noTexture = snapshot.DescendantNodes().OfType<IfStatementSyntax>().First();
Check(!noTexture.Statement.ToString().Contains("LastCapturedJpgBytes = null"), "STT preserves saved JPEG without live texture", true);
foreach (var (file, method) in new[] { ("CharacterChatController", "OnMicButtonClicked"), ("TeacherProfilePanelManager", "BindMicButton"), ("UiButtonBinder", "BindVoiceAndTts") })
    Check(Method(file, method).Contains("ToggleSpeechRecognition()"), file + " mic toggles start/cancel", true);
Check(Method("STTManager", "StopSpeechRecognition").Contains("++listeningSession") && Method("STTManager", "IsCurrentSession").Contains("NatureQuestionGate.AcceptSpeech"), "cancel invalidates queued speech callbacks", true);
Check(Method("CharacterDirector", "ReplayLastDialogue").Contains("if (awaitingResponse || CurrentState == CharacterState.Listening) return"), "replay cannot override waiting/listening", true);
Check(Method("CharacterChatController", "SubmitUserQuestion").Contains("director.IsAwaitingResponse") && Method("STTManager", "StartSpeechRecognition").Contains("IsAwaitingResponse"), "text and voice cannot duplicate pending request", true);
Check(Method("GeminiManager", "SendTeacherConversationPost").Contains("request.timeout = 20"), "teacher request has deadline", true);
Check(Method("STTManager", "Update").Contains("listeningDeadline") && Method("TTSManager", "Update").Contains("speechDeadline"), "voice watchdogs terminate stalled sessions", true);
Check(!Method("YOLOVisualizer", "UpdateARVisuals").Contains("GetCameraFallbackPose") && Method("YOLOVisualizer", "Update").Contains("Clear2DBoxes"), "no invented AR depth or lingering live-camera boxes", true);
Check(Method("YOLOVisualizer", "Spawn2DScreenBox").Contains("NatureDetectionPolicy.TryProject") &&
    Method("YOLOVisualizer", "TryGetPhotoBounds").Contains("TryGetPreviewScreenRect(out photo)"), "gallery boxes share the actual fitted photo bounds", true);
Check(Method("GeminiManager", "SearchAndLoadSeasonImage").Split("generation != seasonImageGeneration").Length == 4, "all three seasonal-image async boundaries are guarded", true);
Check(Method("AppScreenFlow", "ClosePlantInfoCard").Contains("GoBack") && Method("AppScreenFlow", "GoBack").Contains("CancelPendingConversationRequests"), "closing detail uses return path and cancels when leaving saved observation", true);
Console.WriteLine($"RESULT: {policyCount} production policy tests + {sourceCount} static source contracts passed. Unity/device tests NOT run.");
RefactorChecks.Run();
PlanChecks.Run(root);
UiComponentChecks.Run(root);
ExploreUiChecks.Run(root);
TitleScreenChecks.Run(root);
ChatChecks.Run(root);
VoiceChecks.Run(root);
EffectChecks.Run(root);
IntegrationChecks.Run(root);
DetectionChecks.Run(root);
GeminiSpeechChecks.Run(root);
PlantDetailChecks.Run(root);
PlantDetailFlowChecks.Run(root);
GeminiPromptChecks.Run();
