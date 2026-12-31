using System.IO;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;
using UnityEngine;

/// <summary>
/// بناء APK بنقرة واحدة من داخل محرر Unity.
/// من قائمة Naeem في أعلى المحرر:
///  1) Setup Android Settings — يضبط اسم اللعبة وحزمتها واتجاهها
///     العمودي وأيقونتها وإصدارها ومعمارية ARM64 مع IL2CPP.
///  2) Build Android APK — يبني الملف إلى Builds/MountainCar.apk
///     ويفتح مجلده عند النجاح.
/// يتطلب تثبيت وحدة Android Build Support مع SDK وNDK وOpenJDK
/// من Unity Hub. التوقيع الافتراضي التجريبي يكفي للتجربة على
/// الهاتف؛ للنشر على متجر يلزم مفتاح توقيع خاص من Player Settings.
/// أسماء القوائم بالإنجليزية لأن محرر Unity لا يشكّل العربية.
/// </summary>
public static class AndroidBuild
{
    private const string ScenePath = "Assets/Scenes/Main.unity";
    private const string IconPath = "Assets/AppIcon.png";
    private const string OutputFolder = "Builds";
    private const string OutputName = "MountainCar.apk";

    [MenuItem("Naeem/1 - Setup Android Settings")]
    public static void SetupAndroidSettings()
    {
        ApplySettings();
        AssetDatabase.SaveAssets();
        EditorUtility.DisplayDialog("Android Settings Ready",
            "Product: Mountain Car\n"
            + "Package: com.naim.mountaincar\n"
            + "Orientation: Landscape\n"
            + "Architecture: ARM64 + IL2CPP\n"
            + "Minimum Android: API 24\n\n"
            + "Now choose: Naeem > 2 - Build Android APK",
            "OK");
    }

    [MenuItem("Naeem/2 - Build Android APK")]
    public static void BuildAndroidApk()
    {
        BuildReport report = Build();
        if (report == null) return;

        if (report.summary.result == BuildResult.Succeeded)
        {
            string apkPath = Path.Combine(
                Directory.GetCurrentDirectory(), OutputFolder, OutputName);
            EditorUtility.DisplayDialog("APK Build Succeeded",
                "Saved to:\n" + apkPath + "\n\nSize: "
                + (report.summary.totalSize / (1024 * 1024)) + " MB",
                "OK");
            EditorUtility.RevealInFinder(apkPath);
        }
        else
        {
            EditorUtility.DisplayDialog("APK Build Failed",
                "Result: " + report.summary.result
                + "\nOpen Window > Console to see the exact error, "
                + "then send a screenshot of it.",
                "OK");
        }
    }

    /// <summary>نقطة دخول للبناء من سطر الأوامر (batchmode).</summary>
    public static void BuildFromCommandLine()
    {
        BuildReport report = Build();
        bool ok = report != null
            && report.summary.result == BuildResult.Succeeded;
        EditorApplication.Exit(ok ? 0 : 1);
    }

    private static BuildReport Build()
    {
        ApplySettings();

        if (EditorUserBuildSettings.activeBuildTarget != BuildTarget.Android)
        {
            bool switched = EditorUserBuildSettings.SwitchActiveBuildTarget(
                BuildTargetGroup.Android, BuildTarget.Android);
            if (!switched)
            {
                EditorUtility.DisplayDialog("Android Module Missing",
                    "Could not switch to Android. Install "
                    + "\"Android Build Support\" (with SDK, NDK and "
                    + "OpenJDK) for this editor in Unity Hub, "
                    + "then try again.",
                    "OK");
                return null;
            }
        }

        Directory.CreateDirectory(OutputFolder);
        var options = new BuildPlayerOptions
        {
            scenes = new[] { ScenePath },
            locationPathName = Path.Combine(OutputFolder, OutputName),
            target = BuildTarget.Android,
            options = BuildOptions.None
        };
        Debug.Log("Building APK to " + options.locationPathName);
        return BuildPipeline.BuildPlayer(options);
    }

    private static void ApplySettings()
    {
        PlayerSettings.companyName = "Naeem";
        PlayerSettings.productName = "لعبة الحروف العربية";
        PlayerSettings.bundleVersion = "1.0";
        PlayerSettings.SetApplicationIdentifier(
            NamedBuildTarget.Android, "com.naim.mountaincar");

        // اتجاه عمودي ثابت كما صُممت الشاشات
        PlayerSettings.defaultInterfaceOrientation = UIOrientation.Landscape;
        PlayerSettings.allowedAutorotateToLandscapeLeft = false;
        PlayerSettings.allowedAutorotateToLandscapeRight = false;
        PlayerSettings.allowedAutorotateToLandscape = true;
        PlayerSettings.allowedAutorotateToLandscapeUpsideDown = false;

        // أندرويد: حديث بما يكفي ومتوافق مع أغلب الهواتف
        PlayerSettings.Android.bundleVersionCode = 1;
        PlayerSettings.Android.minSdkVersion = AndroidSdkVersions.AndroidApiLevel24;
        PlayerSettings.Android.targetSdkVersion = AndroidSdkVersions.AndroidApiLevelAuto;
        PlayerSettings.Android.targetArchitectures = AndroidArchitecture.ARM64;
        PlayerSettings.Android.forceInternetPermission = false;
        PlayerSettings.Android.useCustomKeystore = false;
        PlayerSettings.SetScriptingBackend(
            NamedBuildTarget.Android, ScriptingImplementation.IL2CPP);

        // أيقونة اللعبة الأصلية
        var icon = AssetDatabase.LoadAssetAtPath<Texture2D>(IconPath);
        if (icon != null)
        {
            PlayerSettings.SetIconsForTargetGroup(
                BuildTargetGroup.Android, new[] { icon });
        }
        else
        {
            Debug.LogWarning("App icon not found at " + IconPath);
        }
    }
}
