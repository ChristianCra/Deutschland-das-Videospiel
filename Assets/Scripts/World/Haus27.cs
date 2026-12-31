using System.Collections.Generic;
using Deutschland.Core;
using Deutschland.Dialogue;
using Deutschland.Npcs;
using UnityEngine;
using UnityEngine.AI;

namespace Deutschland.World
{
    /// <summary>
    /// Haus 27: die WG von Bernd und Thorsten neben Rewouts Studio. Zu sehen ist Haus27Modell.fbx,
    /// Haus27.json enthält nur die unsichtbaren Quader für Kollision und Laufwege.
    /// Ursprung ist die Haustür, innen liegt +Z, das Obergeschoss beginnt bei 4,65 m, die Straße liegt 2,22 m tiefer.
    /// </summary>
    sealed class Haus27 : MonoBehaviour
    {
        public const string Name = "Haus 27";
        static readonly Vector3 Door = new Vector3(164.5f, 2.22f, -74f);

        /// <summary>Hier wächst nichts und es stehen keine erzeugten Häuser: Haus, Studio und Fußwege.</summary>
        public static readonly Rect Footprint = new Rect(156.5f, -78.4f, 17.6f, 17.3f);
        public static readonly Rect StudioFootprint = new Rect(175.3f, -74.3f, 9.4f, 8.6f);
        public static readonly Rect[] Paths =
        {
            new Rect(70f, -82f, 2.5f, 62.5f),      // vom Gehweg der Hauptstraße nach Süden
            new Rect(72.5f, -82f, 141.5f, 2.5f),   // an Haus und Studio vorbei bis zu den Wohnhäusern
            new Rect(162.4f, -79.5f, 3.9f, 1.4f), // Haustür
            new Rect(178.75f, -79.5f, 2.5f, 5.2f)  // Studio
        };

        /// <summary>Zufahrt vom Autobahnkreuz zum Parkplatz vor beiden Häusern. Verlauf wie e_haus27_* in traffic.json.</summary>
        public static readonly Rect[] Roads =
        {
            new Rect(162f, -30f, 6f, 15.6f),
            new Rect(147f, -36f, 21f, 6f),
            new Rect(147f, -92f, 6f, 56f),
            new Rect(153f, -92f, 45f, 10f)
        };

        const float DoorAngle = -105f;

        static Haus27 _instance;

        [System.Serializable] sealed class Part
        {
            public string n;
            public float x, y, z, w, h, d, a, r;
            /// <summary>Etage, 0 oder 1.</summary>
            public int f;
        }
        [System.Serializable] sealed class Layout { public Part[] parts; }

        readonly List<Renderer> _upper = new List<Renderer>();
        readonly List<GameObject> _upperWalls = new List<GameObject>();
        readonly List<Transform> _residents = new List<Transform>();
        /// <summary>Dach, Fassade und Giebel: nur von außen zu sehen.</summary>
        readonly List<Renderer> _shell = new List<Renderer>();
        GameObject _roof;
        Transform _doorLeaf;
        Quaternion _doorClosed;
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
            _instance != null && !_instance._inside ? new Vector3(Door.x, 0f, Door.z - 5f) : npc;

        void Build()
        {
            var layout = JsonUtility.FromJson<Layout>(Resources.Load<TextAsset>("Haus27/Haus27").text);
            var walkable = new List<NavMeshBuildSource>();
            foreach (var p in layout.parts)
            {
                var position = new Vector3(p.x, p.y, p.z);
                var size = new Vector3(p.w, p.h, p.d);
                var rotation = Quaternion.Euler(p.a, 0f, p.r);
                var block = new GameObject(p.n);
                block.transform.SetParent(transform, false);
                block.transform.SetLocalPositionAndRotation(position, rotation);
                block.AddComponent<BoxCollider>().size = size;
                // Ebene 2 lässt die Kamera durch, Figuren stoßen trotzdem an. Nur Wände halten sie auf.
                bool wall = p.n == "Putz" || p.n == "Sturz";
                block.layer = (wall || p.n == "Keller" || p.n == "Garage") && p.f == 0 ? 0 : 2;
                if (wall && p.f == 1) _upperWalls.Add(block);
                walkable.Add(new NavMeshBuildSource
                {
                    shape = NavMeshBuildSourceShape.Box,
                    transform = Matrix4x4.TRS(position, rotation, Vector3.one),
                    size = size,
                    area = p.n == "Decke" || p.n == "Podest" || p.n == "Laufflaeche" ? 0 : 1
                });
            }
            ShowModel();
            // Hält die Kamera über dem Dach, solange man draußen ist.
            _roof = new GameObject("Dach");
            _roof.transform.SetParent(transform, false);
            _roof.transform.localPosition = new Vector3(.4f, 11.2f, 6f);
            _roof.AddComponent<BoxCollider>().size = new Vector3(15f, 6.4f, 12.6f);

            var agent = NavMesh.GetSettingsByIndex(0);
            agent.overrideVoxelSize = true;
            agent.voxelSize = .06f;
            agent.agentRadius = .3f; // Zwischen Topf und Treppenwange sind nur 75 cm frei.
            agent.agentHeight = 1.9f;
            agent.agentClimb = .26f;
            agent.agentSlope = 40f;
            _paths = NavMeshBuilder.BuildNavMeshData(agent, walkable, new Bounds(new Vector3(0f, 3.5f, 5f), new Vector3(17f, 11f, 19f)),
                Vector3.zero, Quaternion.identity);
            _pathsInstance = NavMesh.AddNavMeshData(_paths, transform.position, transform.rotation);
        }

