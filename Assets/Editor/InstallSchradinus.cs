using System;
using System.IO;
using System.Linq;
using Deutschland.Core;
using Deutschland.Npcs;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

[InitializeOnLoad]
public static class InstallSchradinus
{
    const string Folder = "Assets/Art/Figuren/schradinus";
    const string PrefabPath = "Assets/Resources/Figuren/schradinus.prefab";
    static int _frames;
    static NPC _npc;
    static Vector3 _startPosition;
    static Vector3 _birdOffset;

    static InstallSchradinus()
    {
        if (Environment.GetCommandLineArgs().Contains("-verifyScooter"))
            EditorApplication.playModeStateChanged += state =>
            {
                if (state == PlayModeStateChange.EnteredPlayMode)
                    EditorApplication.update += VerifyDriving;
            };
    }

    public static void Run()
    {
        AssetDatabase.Refresh(ImportAssetOptions.ForceSynchronousImport);
        var skeleton = AssetDatabase.LoadAssetAtPath<GameObject>(Folder + "/SchradinusSitzpose.fbx");
        if (skeleton == null) throw new InvalidOperationException("Skelett-FBX fehlt");

        var root = PrefabUtility.LoadPrefabContents(PrefabPath);
        try
        {
            var oldModel = root.transform.Find("SchradinusSkelett") ?? root.transform.Find("schradinus");
            if (oldModel == null) throw new InvalidOperationException("Vorhandenes Schradinus-Modell fehlt im Prefab");
            UnityEngine.Object.DestroyImmediate(oldModel.gameObject);

            var model = (GameObject)PrefabUtility.InstantiatePrefab(skeleton, root.transform);
            model.name = "SchradinusSkelett";
            var perch = model.GetComponentsInChildren<Transform>().Single(node => node.name == "Schulter");
            var birdRenderer = perch.GetComponentInChildren<MeshRenderer>();
            if (birdRenderer == null || birdRenderer.name != "Schultervogel")
                throw new InvalidOperationException("Vogel ist nicht am Schulteranker");

            var material = AssetDatabase.LoadAssetAtPath<Material>(Folder + "/Schultervogel.mat");
            if (material == null)
            {
                var baseColor = AssetDatabase.LoadAssetAtPath<Texture2D>(Folder + "/Vogel-Farbe.jpg");
                var normalPath = Folder + "/Vogel-Normal.jpg";
                var importer = (TextureImporter)AssetImporter.GetAtPath(normalPath);
                if (baseColor == null || importer == null)
                    throw new InvalidOperationException("Vogeltexturen fehlen");
                importer.textureType = TextureImporterType.NormalMap;
                importer.SaveAndReimport();
                material = new Material(Shader.Find("Standard"));
                material.mainTexture = baseColor;
                material.SetFloat("_Glossiness", .23f);
                material.SetTexture("_BumpMap", AssetDatabase.LoadAssetAtPath<Texture2D>(normalPath));
                material.EnableKeyword("_NORMALMAP");
                AssetDatabase.CreateAsset(material, Folder + "/Schultervogel.mat");
            }
            birdRenderer.sharedMaterial = material;

            var scooterAsset = AssetDatabase.LoadAssetAtPath<GameObject>(Folder + "/SeniorenScooter.fbx");
            var color = AssetDatabase.LoadAssetAtPath<Texture2D>(Folder + "/ScooterFarbe.png");
            if (scooterAsset == null || color == null)
                throw new InvalidOperationException("Scooter-FBX oder Spieltextur fehlt");

            string paintPath = Folder + "/ScooterFarbe.mat";
            var paint = AssetDatabase.LoadAssetAtPath<Material>(paintPath);
            if (paint == null)
            {
                paint = new Material(Shader.Find("Standard"));
                AssetDatabase.CreateAsset(paint, paintPath);
            }
            paint.mainTexture = color;
            paint.SetFloat("_Glossiness", .23f);
            EditorUtility.SetDirty(paint);

            var previous = root.transform.Find("Senioren-Scooter") ?? root.transform.Find("E-Rollator");
            if (previous != null) UnityEngine.Object.DestroyImmediate(previous.gameObject);
            var scooter = (GameObject)PrefabUtility.InstantiatePrefab(scooterAsset, root.transform);
            scooter.name = "Senioren-Scooter";
            var body = scooter.GetComponentsInChildren<MeshRenderer>().Single(renderer => renderer.name == "SeniorenScooter");
            body.sharedMaterial = paint;
            if (!scooter.GetComponentsInChildren<MeshRenderer>().Any(renderer => renderer.name == "Lenkermikrofon"))
                throw new InvalidOperationException("Das Lenkermikrofon fehlt");
            PrefabUtility.SaveAsPrefabAsset(root, PrefabPath, out bool saved);
            if (!saved) throw new InvalidOperationException("Schradinus-Prefab konnte nicht gespeichert werden");
        }
        finally { PrefabUtility.UnloadPrefabContents(root); }

        AssetDatabase.SaveAssets();
        var installed = AssetDatabase.LoadAssetAtPath<GameObject>(PrefabPath);
        var shoulder = installed.GetComponentsInChildren<Transform>().Single(node => node.name == "Schulter");
        var attachedBird = shoulder.GetComponentInChildren<MeshRenderer>();
        if (attachedBird == null || attachedBird.sharedMaterial.mainTexture == null)
            throw new InvalidOperationException("Schultervogel konnte nicht verifiziert werden");
        Debug.Log("SCHRADINUS VERIFIED shoulder=" + shoulder.name + ", bird=" + attachedBird.name +
                  ", scooter=" + (installed.transform.Find("Senioren-Scooter") != null));
        if (Environment.GetCommandLineArgs().Contains("-verifyScooter"))
        {
            if (installed.transform.Find("Senioren-Scooter") == null)
                throw new InvalidOperationException("Senioren-Scooter fehlt im Prefab");
            EditorSceneManager.OpenScene("Assets/Scenes/Prototyp.unity");
            EditorApplication.isPlaying = true;
        }
    }

