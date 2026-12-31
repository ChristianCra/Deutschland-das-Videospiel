using System.Collections.Generic;
using Deutschland.Characters;
using UnityEngine;
using UnityEngine.Rendering;

namespace Deutschland.UI
{
    internal sealed class QuestPortraits
    {
        const int Resolution = 96;
        const int Layer = 31;
        static readonly Vector3 Studio = new Vector3(0f, -3000f, 0f);
        readonly Dictionary<string, Texture2D> _textures = new Dictionary<string, Texture2D>();
        readonly Transform _parent;
        Camera _camera;

        public QuestPortraits(Transform parent) => _parent = parent;

        public Texture2D Get(string id)
        {
            if (_textures.TryGetValue(id, out var cached)) return cached;
            if (SystemInfo.graphicsDeviceType == GraphicsDeviceType.Null) return null;
            var prefab = Resources.Load<GameObject>($"{FigurRig.Folder}/{id}") ??
                Resources.Load<GameObject>($"{FigurRig.Folder}/standard");
            if (prefab == null) return null;

            if (_camera == null) CreateStudio();
            var model = Object.Instantiate(prefab, Studio, Quaternion.identity, _camera.transform.parent);
            foreach (var t in model.GetComponentsInChildren<Transform>(true)) t.gameObject.layer = Layer;
            foreach (var animator in model.GetComponentsInChildren<Animator>()) animator.enabled = false;

            var renderers = model.GetComponentsInChildren<Renderer>();
            if (renderers.Length == 0)
            {
                Object.Destroy(model);
                return null;
            }
            Bounds bounds = renderers[0].bounds;
            foreach (var r in renderers)
            {
                bounds.Encapsulate(r.bounds);
                if (r is SkinnedMeshRenderer skinned) skinned.updateWhenOffscreen = true;
            }

            float height = Mathf.Max(0.5f, bounds.size.y);
            var target = new Vector3(bounds.center.x, bounds.max.y - height * 0.18f, bounds.center.z);
            _camera.orthographicSize = height * 0.245f;
            _camera.transform.position = target + new Vector3(0.30f, 0.06f, 4f);
            _camera.transform.LookAt(target);
            var original = RenderTexture.active;
            var frame = RenderTexture.GetTemporary(Resolution, Resolution, 24, RenderTextureFormat.ARGB32);
            _camera.targetTexture = frame;
            _camera.Render();
            RenderTexture.active = frame;
            var portrait = new Texture2D(Resolution, Resolution, TextureFormat.RGB24, false)
            {
                name = "Questgeber-Porträt " + id,
                filterMode = FilterMode.Bilinear,
                wrapMode = TextureWrapMode.Clamp
            };
            portrait.ReadPixels(new Rect(0f, 0f, Resolution, Resolution), 0, 0);
            portrait.Apply(false, true);
            _camera.targetTexture = null;
            RenderTexture.active = original;
            RenderTexture.ReleaseTemporary(frame);
            model.SetActive(false);
            Object.Destroy(model);
            _textures[id] = portrait;
            return portrait;
        }

        void CreateStudio()
        {
            var room = new GameObject("Questgeber-Porträts").transform;
            room.SetParent(_parent, false);
            var view = new GameObject("Porträtkamera").transform;
            view.SetParent(room, false);
            _camera = view.gameObject.AddComponent<Camera>();
            _camera.enabled = false;
            _camera.orthographic = true;
            _camera.clearFlags = CameraClearFlags.SolidColor;
            _camera.backgroundColor = new Color32(62, 54, 76, 255);
            _camera.cullingMask = 1 << Layer;
            _camera.nearClipPlane = 0.05f;
            _camera.farClipPlane = 12f;
            var lamp = new GameObject("Porträtlicht").AddComponent<Light>();
            lamp.transform.SetParent(room, false);
            lamp.transform.SetPositionAndRotation(Studio + new Vector3(-2f, 4f, 3f),
                Quaternion.LookRotation(new Vector3(2f, -3f, -3f)));
            lamp.type = LightType.Point;
            lamp.range = 10f;
            lamp.intensity = 4.5f;
            lamp.cullingMask = 1 << Layer;
        }

        public void Dispose()
        {
            foreach (var portrait in _textures.Values) Object.Destroy(portrait);
            if (_camera != null) Object.Destroy(_camera.transform.parent.gameObject);
        }
    }
}
