using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Threading.Tasks;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UIElements;
using VRC.Core;
using VRC.SDK3.Editor;
using VRC.SDKBase.Editor.Api;
using VRC.SDKBase.Editor.Elements;

/// Uploads the house builder to VRChat for each platform in turn, using the account signed in to the SDK.
/// Does nothing unless Upload/request.json exists; "world.sh upload" writes that file.
/// It never signs in and never makes a world public. What happened is in Upload/log.txt.
[InitializeOnLoad]
public static class WorldUpload
{
    [Serializable] class Job { public string scene, name, description, disclosure, thumbnail; public int capacity, recommended, index; public string[] platforms; public bool copyrightAccepted, started; }

    const string Dir = "Upload", Request = Dir + "/request.json", IdFile = Dir + "/world-id.txt";
    static bool _busy;
    static double _next, _since;
    static PipelineManager _pm;
    static string _id;

    static WorldUpload() { EditorApplication.update += Tick; }

    static void Log(string s)
    {
        File.AppendAllText(Dir + "/log.txt", DateTime.Now.ToString("HH:mm:ss ") + s + "\n");
        Debug.Log("[WorldUpload] " + s);
    }

    static void Save(Job j) { File.WriteAllText(Request, JsonUtility.ToJson(j, true)); }
    static void Stop(string why) { Log("STOPPED: " + why); File.Delete(Request); _busy = false; _since = 0; }

    static void Tick()
    {
        // Until VRChat knows a new world, the SDK panel takes its id for someone else's and blanks it every second.
        if (_busy && _pm != null && !string.IsNullOrEmpty(_id) && _pm.blueprintId != _id) _pm.blueprintId = _id;
        if (EditorApplication.timeSinceStartup < _next) return;
        _next = EditorApplication.timeSinceStartup + 1;
        if (!File.Exists(Request)) return;
        if (_busy) { AcceptCopyright(); return; }
        if (EditorApplication.isCompiling || EditorApplication.isUpdating || EditorApplication.isPlayingOrWillChangePlaymode || BuildPipeline.isBuildingPlayer) return;
        Job j = null;
        try
        {
            j = JsonUtility.FromJson<Job>(File.ReadAllText(Request));
            if (j.started) { Stop("the editor reloaded in the middle of an upload; look at the world on vrchat.com before trying again"); return; }
            var active = EditorSceneManager.GetActiveScene();
            if (active.path != j.scene)
            {
                if (active.isDirty) { Stop("the open scene has unsaved changes"); return; }
                EditorSceneManager.OpenScene(j.scene);
            }
            if (j.index >= j.platforms.Length)
            {
                Log("DONE");
                File.Delete(Request);
                return;
            }
            var target = (BuildTarget)Enum.Parse(typeof(BuildTarget), j.platforms[j.index]);
            if (EditorUserBuildSettings.activeBuildTarget != target)
            {
                Log("switching to " + target);
                EditorUserBuildSettings.androidBuildSubtarget = MobileTextureSubtarget.ASTC;
                if (!EditorUserBuildSettings.SwitchActiveBuildTarget(BuildPipeline.GetBuildTargetGroup(target), target)) Stop("could not switch to " + target);
                return;
            }
            if (VRCSdkControlPanel.window == null)
            {
                // the Builder tab; this settings class is not visible from here by name
                AppDomain.CurrentDomain.GetAssemblies().SelectMany(a => { try { return a.GetTypes(); } catch { return Type.EmptyTypes; } })
                    .First(t => t.Name == "VRCSettings").GetMember("ActiveWindowPanel", BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Static).ToList()
                    .ForEach(m => { if (m is PropertyInfo p) p.SetValue(null, 1); else if (m is FieldInfo f) f.SetValue(null, 1); });
                EditorApplication.ExecuteMenuItem("VRChat SDK/Show Control Panel");
            }
            if (_since == 0) { _since = EditorApplication.timeSinceStartup; return; }
            double waited = EditorApplication.timeSinceStartup - _since;
            if (APIUser.CurrentUser == null || !APIUser.IsLoggedIn) { if (waited > 90) Stop("the SDK is not signed in"); return; }
            if (waited < 5) return; // let the panel finish drawing
            if (!APIUser.CurrentUser.canPublishWorlds) { Stop("this account may not publish worlds yet"); return; }
            _busy = true;
            Upload(j, target);
        }
        catch (Exception e) { Stop(e.ToString()); }
    }