    static void VerifyDriving()
    {
        try
        {
            if (++_frames < 40) return;
            var gm = GameManager.Instance;
            if (_frames == 40)
            {
                gm.StartNewGame(gm.Database.World.playableCharacters[0]);
                _npc = UnityEngine.Object.FindObjectsByType<NPC>(FindObjectsSortMode.None)
                    .Single(npc => npc.characterId == "schradinus");
                _startPosition = _npc.transform.position;
                var model = _npc.transform.Find("Modell");
                if (model.Find("Senioren-Scooter/Lenkermikrofon") == null) throw new InvalidOperationException("Schradinus' Scooter oder das Lenkermikrofon fehlt im Spiel");
                var bird = model.GetComponentsInChildren<Transform>().Single(node => node.name == "Schultervogel");
                _birdOffset = _npc.transform.InverseTransformPoint(bird.position);
                Time.captureDeltaTime = .04f;
                return;
            }
            if (_frames > 280) throw new InvalidOperationException("Schradinus hat sich am Spawn nicht bewegt");
            if ((_npc.transform.position - _startPosition).sqrMagnitude < .35f * .35f) return;
            var attachedBird = _npc.transform.GetComponentsInChildren<Transform>().Single(node => node.name == "Schultervogel");
            if (Vector3.Distance(_birdOffset, _npc.transform.InverseTransformPoint(attachedBird.position)) > .002f)
                throw new InvalidOperationException("Vogel hat seinen Platz auf der Schulter verändert");
            Debug.Log("SCHRADINUS FAHRTEST BESTANDEN");
            EditorApplication.Exit(0);
        }
        catch (Exception error)
        {
            Debug.LogError(error);
            EditorApplication.Exit(1);
        }
    }
}

