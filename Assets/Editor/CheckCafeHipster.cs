using System;
using System.IO;
using System.Linq;
using Deutschland.Core;
using Deutschland.Npcs;
using Deutschland.World;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using Object=UnityEngine.Object;

[InitializeOnLoad]
public static class CheckCafeHipster
{
    static int frame, site, started;
    static GameObject[] cafes;
    static NPC[] customers;
    static Vector3[] home;
    static bool[] walked;
    static readonly Vector3[] places = {new Vector3(-140, 0, -28), new Vector3(-200, 0, 10), new Vector3(-238, 0, -30)};

    static CheckCafeHipster()
    {
        if (Environment.GetCommandLineArgs().Contains("-checkCafe"))
            EditorApplication.playModeStateChanged += state => {
                if (state == PlayModeStateChange.EnteredPlayMode) EditorApplication.update += Check;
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
            if (++frame < 36) return;
            var gm = GameManager.Instance;
            if (frame == 36)
            {
                gm.StartNewGame(gm.Database.World.playableCharacters[0]);
                Time.captureDeltaTime = .05f;
                var state = gm.Quests.GetState("kaffeekrieg");
                state.triggered = true;
                Need(gm.Quests.Accept("kaffeekrieg"), "Kaffeekrieg nicht startbar");
                return;
            }
            if (frame == 44)
            {
                var counters = Object.FindObjectsByType<WorldInteractable>(FindObjectsInactive.Include, FindObjectsSortMode.None)
                    .Where(w => w.eventId == "konkurrenzcafe").ToArray();
                Need(counters.Length == 3, "Drei Café-Theken erwartet");
                cafes = places.Select(p => counters.Select(counter => counter.transform.parent.gameObject)
                    .Single(cafe => Mathf.Abs(cafe.transform.position.x - p.x) < .02f)).ToArray();
                customers = Object.FindObjectsByType<NPC>(FindObjectsSortMode.None).Where(n => n.characterId == "kunde").ToArray();
                Need(customers.Length == 3, "Drei Kunden erwartet");
                home = customers.Select(c => c.transform.position).ToArray();
                walked = new bool[customers.Length];
                Begin(gm);
                return;
            }
            if (frame < 45) return;
            for (int i = 0; i < customers.Length; i++)
                walked[i] |= Vector3.Distance(customers[i].transform.position, home[i]) > .40f;
            var cafeRoot = cafes[site].transform;
            var roof = cafeRoot.Find("Café-Dach").GetComponent<Renderer>();
            var counterTarget = cafeRoot.GetComponentInChildren<WorldInteractable>(true);
            var controller = gm.player.GetComponent<CharacterController>();
            int elapsed = frame - started;
            if (elapsed < 22) return;
            if (elapsed == 22)
            {
                Need(roof.enabled && !counterTarget.CanInteract, "Café-Interaktion von außen erreichbar");
                if (site == 0) Capture("Cafe-Hipster-aussen", cafeRoot.position + new Vector3(-10,1,6), new Vector3(-12,19,-28), 21f);
            }
            if (elapsed > 22 && elapsed < 58)
            {
                controller.Move(cafeRoot.forward * .105f);
                return;
            }
            if (elapsed == 58)
            {
                var position = cafeRoot.InverseTransformPoint(gm.player.transform.position);
                Need(position.z > -1f && Mathf.Abs(position.x) < .4f, "Café-Eingang blockiert: " + position);
                Need(!roof.enabled && counterTarget.CanInteract, "Dach bleibt sichtbar oder Quest-Theke nicht erreichbar");
                if (site == 0) Capture("Cafe-Hipster-innen", cafeRoot.position + Vector3.up*.7f, new Vector3(-3.6f,12f,-5.7f), 3.75f);
                counterTarget.Interact(null);
                return;
            }
            if (elapsed > 58 && elapsed < 94)
            {
                controller.Move(-cafeRoot.forward * .105f);
                return;
            }
            if (elapsed < 110) return;
            Need(cafeRoot.InverseTransformPoint(gm.player.transform.position).z < -2.6f && roof.enabled,
                "Café-Ausgang blockiert oder Dach bleibt offen");
            Debug.Log("CAFE FILIALE BESTANDEN " + (site + 1));
            if (++site < cafes.Length)
            {
                Begin(gm);
                return;
            }
            var quest = gm.Quests.GetState("kaffeekrieg");
            Need(quest.objectiveIndex == 1, "Drei Café-Besuche haben die Quest nicht fortgeschrieben");
            var boards = Object.FindObjectsByType<WorldInteractable>(FindObjectsSortMode.None).Where(w => w.eventId == "preisschild").ToArray();
            Need(boards.Length == 3 && boards.All(board => board.CanInteract && board.transform.Find("Preistafel/Preisschild-Tafel") != null), "Preistafeln fehlen");
            foreach (var board in boards) board.Interact(null);
            Need(quest.objectiveIndex == 2, "Drei Preistafeln haben die Quest nicht fortgeschrieben");
            Need(walked.All(didWalk => didWalk), "Mindestens ein Kunde ist stehengeblieben");
            Need(GameObject.Find("stammtisch_west").transform.Find("Holztisch Stammtisch") != null &&
                GameObject.Find("kegelbahn_west").transform.Find("Dachvorsprung") != null &&
                GameObject.Find("currywurst").transform.Find("Ausgabetheke Imbiss") != null, "Quader-Ersatz fehlt");
            Debug.Log("CAFE BESTANDEN: drei Eingänge, Quest und drei laufende Kunden");
            EditorApplication.Exit(0);
        }
        catch (Exception e) { Debug.LogException(e); EditorApplication.Exit(1); }
    }

    static void Begin(GameManager gm)
    {
        gm.player.Teleport(cafes[site].transform.TransformPoint(new Vector3(0, 1.2f, -3.50f)));
        started = frame;
    }

    static void Need(bool condition, string message)
    {
        if (!condition) throw new InvalidOperationException(message);
    }
    static void Capture(string name, Vector3 target, Vector3 offset, float scale)
    {
        var go=new GameObject("Screenshot");
        var cam=go.AddComponent<Camera>();
        cam.enabled=false;
        cam.orthographic=true;
        cam.orthographicSize=scale;
        cam.transform.SetPositionAndRotation(target+offset, Quaternion.LookRotation(-offset));
        var rt=new RenderTexture(1120,800,24);
        var img=new Texture2D(1120,800,TextureFormat.RGB24,false);
        var prev=RenderTexture.active;
        cam.targetTexture=rt;
        cam.Render();
        RenderTexture.active=rt;
        img.ReadPixels(new Rect(0,0,img.width,img.height),0,0);
        File.WriteAllBytes(Path.Combine(Environment.GetEnvironmentVariable("CODEX_CAFE_TEST"),name+".png"),img.EncodeToPNG());
        RenderTexture.active=prev;
        Object.Destroy(img);
        Object.Destroy(rt);
        Object.Destroy(go);
    }
}


