using System;
using Deutschland.Characters;
using Deutschland.Core;
using UnityEngine;
using UnityEngine.UI;

namespace Deutschland.UI
{
    public sealed class WardrobeScreen : MonoBehaviour
    {
        const int PreviewLayer = 30;
        static readonly string[][] Options =
        {
            new[] { "Zip-Jacke", "Worker-Jacke", "Hoodie" },
            new[] { "Jeans", "Cargohose", "Chino" },
            new[] { "Sneaker", "Stiefel", "Laufschuhe" }
        };

        static readonly string[] Labels = { "Oberteil", "Hose", "Schuhe" };
        readonly Button[,] _choices = new Button[Options.Length, Options[0].Length];
        PlayerLook _look;
        string _characterId;
        Action _onCancel;
        Action<PlayerLook> _onApply;
        GameObject _stage, _model;
        RenderTexture _texture;
        Button _apply;
        int _openedFrame;

        public static void Open(Transform parent, string characterId, PlayerLook look, Action<PlayerLook> apply, Action cancel)
        {
            var root = new GameObject("Charakter anpassen");
            root.transform.SetParent(parent, false);
            var screen = root.AddComponent<WardrobeScreen>();
            screen._characterId = characterId;
            screen._look = look;
            screen._onApply = apply;
            screen._onCancel = cancel;
            screen._openedFrame = Time.frameCount;
            screen.Build();
            screen.Refresh();
            MenuKit.Select(look.IsCustom ? screen._choices[0, Mathf.Clamp(look.top, 0, Options[0].Length - 1)] : screen._apply);
        }

        void Build()
        {
            var canvas = UIFactory.CreateCanvas("Charakter anpassen Canvas", 75);
            canvas.transform.SetParent(transform, false);
            var backdrop = UIFactory.Panel(canvas.transform, "Hintergrund", Vector2.zero, Vector2.one,
                new Vector2(.5f, .5f), Vector2.zero, Vector2.zero, UiStyle.Backdrop, false);
            var panel = Centered(backdrop, "Kleiderschrank", Vector2.zero, new Vector2(1180, 790), UiStyle.CardStrong);
            var title = Centered(panel, "Titel", new Vector2(0, 334), new Vector2(1096, 74), Color.clear);
            UIFactory.Label(title, "TitelText", 49, TextAnchor.MiddleLeft, UiStyle.Text, 0).text = "Charakter anpassen";

            var preview = Centered(panel, "Vorschau", new Vector2(-323, -12), new Vector2(450, 576), UiStyle.Backdrop);
            var image = new GameObject("3D-Vorschau", typeof(RectTransform), typeof(RawImage)).GetComponent<RawImage>();
            image.transform.SetParent(preview, false);
            MenuKit.Stretch((RectTransform)image.transform, 12, 12, 12, 12);
            image.raycastTarget = false;
            BuildPreview(image);

            var controls = Centered(panel, "Auswahl", new Vector2(241, -7), new Vector2(614, 576), Color.clear);
            var column = MenuKit.Column(controls, "Kategorien", 16, 0);
            column.GetComponent<VerticalLayoutGroup>().childAlignment = TextAnchor.MiddleCenter;
            MenuKit.Stretch(column, 0, 0, 0, 0);
            for (int row = 0; row < Options.Length; row++)
            {
                int category = row;
                MenuKit.Heading(column, Labels[row], 25, UiStyle.Text, 32);
                var options = MenuKit.Row(column, Labels[row], 55, 12);
                for (int i = 0; i < Options[row].Length; i++)
                {
                    int option = i;
                    _choices[row, i] = MenuKit.AddButton(options, Options[row][i], () => Choose(category, option), 55, 22);
                }
            }

            var actions = MenuKit.Row(column, "Aktionen", 64, 12);
            MenuKit.AddButton(actions, "Zurück", Cancel, 64);
            _apply = MenuKit.AddButton(actions, "Übernehmen", Apply, 64);
        }

