using System;
using System.IO;
using System.Linq;
using Deutschland.Core;
using Deutschland.Dialogue;
using Deutschland.Npcs;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using Object = UnityEngine.Object;

[InitializeOnLoad]
public static class InstallMontiUndRettung
{
    const string MontiArt = "Assets/Art/Stadtfiguren/";
    const string VehicleArt = "Assets/Art/Fahrzeuge/";
    static readonly string[] Vehicles =
        { "Krankenwagen", "Rettungshelikopter", "Feuerwehr-Einsatzwagen", "Feuerwehr-Leiterwagen" };

    static int _frame;
    static NPC _monti;
    static Transform _head;
    static Quaternion _headRotation;
    static Vector3 _montiStart;
    static bool _moved, _posed;
    static int _phase;
    static int _timeout;

    static InstallMontiUndRettung()
    {
        if (!Environment.GetCommandLineArgs().Contains("-verifyMontiRescue")) return;
        EditorApplication.playModeStateChanged += state =>
        {
            if (state == PlayModeStateChange.EnteredPlayMode)
                EditorApplication.update += Verify;
        };
    }

    public static void Run()
    {
        InstallMonti();
        foreach (var name in Vehicles) InstallVehicle(name);
        AssetDatabase.SaveAssets();
        if (!Environment.GetCommandLineArgs().Contains("-verifyMontiRescue")) return;
        EditorSceneManager.OpenScene("Assets/Scenes/Prototyp.unity");
        EditorApplication.isPlaying = true;
    }

    static void InstallMonti()
    {
        const string model = "Monti-Comic";
        const string prefabPath = "Assets/Resources/Figuren/monti.prefab";
        var normalPath = MontiArt + model + "-Normal.png";
        var importer = (TextureImporter)AssetImporter.GetAtPath(normalPath);
        if (importer == null) throw new InvalidOperationException("Montis Normalentextur fehlt");
        if (importer.textureType != TextureImporterType.NormalMap)
        {
            importer.textureType = TextureImporterType.NormalMap;
            importer.SaveAndReimport();
        }

        var material = Paint(MontiArt, model, .22f);
        material.SetTexture("_BumpMap", AssetDatabase.LoadAssetAtPath<Texture2D>(normalPath));
        material.EnableKeyword("_NORMALMAP");
        var root = PrefabUtility.LoadPrefabContents(prefabPath);
        try
        {
            var old = root.transform.Find(model) ?? root.transform.Find("monti");
            if (old == null) throw new InvalidOperationException("Montis bisheriges Modell fehlt");
            var replacement = (GameObject)PrefabUtility.InstantiatePrefab(Model(MontiArt, model), root.transform);
            replacement.name = model;
            var skin = replacement.GetComponentInChildren<SkinnedMeshRenderer>();
            if (skin == null || skin.bones.Length < 11)
                throw new InvalidOperationException("Montis neues Skelett wurde nicht importiert");
            var baked = new Mesh();
            try
            {
                skin.BakeMesh(baked);
                var heights = baked.vertices.Select(vertex => skin.transform.TransformPoint(vertex).y).ToArray();
                float floor = heights.Min(), height = heights.Max() - floor;
                if (height < 1.77f || height > 1.9f || Mathf.Abs(floor) > .07f)
                    throw new InvalidOperationException($"Montis Größe oder Bodenanker ist falsch: {height:F3} m ab {floor:F3} m");
            }
            finally { Object.DestroyImmediate(baked); }
            skin.sharedMaterial = material;
            Object.DestroyImmediate(old.gameObject);
            Save(root, prefabPath);
        }
        finally { PrefabUtility.UnloadPrefabContents(root); }
    }

