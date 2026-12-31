using System;
using System.Linq;
using Deutschland.Core;
using Deutschland.Npcs;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using Object = UnityEngine.Object;

[InitializeOnLoad]
public static class InstallTvVan
{
    const string Art = "Assets/Art/Fahrzeuge/";
    static NPC _npc;
    static MeshRenderer _scooter;
    static Vector3 _last;
    static float _distance;
    static int _frames;

    static InstallTvVan()
    {
        if (!Environment.GetCommandLineArgs().Contains("-verifyTvRoute")) return;
        EditorApplication.playModeStateChanged += state =>
        {
            if (state == PlayModeStateChange.EnteredPlayMode)
                EditorApplication.update += Verify;
        };
    }

    public static void Run()
    {
        var model = AssetDatabase.LoadAssetAtPath<GameObject>(Art + "TVWagen.fbx");
        if (model == null) throw new InvalidOperationException("TVWagen.fbx fehlt");
        var root = new GameObject("9live-Übertragungswagen");
        try
        {
            var visual = (GameObject)PrefabUtility.InstantiatePrefab(model, root.transform);
            var purple = Paint("TVWagen-Logo", new Color(.47f, .12f, .66f), false);
            var renderers = visual.GetComponentsInChildren<MeshRenderer>();
            foreach (var renderer in renderers)
                renderer.sharedMaterial = renderer.name.StartsWith("9live", StringComparison.Ordinal)
                    ? purple : Paint(renderer.name, Color.white, true);
            if (renderers.Count(renderer => renderer.sharedMaterial == purple) != 2)
                throw new InvalidOperationException("Zwei 9live-Schriftzüge erwartet");

            var body = renderers.Single(renderer => renderer.name == "TVWagen-Karosserie").bounds;
            var collider = root.AddComponent<BoxCollider>();
            collider.center = body.center;
            collider.size = body.size;
            if (body.size.z < 5f || body.size.z > 5.3f || Mathf.Abs(body.min.y) > .05f)
                throw new InvalidOperationException("TV-Wagen hat falschen Maßstab oder Bodenanker: " + body);
            PrefabUtility.SaveAsPrefabAsset(root, "Assets/Resources/Fahrzeuge/TVWagen.prefab", out bool saved);
            if (!saved) throw new InvalidOperationException("TV-Wagen-Prefab konnte nicht gespeichert werden");
        }
        finally { Object.DestroyImmediate(root); }
        AssetDatabase.SaveAssets();
        EditorSceneManager.OpenScene("Assets/Scenes/Prototyp.unity");
        EditorApplication.isPlaying = true;
    }

    static Material Paint(string name, Color color, bool hasTexture)
    {
        string path = Art + name + ".mat";
        var mat = AssetDatabase.LoadAssetAtPath<Material>(path);
        if (mat == null)
        {
            mat = new Material(Shader.Find("Standard"));
            AssetDatabase.CreateAsset(mat, path);
        }
        mat.color = color;
        mat.SetFloat("_Glossiness", .24f);
        if (hasTexture)
        {
            mat.mainTexture = AssetDatabase.LoadAssetAtPath<Texture2D>(Art + name + ".png");
            if (mat.mainTexture == null) throw new InvalidOperationException("Textur fehlt: " + name);
        }
        EditorUtility.SetDirty(mat);
        return mat;
    }

    static void Verify()
    {
        try
        {
            if (++_frames < 40) return;
            if (_frames == 40)
            {
                var gm = GameManager.Instance;
                gm.StartNewGame(gm.Database.World.playableCharacters[0]);
                Time.captureDeltaTime = .08f;
                return;
            }
            if (_frames < 48) return;
            var van = GameObject.Find("9live-Übertragungswagen");
            if (van == null || van.GetComponent<BoxCollider>() == null)
                throw new InvalidOperationException("TV-Wagen fehlt im Spiel");
            if (_npc == null)
            {
                _npc = Object.FindObjectsByType<NPC>(FindObjectsSortMode.None).Single(npc => npc.characterId == "schradinus");
                _scooter = _npc.GetComponentsInChildren<MeshRenderer>().Single(renderer => renderer.name == "SeniorenScooter");
                _last = _scooter.bounds.center;
            }
            var bounds = _scooter.bounds;
            if (bounds.min.z < -6.02f || bounds.max.z > -3.48f ||
                bounds.min.x < 43f || bounds.max.x > 70f)
                throw new InvalidOperationException("Scooter verlässt den Gehweg: " + bounds);
            if (Vector3.Distance(bounds.center, van.transform.position) > 8f)
                throw new InvalidOperationException("Scooter ist zu weit vom TV-Wagen entfernt");
            float step = Vector3.Distance(_last, bounds.center);
            if (step > .09f) throw new InvalidOperationException("Scooter fährt zu schnell: " + step);
            _last = bounds.center;
            _distance += step;
            if (_frames < 465) return;
            if (_distance < 23f)
                throw new InvalidOperationException("Scooter hat keine volle Runde geschafft: " + _distance);
            Debug.Log("TV-RUNDE BESTANDEN: " + _distance.ToString("0.0") + " m auf dem Gehweg");
            EditorApplication.Exit(0);
        }
        catch (Exception error)
        {
            Debug.LogError(error);
            EditorApplication.Exit(1);
        }
    }
}