        static RectTransform Centered(Transform parent, string name, Vector2 position, Vector2 size, Color color)
        {
            var center = new Vector2(.5f, .5f);
            return UIFactory.Panel(parent, name, center, center, center, position, size, color);
        }

        void BuildPreview(RawImage image)
        {
            _stage = new GameObject("Kleiderschrank Vorschau");
            _stage.transform.position = new Vector3(0, -500, 0);
            _texture = new RenderTexture(512, 650, 24) { name = "Kleiderschrank Vorschau", antiAliasing = 4 };
            image.texture = _texture;
            var rig = new GameObject("Vorschaukamera").AddComponent<Camera>();
            rig.transform.SetParent(_stage.transform, false);
            rig.transform.localPosition = new Vector3(.20f, 1.12f, 3.2f);
            rig.transform.LookAt(_stage.transform.position + Vector3.up * .94f);
            rig.orthographic = true;
            rig.orthographicSize = 1.07f;
            rig.clearFlags = CameraClearFlags.SolidColor;
            rig.backgroundColor = new Color(.13f, .17f, .24f);
            rig.cullingMask = 1 << PreviewLayer;
            rig.farClipPlane = 10;
            rig.allowHDR = false;
            rig.targetTexture = _texture;
            AddLight(new Vector3(32, -25, 0), 1.28f);
            AddLight(new Vector3(18, 135, 0), .54f);

            var asset = _look.IsCustom ? _look.LoadModel() : FigurRig.LoadModel(_characterId);
            if (asset != null)
            {
                _model = Instantiate(asset, _stage.transform);
                foreach (var child in _model.GetComponentsInChildren<Transform>(true))
                    child.gameObject.layer = PreviewLayer;
                foreach (var collider in _model.GetComponentsInChildren<Collider>(true))
                    collider.enabled = false;
            }
        }

        void AddLight(Vector3 angle, float intensity)
        {
            var light = new GameObject("Vorschaulicht").AddComponent<Light>();
            light.transform.SetParent(_stage.transform, false);
            light.transform.localRotation = Quaternion.Euler(angle);
            light.type = LightType.Directional;
            light.intensity = intensity;
            light.cullingMask = 1 << PreviewLayer;
        }

        void Choose(int row, int value)
        {
            switch (row)
            {
                case 0: _look.top = value; break;
                case 1: _look.pants = value; break;
                case 2: _look.shoes = value; break;
            }
            Refresh();
        }

        void Refresh()
        {
            if (_model != null && _look.IsCustom) _look.Apply(_model);

            int[] selected = { _look.top, _look.pants, _look.shoes };
            for (int row = 0; row < Options.Length; row++)
            {
                for (int i = 0; i < Options[row].Length; i++)
                {
                    var choice = _choices[row, i];
                    choice.interactable = _look.IsCustom;
                    var colors = choice.colors;
                    colors.normalColor = i == selected[row] && choice.interactable ? MenuKit.ButtonHover : MenuKit.ButtonNormal;
                    choice.colors = colors;
                    MenuKit.LabelOf(choice).text = i == selected[row] && choice.interactable
                        ? "<b>" + Options[row][i] + "</b>" : Options[row][i];
                }
            }
        }

        void Update()
        {
            if (Time.frameCount != _openedFrame && InputReader.BackPressed) Cancel();
            if (_model != null)
                _model.transform.localRotation = Quaternion.Euler(0, 26f * Mathf.Sin(Time.unscaledTime * .85f), 0);
        }

        void Apply()
        {
            Close();
            _onApply(_look);
        }

        void Cancel()
        {
            Close();
            _onCancel();
        }

        void Close()
        {
            gameObject.SetActive(false);
            _stage.SetActive(false);
            Destroy(gameObject);
        }

        void OnDestroy()
        {
            if (_stage != null) Destroy(_stage);
            if (_texture != null)
            {
                _texture.Release();
                Destroy(_texture);
            }
        }
    }
}