    static async void Upload(Job j, BuildTarget target)
    {
        try
        {
            if (!VRCSdkControlPanel.TryGetBuilder<IVRCSdkWorldBuilderApi>(out var builder)) { Stop("the SDK panel has no world builder"); return; }
            var pm = UnityEngine.Object.FindObjectsOfType<PipelineManager>().Single();
            string id = File.Exists(IdFile) ? File.ReadAllText(IdFile).Trim() : "";
            bool update = id.Length > 0;
            if (update) pm.blueprintId = id;
            else if (string.IsNullOrWhiteSpace(pm.blueprintId)) pm.AssignId(PipelineManager.ContentType.world);
            _pm = pm; _id = pm.blueprintId;
            EditorUtility.SetDirty(pm);
            EditorSceneManager.SaveScene(pm.gameObject.scene);

            var world = new VRCWorld { Name = j.name, Description = j.description, Capacity = j.capacity, RecommendedCapacity = j.recommended, Tags = new List<string> { "ai_code" }, AiDisclosure = j.disclosure };
            if (update) world = await VRCApi.GetWorld(id, true);

            // The builder looks for the scene when asked whether it is valid.
            var valid = new object[] { null };
            if (!(bool)builder.GetType().GetMethod("IsValidBuilder").Invoke(builder, valid)) { Stop("SDK: " + valid[0]); return; }

            j.started = true; Save(j);
            Log((update ? "updating " : "creating ") + pm.blueprintId + " for " + target);
            await builder.BuildAndUpload(world, thumbnailPath: Path.GetFullPath(j.thumbnail));

            var now = await VRCApi.GetWorld(pm.blueprintId, true);
            if (string.IsNullOrEmpty(now.ID)) { Stop("VRChat does not know the world after the upload"); return; }
            File.WriteAllText(IdFile, now.ID);
            Log("uploaded " + now.ID + " \"" + now.Name + "\" status=" + now.ReleaseStatus + " version=" + now.Version + " platforms=" + string.Join(",", (now.UnityPackages ?? new List<VRCUnityPackage>()).Select(p => p.Platform).Distinct()));
            if (now.ReleaseStatus != "private") Log("NOTE: this world is not private");
            j.started = false; j.index++; Save(j);
            _busy = false; _since = 0;
        }
        catch (Exception e)
        {
            string more = e.GetType().GetProperty("Errors")?.GetValue(e) is IEnumerable<string> list ? " | " + string.Join(" | ", list) : "";
            Stop(e.GetType().Name + ": " + e.Message + more + (e.InnerException != null ? " <- " + e.InnerException : ""));
        }
    }

    /// Only with copyrightAccepted in world.json, which the person who owns the world sets after reading the notice.
    static void AcceptCopyright()
    {
        if (VRCSdkControlPanel.window == null || !JsonUtility.FromJson<Job>(File.ReadAllText(Request)).copyrightAccepted) return;
        foreach (var modal in VRCSdkControlPanel.window.rootVisualElement.Query<Modal>().ToList())
        {
            if (!modal.IsOpen || modal.Q<Label>("modal-title")?.text != "Copyright ownership agreement") continue;
            var ok = modal.Q<UnityEngine.UIElements.Button>("modal-action-button");
            Log("pressing OK on the copyright notice (copyrightAccepted in world.json)");
            typeof(Clickable).GetMethod("SimulateSingleClick", BindingFlags.NonPublic | BindingFlags.Public | BindingFlags.Instance).Invoke(ok.clickable, new object[] { null, 0 });
        }
    }
}
