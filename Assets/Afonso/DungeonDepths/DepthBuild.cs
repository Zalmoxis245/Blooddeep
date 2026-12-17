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
            bool changed=false;
            foreach(string p in new[]{DepthJourney.Path,DepthJourney.CourtPath}){
                if(!AssetDatabase.LoadAssetAtPath<SceneAsset>(p)||scenes.Any(s=>s.path==p))continue;
                scenes.Add(new EditorBuildSettingsScene(p,true));changed=true;
            }
            if(!changed)return;
            EditorBuildSettings.scenes=scenes.ToArray();
        }
    }
}
#endif