    static void InstallVehicle(string name)
    {
        var root = new GameObject(name);
        try
        {
            var visual = (GameObject)PrefabUtility.InstantiatePrefab(Model(VehicleArt, name), root.transform);
            var mesh = visual.GetComponentInChildren<MeshRenderer>();
            mesh.sharedMaterial = Paint(VehicleArt, name, .29f);
            var bounds = mesh.bounds;
            if (Mathf.Abs(bounds.min.y) > .04f || bounds.size.z < 5f)
                throw new InvalidOperationException(name + ": falscher Maßstab oder Bodenanker " + bounds);
            var box = root.AddComponent<BoxCollider>();
            box.center = bounds.center;
            box.size = bounds.size;
            if (name == "Rettungshelikopter")
            {
                box.center = new Vector3(0f, 1.55f, 0f);
                box.size = new Vector3(2.35f, 3.1f, 4.8f);
            }
            Save(root, "Assets/Resources/Fahrzeuge/" + name + ".prefab");
        }
        finally { Object.DestroyImmediate(root); }
    }

    static GameObject Model(string directory, string name)
    {
        var model = AssetDatabase.LoadAssetAtPath<GameObject>(directory + name + ".fbx");
        if (model == null) throw new InvalidOperationException("FBX fehlt: " + name);
        return model;
    }

    static Material Paint(string directory, string name, float gloss)
    {
        var texture = AssetDatabase.LoadAssetAtPath<Texture2D>(directory + name + "-Farbe.png");
        if (texture == null) throw new InvalidOperationException("Farbtextur fehlt: " + name);
        string path = directory + name + ".mat";
        var material = AssetDatabase.LoadAssetAtPath<Material>(path);
        if (material == null)
        {
            material = new Material(Shader.Find("Standard"));
            AssetDatabase.CreateAsset(material, path);
        }
        material.mainTexture = texture;
        material.SetFloat("_Glossiness", gloss);
        EditorUtility.SetDirty(material);
        return material;
    }

    static void Save(GameObject root, string path)
    {
        PrefabUtility.SaveAsPrefabAsset(root, path, out bool saved);
        if (!saved) throw new InvalidOperationException("Prefab konnte nicht gespeichert werden: " + path);
    }

