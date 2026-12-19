using UnityEditor;
using UnityEngine;
using System.IO;
using ArcaneArchive.Core;
namespace ArcaneArchive.Visuals.Editor
{
 [InitializeOnLoad]
 internal static class ImmersionBaseline
 {
    static double next;
    static string log;
    static int frames;
    static float total;
    static ImmersionBaseline(){
        if(!Application.isBatchMode || !LibraryDataPaths.IsTest || System.Environment.GetEnvironmentVariable("CHIME_BASELINE")!="1")return;
        EditorApplication.playModeStateChanged+=State;
    }
    static void State(PlayModeStateChange state){
        if(state==PlayModeStateChange.EnteredPlayMode){
            log=Path.Combine(LibraryDataPaths.RequireIsolatedTestRoot(),"camera-"+System.DateTime.UtcNow.Ticks+".tsv");
            File.WriteAllText(log,"time\tscene\tposition\trotation\tfov\tpixels\tquality\tmeanMs\n");
            EditorApplication.update+=Sample;
        }
        if(state==PlayModeStateChange.EnteredEditMode){
            EditorApplication.update-=Sample;
            EditorApplication.delayCall+=()=>EditorApplication.Exit(0);
        }
    }
    public static void BadSlot(){
        string root=LibraryDataPaths.RequireIsolatedTestRoot();
        string folder=Path.Combine(root,"Stories");
        if(Directory.Exists(folder))throw new System.InvalidOperationException("Fresh profile required");
        var good=StorySlots.Create();
        var selected=Path.Combine(folder,"selected-slot.txt");
        var report=Path.Combine(root,"bad-id.txt");
        File.WriteAllText(selected,"invalid-id");
        try{
            var slot=StorySlots.Selected;
            if(slot!=null||string.IsNullOrEmpty(StorySlots.ReadError)||File.ReadAllText(selected)!="invalid-id")
                throw new System.InvalidOperationException("Bad ID is not isolated");
            Directory.CreateDirectory(Path.Combine(folder,"invalid-id"));
            if(StorySlots.All().Count!=1)throw new System.InvalidOperationException("Healthy slot inaccessible");
            StorySlots.Select(good.id);
            if(StorySlots.Selected?.id!=good.id)throw new System.InvalidOperationException("Recovery failed");
            File.WriteAllText(report,"PASS invalid identity preserved, healthy slot selectable");
        }catch(System.Exception e){File.WriteAllText(report,"FAIL "+e.Message);throw;}
    }
    static void Sample(){
        var c=Camera.main;
        if(!c || !EditorApplication.isPlaying)return;
        frames++;total+=Time.unscaledDeltaTime;
        if(EditorApplication.timeSinceStartup<next)return;
        next=EditorApplication.timeSinceStartup+.5;
        File.AppendAllText(log,$"{Time.realtimeSinceStartup:F2}\t{c.gameObject.scene.name}\t{c.transform.position:F3}\t{c.transform.eulerAngles:F2}\t{c.fieldOfView}\t{c.pixelWidth}x{c.pixelHeight}\t{QualitySettings.names[QualitySettings.GetQualityLevel()]}\t{total*1000/frames:F2}\n");
        frames=0;total=0;
    }
 }
}
