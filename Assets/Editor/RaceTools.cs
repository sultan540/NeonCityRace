using System;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.Build.Reporting;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

public static class RaceTools
{
    static readonly string[] Tracks = {
        "Assets/Scenes/NeonDowntown.unity", "Assets/Scenes/NeonSkyline.unity"
    };

    static void Require(bool match, string message)
    {
        if (!match) throw new InvalidOperationException("Neon City Racing / " + message);
    }

    static T[] Components<T>(Scene scene) where T : Component
    {
        return scene.GetRootGameObjects().SelectMany(root => root.GetComponentsInChildren<T>()).ToArray();
    }

    [MenuItem("Neon City/Validate Both Tracks")]
    public static void Validate()
    {
        Require(!EditorApplication.isPlaying, "Stop Play mode before checking the saved tracks.");
        Require(EditorBuildSettings.scenes.Where(s=>s.enabled).Select(s=>s.path).SequenceEqual(Tracks),
                "Check the order of enabled scenes in Build Settings.");
        Require(LayerMask.NameToLayer("Road") == 8,"Layer 8 must be named Road.");
        foreach (string path in Tracks)
        {
            Scene s = SceneManager.GetSceneByPath(path);
            bool alreadyOpen = s.isLoaded;
            if (!alreadyOpen) s = EditorSceneManager.OpenScene(path,OpenSceneMode.Additive);
            try
            {
                var cars = Components<RaceCarController>(s).OrderBy(c=>c.player).ToArray();
                var gates = Components<RaceGate>(s).OrderBy(g=>g.gateIndex).ToArray();
                var pads = Components<TrackTile>(s);
                Require(Components<RaceMenu>(s).Length == 1, path+" needs one race manager.");
                Require(cars.Length == 2 && cars[0].player==1 && cars[1].player==2, path+" needs both drivers.");
                Require(cars[0].followCamera != cars[1].followCamera,path+" needs separate cameras.");
                Require(Components<AudioListener>(s).Count(a=>a.enabled)==1,path+" needs one active listener.");
                foreach (var c in cars)
                    Require(c.followCamera && c.GetComponent<Rigidbody>() && c.GetComponent<BoxCollider>() &&
                        c.collisionSound && c.GetComponent<AudioSource>().clip && c.GetComponentInChildren<MeshRenderer>(),
                        path+" has missing references on player "+c.player);
                Require(gates.Length == 5,path+" needs four gates and one finish.");
                for (int j=0; j<gates.Length; j++)
                {
                    var gate = gates[j];
                    Require(gate.gateIndex == j+1 && gate.GetComponent<BoxCollider>().isTrigger &&
                        (j==0 || gate.transform.position.z>gates[j-1].transform.position.z),
                        path+" has invalid gate "+(j+1));
                }
                foreach (TrackTile.Kind kind in Enum.GetValues(typeof(TrackTile.Kind)))
                    Require(pads.Any(p=>p.kind==kind),path+" lacks "+kind);
                foreach (var pad in pads)
                {
                    var box=pad.GetComponent<BoxCollider>();
                    Require(box && box.enabled && box.isTrigger && pad.activationSound,path+" has an invalid pad.");
                    if (pad.kind==TrackTile.Kind.Jump) Require(pad.effect,path+" has a missing jump effect.");
                }
                foreach (Transform t in Components<Transform>(s))
                    Require(t.GetComponents<Component>().All(c=>c!=null),path+" has a missing script on "+t.name);
            }
            finally { if (!alreadyOpen) EditorSceneManager.CloseScene(s,true); }
        }
        foreach (var key in new[]{"Display","Labels","Thunder","Phantom","Plasma","SkylineRoute",
                  "DowntownRoute","Sound/Pulse","Sound/Tick","Sound/Go","Sound/Nitro","Sound/Win"})
            Require(Resources.Load(key),"Missing resource "+key);
        foreach (string id in AssetDatabase.FindAssets("t:Shader",new[]{"Assets/Shaders"}))
        {
            var shader = AssetDatabase.LoadAssetAtPath<Shader>(AssetDatabase.GUIDToAssetPath(id));
            Require(shader && shader.isSupported,"Shader check failed for "+id);
        }
        Debug.Log("Neon City Racing: both scenes passed the asset and component checks.");
    }

    [MenuItem("Neon City/Build Windows x64")]
    public static void BuildWindows()
    {
        Validate();
        Require(BuildPipeline.IsBuildTargetSupported(BuildTargetGroup.Standalone,BuildTarget.StandaloneWindows64),
                "Install Windows Build Support for this Unity editor in Unity Hub.");
        string folder = Path.Combine(Directory.GetCurrentDirectory(),"Builds","Windows");
        Directory.CreateDirectory(folder);
        string exe = Path.Combine(folder,"NeonCityRacing.exe");
        BuildReport report = BuildPipeline.BuildPlayer(Tracks,exe,BuildTarget.StandaloneWindows64,BuildOptions.None);
        Require(report.summary.result==BuildResult.Succeeded && File.Exists(exe),"The Windows build failed. Check the Console.");
        Debug.Log("Windows player saved in "+folder);
    }
}
