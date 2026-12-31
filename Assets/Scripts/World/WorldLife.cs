using System.Collections.Generic;
using Deutschland.Characters;
using Deutschland.Vehicles;
using UnityEngine;

namespace Deutschland.World
{
    public sealed class WorldLife : MonoBehaviour
    {
        static readonly string[] Pedestrians = { "kunde", "casino_gast", "arbeiter", "sponsor" };

        Vector3 _from, _to;
        float _phase, _travel, _pause;
        Landscape _ground;
        Transform _body, _head;
        bool _hare;

        internal static void AddWalkers(Transform parent, Landscape ground, List<(Vector2 from, Vector2 to)> paths)
        {
            if (paths.Count == 0) return;
            Physics.SyncTransforms();
            for (int i = 0; i < paths.Count; i++)
            {
                var (from, to) = paths[i];
                bool clear = true;
                for (int j = 0; j <= 12; j++)
                {
                    Vector2 p = Vector2.Lerp(from, to, j / 12f);
                    var feet = new Vector3(p.x, ground.Height(p.x, p.y), p.y);
                    if (!Physics.CheckCapsule(feet + Vector3.up * 0.48f, feet + Vector3.up * 1.55f,
                        0.32f, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore)) continue;
                    clear = false;
                    break;
                }
                if (!clear) continue;

                int variation = Mathf.Abs(Mathf.RoundToInt(from.x * 17f + from.y * 11f));
                // FigurRig setzt die Füße einen Meter unter den Ursprung der Figur.
                var walker = Spawn(parent, "Passant", new Vector3(from.x, 1.03f, from.y),
                    new Vector3(to.x, 1.03f, to.y), 1.1f + variation % 5 * 0.13f, variation * 0.17f, ground);
                var rig = FigurRig.Attach(walker.gameObject, Pedestrians[variation % Pedestrians.Length], false);
                var animator = rig.GetComponentInChildren<Animator>();
                if (animator != null) animator.cullingMode = AnimatorCullingMode.CullUpdateTransforms;
            }
        }

        internal static Transform Part(Transform parent, string name, PrimitiveType shape, Vector3 position,
            Vector3 scale, Color color, bool collider = false)
        {
            var part = VehicleFactory.Prop(parent, name, shape, parent.TransformPoint(position), scale, color, collider).transform;
            part.localRotation = Quaternion.identity;
            return part;
        }

        internal static void AddAnimal(Transform parent, Vector3 from, Vector3 to, bool hare, float phase, Landscape ground = null)
        {
            var animal = Spawn(parent, hare ? "Feldhase" : "Taube", from, to, hare ? 0.68f : 0.46f, phase, ground);
            animal._hare = hare;
            animal._body = new GameObject("Körper").transform;
            animal._body.SetParent(animal.transform, false);
            var body = animal._body;
            var fur = hare ? new Color32(143, 104, 71, 255) : new Color32(112, 124, 145, 255);
            var dark = hare ? new Color32(101, 72, 58, 255) : new Color32(70, 78, 105, 255);
            var cream = new Color32(225, 214, 193, 255);
            Transform Ellipse(Transform root, string name, Vector3 p, Vector3 size, Color tint) =>
                Part(root, name, PrimitiveType.Sphere, p, size, tint);

            Ellipse(body, "Rumpf", new Vector3(0, 0.22f, 0), new Vector3(0.31f, 0.34f, 0.56f), fur);
            animal._head = new GameObject("Kopf").transform;
            animal._head.SetParent(body, false);
            animal._head.localPosition = new Vector3(0f, 0.35f, 0.23f);
            Ellipse(animal._head, "Kopfform", Vector3.zero, new Vector3(0.22f, 0.24f, 0.25f), hare ? fur : new Color32(85, 117, 124, 255));
            Ellipse(body, "Schwanz", new Vector3(0, 0.21f, -0.29f), hare ? new Vector3(0.16f, 0.14f, 0.17f) : new Vector3(0.20f, 0.09f, 0.28f), hare ? cream : dark);
            Ellipse(animal._head, hare ? "Schnauze" : "Schnabel", new Vector3(0, -0.02f, 0.13f), new Vector3(0.08f, 0.07f, 0.13f),
                hare ? cream : new Color32(225, 155, 94, 255));
            for (int side = -1; side <= 1; side += 2)
            {
                Ellipse(animal._head, "Auge", new Vector3(side * 0.094f, 0.03f, 0.07f), Vector3.one * 0.047f, Color.black);
                Ellipse(body, hare ? "Ohr" : "Flügel", hare ? new Vector3(side * 0.07f, 0.55f, 0.16f) : new Vector3(side * 0.136f, 0.22f, 0.02f),
                    hare ? new Vector3(0.081f, 0.32f, 0.1f) : new Vector3(0.13f, 0.21f, 0.44f), dark)
                    .localRotation = Quaternion.Euler(hare ? -19f : 10f, 0f, side * (hare ? -12f : 6f));
                Ellipse(body, "Fuß", new Vector3(side * 0.095f, 0.045f, 0.11f), new Vector3(0.09f, 0.09f, 0.19f), hare ? dark : new Color32(173, 103, 101, 255));
            }
        }

        static WorldLife Spawn(Transform parent, string name, Vector3 from, Vector3 to, float speed, float phase, Landscape ground = null)
        {
            Debug.Assert((to - from).sqrMagnitude > 0.01f && speed > 0f, "Weltleben benötigt einen begehbaren Weg.");
            var actor = new GameObject(name).AddComponent<WorldLife>();
            actor.transform.SetParent(parent, false);
            actor._from = from;
            actor._to = to;
            actor._ground = ground;
            actor._phase = phase;
            actor._travel = Vector3.Distance(from, to) / speed;
            actor._pause = 1.1f + Mathf.Repeat(phase, 1.6f);
            actor.Pose(true);
            return actor;
        }

        void Update() => Pose(false);

        void Pose(bool snap)
        {
            float leg = _travel + _pause;
            float cycle = Mathf.Repeat(Time.time + _phase, 2f * leg);
            bool returning = cycle >= leg;
            float progress = Mathf.Clamp01((returning ? cycle - leg : cycle) / _travel);
            Vector3 position = Vector3.Lerp(_from, _to, returning ? 1f - progress : progress);
            if (_ground != null) position.y += _ground.Height(position.x, position.z);
            transform.localPosition = position;
            var heading = Quaternion.LookRotation(returning ? _from - _to : _to - _from);
            transform.localRotation = snap ? heading : Quaternion.RotateTowards(transform.localRotation, heading, 320f * Time.deltaTime);

            if (_body == null) return;
            float beat = (Time.time + _phase) * (_hare ? 8f : 13f);
            _body.localPosition = Vector3.up * (progress < 1f ? Mathf.Abs(Mathf.Sin(beat)) * (_hare ? 0.16f : 0.045f) : 0f);
            if (!_hare) _head.localPosition = new Vector3(0f, 0.35f - Mathf.Max(0f, Mathf.Sin(beat * 0.65f)) * (progress < 1f ? 0.03f : 0.12f), 0.23f);
        }
    }
}
