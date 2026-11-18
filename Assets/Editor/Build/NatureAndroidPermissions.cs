using System.IO;
using System.Linq;
using System.Xml.Linq;
#if UNITY_EDITOR && UNITY_ANDROID
using UnityEditor.Android;

/// <summary>Declare permissions without prompting at launch; runtime buttons own requests.</summary>
public sealed class NatureAndroidPermissions : IPostGenerateGradleAndroidProject
{
    public int callbackOrder => 100;
    public void OnPostGenerateGradleAndroidProject(string path)
    {
        string file = Path.Combine(path, "src", "main", "AndroidManifest.xml");
        var document = XDocument.Load(file);
        NatureAndroidManifest.Configure(document);
        document.Save(file);
    }
}
#endif

public static class NatureAndroidManifest
{
    public static void Configure(XDocument document)
    {
        var manifest = document.Root;
        XNamespace android = "http://schemas.android.com/apk/res/android";
        foreach (string name in new[] { "android.permission.CAMERA", "android.permission.RECORD_AUDIO" })
            if (!manifest.Elements("uses-permission").Any(e => (string)e.Attribute(android + "name") == name))
                manifest.Add(new XElement("uses-permission", new XAttribute(android + "name", name)));
        // Android 11+ package visibility: permit discovery of installed speech synthesis services.
        var queries = manifest.Element("queries");
        if (queries == null) { queries = new XElement("queries"); manifest.Add(queries); }
        const string ttsService = "android.intent.action.TTS_SERVICE";
        if (!manifest.Elements("queries").Elements("intent").Elements("action").Any(e => (string)e.Attribute(android + "name") == ttsService))
            queries.Add(new XElement("intent", new XElement("action", new XAttribute(android + "name", ttsService))));
        var application = manifest.Element("application");
        if (application == null) throw new InvalidDataException("Generated Android manifest has no application element.");
        const string key = "unityplayer.SkipPermissionsDialog";
        var setting = application.Elements("meta-data").FirstOrDefault(e => (string)e.Attribute(android + "name") == key);
        if (setting == null) { setting = new XElement("meta-data", new XAttribute(android + "name", key)); application.Add(setting); }
        setting.SetAttributeValue(android + "value", "true");
    }
}
