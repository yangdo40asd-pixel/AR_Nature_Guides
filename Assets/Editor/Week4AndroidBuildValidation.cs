#if UNITY_EDITOR
using System;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.Build.Reporting;
using UnityEngine;

/// <summary>
/// Week 4 Android 조건부 코드까지 컴파일하는 검증용 빌드 진입점.
/// 결과 APK는 프로젝트 밖의 임시 폴더에 생성한다.
/// </summary>
public static class Week4AndroidBuildValidation
{
    private const string OutputPath =
        "C:/Users/admin_25/AppData/Local/Temp/AR_Nature_Guides_Week4_validation.apk";

    public static void Build()
    {
        string[] scenes = EditorBuildSettings.scenes
            .Where(scene => scene.enabled)
            .Select(scene => scene.path)
            .ToArray();

        if (scenes.Length == 0)
            throw new InvalidOperationException("활성화된 빌드 씬이 없습니다.");

        Directory.CreateDirectory(Path.GetDirectoryName(OutputPath));

        BuildPlayerOptions options = new BuildPlayerOptions
        {
            scenes = scenes,
            locationPathName = OutputPath,
            target = BuildTarget.Android,
            options = BuildOptions.Development
        };

        BuildReport report = BuildPipeline.BuildPlayer(options);
        BuildSummary summary = report.summary;

        if (summary.result != BuildResult.Succeeded)
            throw new InvalidOperationException(
                $"Android 검증 빌드 실패: {summary.result}, 오류 {summary.totalErrors}개");

        Debug.Log(
            $"[Week4AndroidBuild] PASS — {OutputPath}, " +
            $"크기 {summary.totalSize} bytes, 경고 {summary.totalWarnings}개");
    }
}
#endif