    static void Verify()
    {
        try
        {
            if (++_frame < 40) return;
            var gm = GameManager.Instance;
            if (_frame == 40)
            {
                gm.StartNewGame(gm.Database.World.playableCharacters[0]);
                Time.captureDeltaTime = .05f;
                return;
            }
            if (_frame == 48)
            {
                _monti = Object.FindObjectsByType<NPC>(FindObjectsSortMode.None).Single(npc => npc.characterId == "monti");
                var newModel = _monti.transform.Find("Modell/Monti-Comic");
                var skin = newModel.GetComponentInChildren<SkinnedMeshRenderer>();
                _head = skin.bones.Single(bone => bone.name == "Head");
                if (!skin.enabled || skin.sharedMaterial.mainTexture.name != "Monti-Comic-Farbe")
                    throw new InvalidOperationException("Montis neues Spielmodell oder Textur fehlt");
                _headRotation = _head.localRotation;
                _montiStart = _monti.transform.position;
                gm.player.Teleport(_montiStart + Vector3.forward * 10f);
                return;
            }
            if (_frame < 49) return;

            if (_phase == 0)
            {
                _moved |= Vector3.Distance(_montiStart, _monti.transform.position) > .30f;
                _posed |= Quaternion.Angle(_headRotation, _head.localRotation) > .5f;
                if (_frame > 270 && (!_moved || !_posed))
                    throw new InvalidOperationException("Montis Laufbewegung oder Skelettanimation fehlt");
                if (!_moved || !_posed) return;
                _monti.Interact(null);
                if (!DialogueManager.Instance.IsOpen) throw new InvalidOperationException("Montis Dialog öffnet sich nicht");
                DialogueManager.Instance.Abort();
                Capture("Monti-im-Spiel", _monti.transform.position + Vector3.down * .10f,
                    _monti.transform.forward * 3.4f + _monti.transform.right * .65f + Vector3.up * .32f, 1.12f);
                Debug.Log("MONTI BESTANDEN: neues Modell, Animation und Dialog am Casino.");
                gm.player.Teleport(new Vector3(-278f, 2f, 446f));
                _phase = 1;
                _timeout = _frame + 230;
                return;
            }
            if (_phase == 1)
            {
                var ambulance = GameObject.Find("Krankenwagen");
                var helicopter = GameObject.Find("Rettungshelikopter");
                if (ambulance == null || helicopter == null || !ambulance.GetComponent<BoxCollider>().enabled)
                {
                    if (_frame > _timeout) throw new InvalidOperationException("Rettungsfahrzeuge am Klinikum fehlen");
                    return;
                }
                CheckParked(ambulance, "Klinikum", -15.4f);
                CheckParked(helicopter, "Klinikum", 0f);
                var pad = helicopter.transform.parent.Find("Hubschrauberlandeplatz");
                if (pad == null || Vector3.Distance(helicopter.transform.position, pad.position) > .02f || pad.position.y > .3f)
                    throw new InvalidOperationException("Helikopter steht nicht auf dem Landeplatz neben dem Klinikum");
                Capture("Klinikum-Rettung", ambulance.transform.parent.position + Vector3.up * 10f,
                    ambulance.transform.parent.TransformDirection(new Vector3(-24f, 22f, -39f)), 26f);
                gm.player.Teleport(new Vector3(-443f, 2f, 427f));
                _phase = 2;
                _timeout = _frame + 230;
                return;
            }
            var engine = GameObject.Find("Feuerwehr-Einsatzwagen");
            var ladder = GameObject.Find("Feuerwehr-Leiterwagen");
            if (engine == null || ladder == null || !engine.GetComponent<BoxCollider>().enabled)
            {
                if (_frame > _timeout) throw new InvalidOperationException("Fahrzeuge an der Feuerwache fehlen");
                return;
            }
            CheckParked(engine, "Feuerwache", -14f);
            CheckParked(ladder, "Feuerwache", -14f);
            Capture("Feuerwache-im-Spiel", engine.transform.parent.position + new Vector3(0f, 4f, -11f),
                engine.transform.parent.TransformDirection(new Vector3(-13f, 14f, -32f)), 20f);
            Debug.Log("RETTUNG BESTANDEN: vier texturierte Fahrzeuge an Klinikum und Feuerwache.");
            EditorApplication.Exit(0);
        }
        catch (Exception error)
        {
            Debug.LogError(error);
            EditorApplication.Exit(1);
        }
    }

    static void CheckParked(GameObject vehicle, string location, float z)
    {
        if (!vehicle.transform.parent.name.Contains(location) ||
            Mathf.Abs(vehicle.transform.localPosition.z - z) > .01f ||
            vehicle.GetComponentInChildren<MeshRenderer>().sharedMaterial.mainTexture == null)
            throw new InvalidOperationException("Fahrzeug steht falsch oder ohne Textur: " + vehicle.name);
    }

    static void Capture(string name, Vector3 target, Vector3 offset, float scale)
    {
        string directory = Environment.GetEnvironmentVariable("CODEX_MONTI_PREVIEW_DIR");
        if (string.IsNullOrEmpty(directory) || SystemInfo.graphicsDeviceType == GraphicsDeviceType.Null) return;
        var go = new GameObject("Kamera für Spieltest");
        var camera = go.AddComponent<Camera>();
        camera.enabled = false;
        camera.transform.SetPositionAndRotation(target + offset, Quaternion.LookRotation(-offset));
        camera.orthographic = true;
        camera.orthographicSize = scale;
        camera.farClipPlane = 500f;
        var surface = new RenderTexture(1120, 800, 24);
        var previous = RenderTexture.active;
        var image = new Texture2D(1120, 800, TextureFormat.RGB24, false);
        try
        {
            camera.targetTexture = surface;
            camera.Render();
            RenderTexture.active = surface;
            image.ReadPixels(new Rect(0, 0, image.width, image.height), 0, 0);
            File.WriteAllBytes(Path.Combine(directory, name + ".png"), image.EncodeToPNG());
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
