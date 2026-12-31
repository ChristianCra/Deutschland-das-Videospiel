using System.Collections.Generic;
using UnityEngine;

namespace Deutschland.Characters
{
    /// <summary>Kleine Spielanimation für Tripo-Skelette ohne zugewiesenen Animator-Controller.</summary>
    sealed class FigurenPose
    {
        readonly Joint _head;
        readonly Joint _spine;
        readonly Joint[] _arms = new Joint[2];
        readonly Joint[] _forearms = new Joint[2];
        readonly bool _handsInPockets;
        readonly Joint[] _thighs = new Joint[2];
        readonly Joint[] _shins = new Joint[2];
        readonly float[] _restArm = new float[2];
        float _phase;
        float _airPose;

        readonly struct Joint
        {
            readonly Transform _bone;
            readonly Quaternion _rest;
            readonly Vector3 _right;
            readonly Vector3 _forward;

            public Joint(Transform bone, Transform model)
            {
                _bone = bone;
                _rest = bone == null ? Quaternion.identity : bone.localRotation;
                _right = bone == null ? Vector3.right : bone.InverseTransformDirection(model.right);
                _forward = bone == null ? Vector3.forward : bone.InverseTransformDirection(model.forward);
            }

            public void Rotate(float pitch, float roll = 0f)
            {
                if (_bone != null)
                    _bone.localRotation = _rest * Quaternion.AngleAxis(pitch, _right) * Quaternion.AngleAxis(roll, _forward);
            }
        }

        public static FigurenPose For(Transform model, bool handsInPockets = false)
        {
            if (model.GetComponentInChildren<SkinnedMeshRenderer>() == null) return null;
            var bones = new Dictionary<string, Transform>();
            foreach (var t in model.GetComponentsInChildren<Transform>())
                bones[t.name] = t;
            if (!bones.ContainsKey("Left_UpperArm") || !bones.ContainsKey("Right_UpperArm") || !bones.ContainsKey("Hips"))
                return null;
            return new FigurenPose(model, bones, handsInPockets);
        }

        FigurenPose(Transform model, Dictionary<string, Transform> bones, bool handsInPockets)
        {
            _handsInPockets = handsInPockets;
            Transform Bone(string name) => bones.TryGetValue(name, out var bone) ? bone : null;
            _head = new Joint(Bone("Head"), model);
            _spine = new Joint(Bone("Spine"), model);
            for (int i = 0; i < _arms.Length; i++)
            {
                string side = i == 0 ? "Left_" : "Right_";
                var shoulder = Bone(side + "UpperArm");
                var elbow = Bone(side + "LowerArm");
                _arms[i] = new Joint(shoulder, model);
                _forearms[i] = new Joint(elbow, model);
                _thighs[i] = new Joint(Bone(side + "UpperLeg"), model);
                _shins[i] = new Joint(Bone(side + "LowerLeg"), model);
                _restArm[i] = elbow == null ? 0f : Mathf.Clamp(
                    Vector3.SignedAngle(Vector3.ProjectOnPlane(elbow.position - shoulder.position, model.forward),
                        -model.up, model.forward), -75f, 75f);
            }
        }

        public void Animate(float dt, float speed, bool sprint, bool talking, bool inAir = false, float vape = 0f)
        {
            float movement = Mathf.InverseLerp(0.1f, 5f, speed);
            _phase = Mathf.Repeat(_phase + dt * Mathf.Lerp(1.7f, sprint ? 16f : 9f, movement), Mathf.PI * 2f);
            _airPose = Mathf.MoveTowards(_airPose, inAir ? 1f : 0f, dt * 12f);
            float stride = Mathf.Sin(_phase);
            _head.Rotate(talking ? Mathf.Sin(Time.time * 7f) * 6f : Mathf.Sin(_phase) * 1.4f);
            float lean = (sprint ? 12f : 4f) * movement + Mathf.Sin(_phase * 2f) * Mathf.Lerp(1.1f, 0.7f, movement);
            _spine.Rotate(Mathf.Lerp(lean, 10f, _airPose));
            for (int i = 0; i < _arms.Length; i++)
            {
                float step = i == 0 ? stride : -stride;
                float gesture = talking && i == 0 ? Mathf.Sin(Time.time * 4.5f) * 10f - 18f : 0f;
                if (_handsInPockets)
                {
                    float inward = i == 0 ? 8f : -8f;
                    _arms[i].Rotate(-8f, _restArm[i] + inward);
                    _forearms[i].Rotate(-34f, inward);
                }
                else
                {
                    float swing = Mathf.Lerp(-step * (sprint ? 33f : 19f) * movement + gesture, i == 0 ? 27f : -24f, _airPose);
                    float toMouth = i == 1 ? vape : 0f;
                    _arms[i].Rotate(Mathf.Lerp(swing, -42f, toMouth), _restArm[i]);
                    _forearms[i].Rotate(-105f * toMouth, 28f * toMouth);
                }
                _thighs[i].Rotate(Mathf.Lerp(step * (sprint ? 55f : 30f) * movement, i == 0 ? -31f : -14f, _airPose));
                _shins[i].Rotate(Mathf.Lerp(Mathf.Max(0f, -step) * (sprint ? 64f : 29f) * movement, i == 0 ? 33f : 43f, _airPose));
            }
        }
    }
}
