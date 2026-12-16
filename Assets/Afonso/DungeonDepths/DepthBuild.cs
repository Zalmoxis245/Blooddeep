#if UNITY_EDITOR
using UnityEditor;
using System.Collections.Generic;
using System.Linq;
namespace BloodDeep.Afonso
{
    // Append only the new scene, keeping every existing build index intact.
    [InitializeOnLoad]
    static class DepthBuild
    {
        static DepthBuild(){ EditorApplication.delayCall+=Register; }
        static void Register(){
            if(!AssetDatabase.LoadAssetAtPath<SceneAsset>(DepthJourney.Path))return;
            var scenes=new List<EditorBuildSettingsScene>(EditorBuildSettings.scenes);
            if(scenes.Any(s=>s.path==DepthJourney.Path))return;
            scenes.Add(new EditorBuildSettingsScene(DepthJourney.Path,true));
            EditorBuildSettings.scenes=scenes.ToArray();
        }
    }
}
#endif
