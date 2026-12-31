using System.Collections.Generic;
using Deutschland.Core;
using Deutschland.Dialogue;
using Deutschland.Npcs;
using Deutschland.Vehicles;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.Rendering;

namespace Deutschland.World
{
    /// <summary>
    /// Haus 27: die WG von Bernd und Thorsten neben Rewouts Studio. Grundriss und Laufweg stammen aus dem
    /// Haus27-Paket (Resources/Haus27/Haus27.json), Dach und Einbau in die Stadt kommen hier dazu.
    /// Ursprung ist die Haustür, innen liegt +Z, das Obergeschoss beginnt bei 3,40 m.
    /// </summary>
    sealed class Haus27 : MonoBehaviour
    {
        public const string Name = "Haus 27";
        /// <summary>Etwas über dem Rasen, das Podest ist die Eingangsstufe.</summary>
        static readonly Vector3 Door = new Vector3(165.5f, .12f, -74f);
        const float WallTop = 6.54f;

        /// <summary>Hier wächst nichts und es stehen keine erzeugten Häuser: Haus, Studio und Fußwege.</summary>
        public static readonly Rect Footprint = new Rect(158f, -77.2f, 15f, 15.6f);
        public static readonly Rect StudioFootprint = new Rect(175.3f, -74.3f, 9.4f, 8.6f);
        public static readonly Rect[] Paths =
        {
            new Rect(70f, -82f, 2.5f, 62.5f),      // vom Gehweg der Hauptstraße nach Süden
            new Rect(72.5f, -82f, 141.5f, 2.5f),   // an Haus und Studio vorbei bis zu den Wohnhäusern
            new Rect(163.75f, -79.5f, 3.5f, 2.5f), // Haustür
            new Rect(178.75f, -79.5f, 2.5f, 5.2f)  // Studio
        };

        static Haus27 _instance;

        [System.Serializable] sealed class Part
        {
            public string n, c;
            public float x, y, z, w, h, d, a, r;
            /// <summary>f: Etage, s: 1 fest und sichtbar, 2 nur Kollision, k: 0 Quader, 1 Zylinder, 2 Kugel.</summary>
            public int f, s, k;
        }
        [System.Serializable] sealed class Layout { public Part[] parts; }

        readonly List<Renderer> _upper = new List<Renderer>();
        readonly List<GameObject> _upperWalls = new List<GameObject>();
        readonly List<Mesh> _meshes = new List<Mesh>();
        readonly List<Transform> _residents = new List<Transform>();
        Renderer _roof;
        GameObject _sign;
        NavMeshData _paths;
        NavMeshDataInstance _pathsInstance;
        bool _inside, _above = true;

        /// <summary>Zieht eine Figur ein. Das Haus entsteht mit der ersten.</summary>
        public static void MoveIn(NPC npc, Transform parent)
        {
            if (_instance == null)
            {
                var house = new GameObject(Name);
                house.transform.SetParent(parent, false);
                house.transform.position = Door;
                _instance = house.AddComponent<Haus27>();
                _instance.Build();
            }
            npc.gameObject.AddComponent<Haus27Route>().Begin(_instance.transform, _instance._residents.Count);
            _instance._residents.Add(npc.transform);
        }

        /// <summary>Questmarker: draußen die Haustür, drinnen die Figur selbst.</summary>
        public static Vector3 QuestPosition(Vector3 npc) =>
            _instance != null && !_instance._inside ? Door + Vector3.back * 2f : npc;

