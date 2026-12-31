using System;
using System.IO;
using System.Linq;
using Deutschland.Core;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using Object = UnityEngine.Object;

[InitializeOnLoad]
public static class CheckRescueLandmarks
{
    static int _frame;
    static bool _hospital;

    static CheckRescueLandmarks()
    {
        if (!Environment.GetCommandLineArgs().Contains("-verifyRescueLandmarks")) return;
        EditorApplication.playModeStateChanged += state =>
        {
            if (state == PlayModeStateChange.EnteredPlayMode)
                EditorApplication.update += Check;
        };
    }

    public static void Run()
    {
        EditorSceneManager.OpenScene("Assets/Scenes/Prototyp.unity");
        EditorApplication.isPlaying = true;
    }

    static void Check()
    {
        try
        {
            if (++_frame < 40) return;
            var gm = GameManager.Instance;
            if (_frame == 40)
            {
                gm.StartNewGame(gm.Database.World.playableCharacters[0]);
                gm.player.Teleport(new Vector3(-278f, 2f, 446f));
                Time.captureDeltaTime = .05f;
                return;
            }
            if (_frame > 370) throw new InvalidOperationException("Wahrzeichen wurden nicht vollständig geladen");
            if (!_hospital)
            {
                var ambulance = GameObject.Find("Krankenwagen");
                var helicopter = GameObject.Find("Rettungshelikopter");
                if (ambulance == null || helicopter == null || !ambulance.GetComponent<BoxCollider>().enabled) return;
                var root = ambulance.transform.parent;
                var windows = root.GetComponentsInChildren<MeshRenderer>().Where(m => m.name == "Fensterfassade").ToArray();
                if (windows.Length != 4 || windows.Any(m => m.sharedMaterial.mainTexture == null))
                    throw new InvalidOperationException("Klinikum: Fenstertexturen fehlen");
                RequireTexture(root, "Textur Landefläche");
                RequireTexture(root, "Dachbahn Klinikum");
                var pad = root.Find("Textur Landefläche");
                var zone = root.Find("Hubschrauberlandeplatz");
                if (!pad.GetComponent<BoxCollider>().enabled || zone == null ||
                    pad.localPosition.x > -29f || Mathf.Abs(pad.position.y) > .3f ||
                    Vector3.Distance(zone.position, helicopter.transform.position) > .02f ||
                    Mathf.Abs(pad.GetComponent<Renderer>().bounds.max.y - zone.position.y) > .02f)
                    throw new InvalidOperationException("Landeplatz oder Hubschrauber steht falsch");
                foreach (float x in new[] { -6.2f, 6.2f })
                foreach (float z in new[] { -6.2f, 6.2f })
                {
                    var corner = zone.TransformPoint(new Vector3(x, 1f, z));
                    if (!Physics.Raycast(corner, Vector3.down, out var ground, 2f, ~0, QueryTriggerInteraction.Ignore) ||
                        Mathf.Abs(ground.point.y - pad.position.y) > .14f)
                        throw new InvalidOperationException("Landeplatz liegt nicht ebenerdig auf der Wiese");
                }
                if (root.Find("NOTAUFNAHME")?.GetComponent<TextMesh>() == null ||
                    root.GetComponentsInChildren<Transform>().Count(t => t.name == "H Landefläche") != 3)
                    throw new InvalidOperationException("Klinikum: Beschilderung fehlt");
                var center = root.TransformPoint(new Vector3(-11f, 9.5f, 0f));
                Capture("Klinikum-Helipad-Wiese", center, root.TransformDirection(new Vector3(-24f, 23f, -39f)), 26f);
                Debug.Log("KLINIKUM DETAILS BESTANDEN: Helipad ebenerdig auf der Wiese");
                gm.player.Teleport(new Vector3(-443f, 2f, 427f));
                _hospital = true;
                return;
            }
            var engine = GameObject.Find("Feuerwehr-Einsatzwagen");
            var ladder = GameObject.Find("Feuerwehr-Leiterwagen");
            if (engine == null || ladder == null || !engine.GetComponent<BoxCollider>().enabled) return;
            var station = engine.transform.parent;
            for (int door = 1; door <= 3; door++) RequireTexture(station, "Lamellentor " + door);
            RequireTexture(station, "Gepflasterter Vorplatz");
            if (station.Find("FEUERWACHE")?.GetComponent<TextMesh>() == null ||
                station.GetComponentsInChildren<Transform>().Count(t => t.name == "Außenleuchte Feuerwache") != 3)
                throw new InvalidOperationException("Feuerwache: Beschilderung oder Leuchten fehlen");
            var shell = station.GetComponentsInChildren<MeshRenderer>().First(r => r.name.StartsWith("Feuerwache cube"));
            if (shell.sharedMaterial.mainTexture?.name != "Brick") throw new InvalidOperationException("Backsteintextur fehlt");
            Capture("Feuerwache-mit-Details", station.TransformPoint(new Vector3(0f, 5f, -8f)),
                station.TransformDirection(new Vector3(-13f, 13f, -32f)), 14.2f);
            Debug.Log("FEUERWACHE DETAILS BESTANDEN");
            EditorApplication.Exit(0);
        }
        catch (Exception error)
        {
            Debug.LogError(error);
            EditorApplication.Exit(1);
        }
    }

    static void RequireTexture(Transform root, string name)
    {
        if (root.Find(name)?.GetComponent<Renderer>()?.sharedMaterial.mainTexture == null)
            throw new InvalidOperationException("Textur fehlt: " + name);
    }

    static void Capture(string name, Vector3 target, Vector3 offset, float scale)
    {
        var go = new GameObject("Kamera für Spieltest");
        var camera = go.AddComponent<Camera>();
        camera.enabled = false;
        camera.transform.SetPositionAndRotation(target + offset, Quaternion.LookRotation(-offset));
        camera.orthographic = true;
        camera.orthographicSize = scale;
        camera.farClipPlane = 500f;
        var surface = new RenderTexture(1280, 900, 24);
        var previous = RenderTexture.active;
        var image = new Texture2D(1280, 900, TextureFormat.RGB24, false);
        try
        {
            camera.targetTexture = surface;
            camera.Render();
            RenderTexture.active = surface;
            image.ReadPixels(new Rect(0, 0, image.width, image.height), 0, 0);
            File.WriteAllBytes(Path.Combine(Environment.GetEnvironmentVariable("CODEX_RESCUE_PREVIEW"), name + ".png"), image.EncodeToPNG());
        }
        finally
        {
            RenderTexture.active = previous;
            Object.Destroy(image);
            Object.Destroy(surface);
            Object.Destroy(go);
        }
    }
}
