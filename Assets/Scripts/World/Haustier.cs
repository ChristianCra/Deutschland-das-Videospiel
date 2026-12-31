using System;
using Deutschland.Core;
using UnityEngine;

namespace Deutschland.World
{
    public sealed class Haustier : MonoBehaviour
    {
        Animation _animation;
        AudioSource _sound;
        Vector3 _home, _target;
        float _speed, _wait, _nextCall;
        bool _walking;

        public static void Spawn(Transform parent)
        {
            Add(parent, true, new Vector3(7, 0, 9));
            Add(parent, false, new Vector3(-8, 0, 10));
            Add(parent, true, new Vector3(118, 0, -63));
            Add(parent, false, new Vector3(-164, 0, 14));
        }

        static void Add(Transform parent, bool dog, Vector3 home)
        {
            string key = dog ? "Dog" : "Cat";
            var asset = Resources.Load<GameObject>("Haustiere/" + key);
            var clip = Resources.Load<AudioClip>(dog ? "Haustiere/Bellen" : "Haustiere/Miauen");
            if (asset == null || clip == null)
            {
                Debug.LogWarning("Haustier-Asset fehlt: " + key);
                return;
            }

            var root = new GameObject(dog ? "Hund" : "Katze");
            root.transform.SetParent(parent, false);
            root.transform.position = Grounded(home);
            var model = Instantiate(asset, root.transform);
            // Both source models face +X after FBX import.
            model.transform.localRotation = Quaternion.Euler(0, -90, 0);
            var skin = model.GetComponentInChildren<SkinnedMeshRenderer>();
            var materials = skin.sharedMaterials;
            for (int i = 0; i < materials.Length; i++)
            {
                var tint = dog ? new Color32(143, 97, 63, 255) : materials[i].name switch
                {
                    "White" => new Color32(230, 219, 205, 255),
                    "Pink" => new Color32(166, 105, 117, 255),
                    _ => new Color32(110, 117, 127, 255)
                };
                materials[i] = WorldMaterials.Get(tint);
            }
            skin.sharedMaterials = materials;
            Bounds bounds = skin.bounds;
            float scale = (dog ? 1f : .63f) / Mathf.Max(bounds.size.x, bounds.size.z);
            model.transform.localScale *= scale;
            var bottom = new Vector3(bounds.center.x, bounds.min.y, bounds.center.z);
            model.transform.position += (root.transform.position - bottom) * scale;

            var motion = model.GetComponent<Animation>();
            if (motion == null) motion = model.AddComponent<Animation>();
            foreach (var animation in Resources.LoadAll<AnimationClip>("Haustiere/" + key))
            {
                if (animation.name.EndsWith("Idle", StringComparison.OrdinalIgnoreCase))
                    motion.AddClip(animation, "Idle");
                else if (animation.name.EndsWith("Walking", StringComparison.OrdinalIgnoreCase))
                    motion.AddClip(animation, "Walking");
            }
            motion.wrapMode = WrapMode.Loop;
            motion.Play("Idle");

            var sound = root.AddComponent<AudioSource>();
            sound.clip = clip;
            sound.playOnAwake = false;
            sound.spatialBlend = 1f;
            sound.dopplerLevel = 0f;
            sound.rolloffMode = AudioRolloffMode.Linear;
            sound.minDistance = 1.8f;
            sound.maxDistance = dog ? 20f : 13f;
            var pet = root.AddComponent<Haustier>();
            pet._home = home;
            pet._animation = motion;
            pet._sound = sound;
            pet._speed = dog ? 1.2f : .85f;
            pet._wait = UnityEngine.Random.Range(2f, 5f);
            pet._nextCall = UnityEngine.Random.Range(3f, 8f);
        }

        void Update()
        {
            var game = GameManager.Instance;
            bool active = game != null && !game.Paused && !game.InCharacterSelect && game.player != null;
            _sound.volume = active ? GameSettings.Effects01 * .72f : 0f;
            if (!active) return;

            var playerOffset = game.player.transform.position - transform.position;
            if (playerOffset.sqrMagnitude < _sound.maxDistance * _sound.maxDistance)
            {
                _nextCall -= Time.deltaTime;
                if (_nextCall <= 0f)
                {
                    _sound.Play();
                    _nextCall = UnityEngine.Random.Range(16f, 28f);
                }
            }
            if (playerOffset.sqrMagnitude > 55f * 55f) return;

            transform.position = Grounded(transform.position);
            if (!_walking)
            {
                _wait -= Time.deltaTime;
                if (_wait > 0f) return;
                var offset = UnityEngine.Random.insideUnitCircle * 3.5f;
                _target = Grounded(_home + new Vector3(offset.x, 0f, offset.y));
                _walking = true;
                _animation.CrossFade("Walking", .16f);
            }
            var direction = _target - transform.position;
            direction.y = 0;
            float distance = direction.magnitude;
            float step = _speed * Time.deltaTime;
            if (distance <= step || Physics.SphereCast(transform.position + Vector3.up * .32f, .18f,
                    direction.normalized, out _, .27f + step, ~0, QueryTriggerInteraction.Ignore))
            {
                _walking = false;
                _wait = UnityEngine.Random.Range(2f, 6f);
                _animation.CrossFade("Idle", .16f);
                return;
            }
            transform.rotation = Quaternion.RotateTowards(transform.rotation, Quaternion.LookRotation(direction), 240f * Time.deltaTime);
            transform.position = Grounded(transform.position + direction.normalized * step);
        }

        static Vector3 Grounded(Vector3 position)
        {
            var terrain = WorldStreamer.Instance?.Landscape;
            position.y = (terrain?.Height(position.x, position.z) ?? 0f) + .025f;
            return position;
        }
    }
}