        void Build()
        {
            var layout = JsonUtility.FromJson<Layout>(Resources.Load<TextAsset>("Haus27/Haus27").text);
            var primitives = new Mesh[3];
            for (int i = 0; i < 3; i++)
            {
                var go = GameObject.CreatePrimitive(new[] { PrimitiveType.Cube, PrimitiveType.Cylinder, PrimitiveType.Sphere }[i]);
                primitives[i] = go.GetComponent<MeshFilter>().sharedMesh;
                go.SetActive(false);
                Destroy(go);
            }

            var walkable = new List<NavMeshBuildSource>();
            var batches = new Dictionary<(int floor, string color), List<CombineInstance>>();
            foreach (var p in layout.parts)
            {
                var position = new Vector3(p.x, p.y, p.z);
                var size = new Vector3(p.w, p.h, p.d);
                var rotation = Quaternion.Euler(p.a, 0f, p.r);
                if (p.s != 0)
                {
                    var block = new GameObject(p.n);
                    block.transform.SetParent(transform, false);
                    block.transform.SetLocalPositionAndRotation(position, rotation);
                    block.AddComponent<BoxCollider>().size = size;
                    // Ebene 2 lässt die Kamera durch, Figuren stoßen trotzdem an. Nur Wände halten sie auf.
                    bool wall = p.n == "Putz" || p.n == "Sturz";
                    block.layer = wall && p.f == 0 ? 0 : 2;
                    if (wall && p.f == 1) _upperWalls.Add(block);
                    walkable.Add(new NavMeshBuildSource
                    {
                        shape = NavMeshBuildSourceShape.Box,
                        transform = Matrix4x4.TRS(position, rotation, Vector3.one),
                        size = size,
                        area = p.n == "Decke" || p.n == "Podest" || p.n == "Laufflaeche" ? 0 : 1
                    });
                }
                if (p.s == 2) continue;
                if (p.k == 1) size.y *= .5f;
                if (!batches.TryGetValue((p.f, p.c), out var batch)) batches[(p.f, p.c)] = batch = new List<CombineInstance>();
                batch.Add(new CombineInstance { mesh = primitives[p.k], transform = Matrix4x4.TRS(position, rotation, size) });
                // Das Paket hat Fenster nur innen. An der Wandmitte gespiegelt sitzen sie auch auf der Fassade.
                if (p.n != "Rahmen" && p.n != "Glas" && p.n != "Fensterbank" || p.z > .5f && p.z < 11.5f) continue;
                position.z = (p.z < 6f ? 0f : 24f) - position.z;
                batch.Add(new CombineInstance { mesh = primitives[p.k], transform = Matrix4x4.TRS(position, rotation, size) });
            }

            foreach (var batch in batches)
            {
                ColorUtility.TryParseHtmlString("#" + batch.Key.color, out var tint);
                var mesh = new Mesh { name = Name, indexFormat = IndexFormat.UInt32 };
                mesh.CombineMeshes(batch.Value.ToArray());
                var renderer = Show(batch.Key.floor == 0 ? "Erdgeschoss" : "Obergeschoss", mesh, tint);
                if (batch.Key.floor == 1) _upper.Add(renderer);
            }
            BuildRoof();
            _sign = new GameObject("Hausschild");
            _sign.transform.SetParent(transform, false);
            _sign.transform.localPosition = new Vector3(0f, 0f, -.6f);
            VehicleFactory.Label(_sign, Name, 3.1f, Color.white);

            var agent = NavMesh.GetSettingsByIndex(0);
            agent.overrideVoxelSize = true;
            agent.voxelSize = .06f;
            agent.agentRadius = .38f;
            agent.agentHeight = 1.9f;
            agent.agentClimb = .26f;
            agent.agentSlope = 40f;
            _paths = NavMeshBuilder.BuildNavMeshData(agent, walkable, new Bounds(new Vector3(0f, 3f, 5f), new Vector3(17f, 10f, 19f)),
                Vector3.zero, Quaternion.identity);
            _pathsInstance = NavMesh.AddNavMeshData(_paths, transform.position, transform.rotation);
        }

        void BuildRoof()
        {
            const float x = 7.7f, front = -.7f, back = 12.7f, middle = 6f, ridge = 9.6f, thick = .22f;
            var roof = new MeshBuilder();
            Vector3 a = new Vector3(-x, WallTop, front), b = new Vector3(x, WallTop, front), c = new Vector3(x, ridge, middle), d = new Vector3(-x, ridge, middle);
            Vector3 e = new Vector3(-x, WallTop, back), f = new Vector3(x, WallTop, back), up = Vector3.up * thick;
            roof.Quad(a + up, b + up, c + up, d + up);
            roof.Quad(f + up, e + up, d + up, c + up);
            roof.Quad(b, a, d, c);
            roof.Quad(e, f, c, d);
            roof.Quad(a, b, b + up, a + up);
            roof.Quad(f, e, e + up, f + up);
            foreach (var (low, high, far) in new[] { (b, c, f), (e, d, a) })
            {
                roof.Quad(low, high, high + up, low + up);
                roof.Quad(high, far, far + up, high + up);
            }
            _roof = Show("Dach", roof.ToMesh("Dach"), new Color32(163, 63, 49, 255));

            var gable = new MeshBuilder();
            foreach (float side in new[] { -7.1f, 7.1f })
            {
                Vector3 l = new Vector3(side, WallTop - .05f, -.1f), r = new Vector3(side, WallTop - .05f, 12.1f), t = new Vector3(side, ridge - .05f, middle);
                gable.Triangle(l, t, r);
                gable.Triangle(r, t, l);
            }
            _upper.Add(Show("Giebel", gable.ToMesh("Giebel"), new Color32(255, 223, 160, 255)));
        }