        void ShowModel()
        {
            var model = Instantiate(Resources.Load<GameObject>("Haus27/Haus27Modell"), transform);
            model.transform.SetLocalPositionAndRotation(Vector3.zero, Quaternion.Euler(0f, 180f, 0f));
            var facade = Resources.Load<Material>("Haus27/Haus27Fassade");
            foreach (var part in model.GetComponentsInChildren<Renderer>())
            {
                // Die Materialien im Modell heißen wie ihr Farbwert, nur "ref" hat ein Bild.
                part.sharedMaterials = System.Array.ConvertAll(part.sharedMaterials, m =>
                    ColorUtility.TryParseHtmlString("#" + m.name.Split(' ', '.')[0], out var tint) ? WorldMaterials.Get(tint) : facade);
                switch (part.name)
                {
                    case "OG": _upper.Add(part); break;
                    case "Haustuer":
                        _doorLeaf = part.transform;
                        _doorClosed = _doorLeaf.localRotation;
                        break;
                    case "Giebel": case "Fassade": case "Mansarddach": case "Augengaube": case "Vordach": _shell.Add(part); break;
                }
            }
        }

        void LateUpdate()
        {
            var player = GameManager.Instance != null ? GameManager.Instance.player : null;
            if (player == null) return;
            var at = transform.InverseTransformPoint(player.transform.position);
            float feet = at.y - 1f;
            _inside = Mathf.Abs(at.x) < 7.1f && at.z > -.1f && at.z < 12.1f && feet > -.5f && feet < 8f;
            // Auf der Treppe ist ab knapp zwei Dritteln der Höhe das Obergeschoss zu sehen.
            bool above = !_inside || feet > (_above ? 2.9f : 3.1f);
            bool walls = _inside && above;
            if (_roof.activeSelf == _inside)
            {
                _roof.SetActive(!_inside);
                foreach (var part in _shell) part.enabled = !_inside;
            }
            bool open = Mathf.Abs(at.x) < 2.2f && Mathf.Abs(at.z) < 3.4f && feet < 1f;
            _doorLeaf.localRotation = Quaternion.RotateTowards(_doorLeaf.localRotation,
                _doorClosed * Quaternion.Euler(0f, open ? DoorAngle : 0f, 0f), Time.deltaTime * 220f);
            if (above != _above)
            {
                _above = above;
                foreach (var part in _upper) part.enabled = above;
            }
            foreach (var wall in _upperWalls) wall.layer = walls ? 0 : 2;

            foreach (var resident in _residents)
            {
                var spot = transform.InverseTransformPoint(resident.position);
                bool upstairs = spot.y - 1f > 3.3f, stairs = spot.x > 4f && spot.z < 10.3f;
                bool hide = _inside ? !above && upstairs && !stairs : spot.z > .5f;
                foreach (var part in resident.GetComponentsInChildren<Renderer>()) part.forceRenderingOff = hide;
            }
        }

        void OnDestroy()
        {
            if (_pathsInstance.valid) _pathsInstance.Remove();
            if (_paths != null) Destroy(_paths);
        }
    }

    /// <summary>Rundgang eines Bewohners durch beide Etagen von Haus 27.</summary>
    sealed class Haus27Route : MonoBehaviour
    {
        // Punkte aus dem Haus27-Paket, relativ zur Haustür.
        static readonly Vector3[] Tour =
        {
            new Vector3(-3.85f, 0f, 3f), new Vector3(-4.6f, 0f, 9f), new Vector3(1.3f, 0f, 5.9f),
            new Vector3(5.5f, 0f, 1.2f), new Vector3(5.5f, 4.65f, 10.9f), new Vector3(2.4f, 4.65f, 8.4f),
            new Vector3(-4.4f, 4.65f, 9f), new Vector3(-4.6f, 4.65f, 4f), new Vector3(1.5f, 4.65f, 3.2f),
            new Vector3(5.5f, 4.65f, 10.9f), new Vector3(5.5f, 0f, 1.2f), new Vector3(0f, 0f, 2f)
        };

        /// <summary>Nachts: Bernd hat das Bett, Thorsten ist gerade erst eingezogen und nimmt das Sofa.</summary>
        static readonly Vector3[] Sleep = { new Vector3(-4.6f, 4.65f, 4f), new Vector3(-3.85f, 0f, 3f) };

        Transform _house;
        int _number;
        NavMeshAgent _agent;
        int _index;
        float _next, _patience;

        public void Begin(Transform house, int number)
        {
            _house = house;
            _number = number;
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
            float hour = DayNightCycle.Instance != null ? DayNightCycle.Instance.Hour : 12f;
            var stop = hour >= 22f || hour < 6.5f ? Sleep[_number % Sleep.Length] : Tour[_index];
            if (NavMesh.SamplePosition(_house.TransformPoint(stop), out var point, .6f, NavMesh.AllAreas))
                _agent.SetDestination(point.position);
            _index = (_index + 1) % Tour.Length;
        }
    }
}
