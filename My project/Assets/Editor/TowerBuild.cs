using UnityEditor;
using UnityEditor.Build.Reporting;
public static class TowerBuild {
    [MenuItem("Tower/Build Windows")]
    public static void Windows(){
        var result=BuildPipeline.BuildPlayer(new[]{"Assets/Scenes/SampleScene.unity"},"Build/DreamOfCircle.exe",BuildTarget.StandaloneWindows64,BuildOptions.None);
        if(result.summary.result!=BuildResult.Succeeded)throw new System.Exception("Build failed");
    }
}