        Renderer Show(string name, Mesh mesh, Color tint)
        {
            _meshes.Add(mesh);
            var part = new GameObject(name);
            part.transform.SetParent(transform, false);
            part.AddComponent<MeshFilter>().sharedMesh = mesh;
            var renderer = part.AddComponent<MeshRenderer>();
            renderer.sharedMaterial = WorldMaterials.Get(tint);
            return renderer;
        }

        void LateUpdate()
        {
            var player = GameManager.Instance != null ? GameManager.Instance.player : null;
            if (player == null) return;
            var at = transform.InverseTransformPoint(player.transform.position);
            float feet = at.y - 1f;
            _inside = Mathf.Abs(at.x) < 7.1f && at.z > -.1f && at.z < 12.1f && feet < 6.5f;
            // Auf der Treppe ist ab knapp zwei Dritteln der Höhe das Obergeschoss zu sehen.
            bool above = !_inside || feet > (_above ? 2.1f : 2.3f);
            bool walls = _inside && above;
            _roof.enabled = !_inside;
            if (_sign.activeSelf == _inside) _sign.SetActive(!_inside);
            if (above != _above)
            {
                _above = above;
                foreach (var part in _upper) part.enabled = above;
            }
            foreach (var wall in _upperWalls) wall.layer = walls ? 0 : 2;

            foreach (var resident in _residents)
            {
                var spot = transform.InverseTransformPoint(resident.position);
                bool upstairs = spot.y - 1f > 2.4f, stairs = spot.x > 4f && spot.z < 9.4f;
                bool hide = _inside ? !above && upstairs && !stairs : spot.z > .5f;
                foreach (var part in resident.GetComponentsInChildren<Renderer>()) part.forceRenderingOff = hide;
            }
        }

        void OnDestroy()
        {
            if (_pathsInstance.valid) _pathsInstance.Remove();
            if (_paths != null) Destroy(_paths);
            foreach (var mesh in _meshes) Destroy(mesh);
        }
    }

    /// <summary>Rundgang eines Bewohners durch beide Etagen von Haus 27.</summary>
    sealed class Haus27Route : MonoBehaviour
    {
        // Punkte aus dem Haus27-Paket, relativ zur Haustür.
        static readonly Vector3[] Tour =
        {
            new Vector3(-3.85f, 0f, 3f), new Vector3(-4.6f, 0f, 9f), new Vector3(1.3f, 0f, 5.9f),
            new Vector3(5.5f, 0f, 1.8f), new Vector3(5.5f, 3.4f, 10.3f), new Vector3(2.4f, 3.4f, 8.4f),
            new Vector3(-4.4f, 3.4f, 9f), new Vector3(-4.6f, 3.4f, 4f), new Vector3(1.5f, 3.4f, 3.2f),
            new Vector3(5.5f, 3.4f, 10.3f), new Vector3(5.5f, 0f, 1.8f), new Vector3(0f, 0f, 2f)
        };

        Transform _house;
        NavMeshAgent _agent;
        int _index;
        float _next, _patience;

        public void Begin(Transform house, int number)
        {
            _house = house;
            // Mitbewohner starten versetzt, sonst laufen sie im Gänsemarsch.
            _index = number * 6 % Tour.Length;
            _agent = gameObject.AddComponent<NavMeshAgent>();
            _agent.radius = .34f;
            _agent.height = 1.84f;
            _agent.baseOffset = 1f; // Figuren haben ihren Ursprung einen Meter über den Füßen.
            _agent.speed = number == 0 ? 1.05f : 1.4f;
            _agent.angularSpeed = 300f;
            _agent.acceleration = 6f;
            _agent.stoppingDistance = .12f;
            _next = Time.time + 2f;
        }

        void Update()
        {
            if (!_agent.isOnNavMesh) return;
            var player = GameManager.Instance != null ? GameManager.Instance.player : null;
            if (player != null)
            {
                // Zum Reden stehen bleiben. Wer nur im Weg steht, hält sie höchstens acht Sekunden auf.
                float distance = (player.transform.position - transform.position).sqrMagnitude;
                bool talking = DialogueManager.Instance != null && DialogueManager.Instance.IsOpen && distance < 36f;
                _patience = distance < 2.4f * 2.4f ? _patience + Time.deltaTime : 0f;
                _agent.isStopped = talking || _patience > 0f && _patience < 8f;
                if (_agent.isStopped) return;
            }
            if (_agent.pathPending || Time.time < _next || _agent.hasPath && _agent.remainingDistance > .18f) return;
            if (_agent.hasPath)
            {
                _agent.ResetPath();
                _next = Time.time + Random.Range(1.5f, 5f);
                return;
            }
            if (NavMesh.SamplePosition(_house.TransformPoint(Tour[_index]), out var point, .6f, NavMesh.AllAreas))
                _agent.SetDestination(point.position);
            _index = (_index + 1) % Tour.Length;
        }
    }
}
