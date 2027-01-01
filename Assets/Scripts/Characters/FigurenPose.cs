using System.Collections.Generic;
using UnityEngine;

namespace Deutschland.Characters
{
    /// <summary>
    /// Gehen, Rennen, Springen und Stehen für Skelette ohne Animator-Controller.
    /// Die Schrittlänge folgt aus Tempo und Beinlänge, damit die Füße nicht über den Boden rutschen.
    /// </summary>
    sealed class FigurenPose
    {
        readonly Transform _model;
        readonly Transform _hipsBone;
        readonly Vector3 _hipsRest;
        readonly Joint _hips;
        readonly Joint _head;
        readonly Joint _spine;
        readonly Joint[] _arms = new Joint[2];
        readonly Joint[] _forearms = new Joint[2];
        readonly Joint[] _elbows = new Joint[2];
        readonly bool _handsInPockets;
        readonly Joint[] _thighs = new Joint[2];
        readonly Joint[] _shins = new Joint[2];
        readonly Joint[] _feet = new Joint[2];
        readonly float[] _restArm = new float[2];
        readonly float _thighLength, _shinLength;
        /// <summary>Beine ohne Knie (Thorsten Toaster): Die Figur watschelt.</summary>
        readonly bool _stiffLegs;
        float _phase;
        float _airPose;

        readonly struct Joint
        {
            readonly Transform _bone;
            readonly Quaternion _rest;
            readonly Vector3 _right;
            readonly Vector3 _forward;
            readonly Vector3 _up;

            /// <param name="armRoll">Drehung des Oberarms aus der Ruhehaltung: der Ellbogen beugt danach um die Querachse des Körpers.</param>
            public Joint(Transform bone, Transform model, float armRoll = 0f)
            {
                _bone = bone;
                _rest = bone == null ? Quaternion.identity : bone.localRotation;
                var turn = Quaternion.AngleAxis(-armRoll, model.forward);
                _right = bone == null ? Vector3.right : bone.InverseTransformDirection(turn * model.right);
                _forward = bone == null ? Vector3.forward : bone.InverseTransformDirection(turn * model.forward);
                _up = bone == null ? Vector3.up : bone.InverseTransformDirection(turn * model.up);
            }

            public Quaternion Pose(float pitch, float roll = 0f, float yaw = 0f) => _rest * Quaternion.AngleAxis(yaw, _up)
                * Quaternion.AngleAxis(pitch, _right) * Quaternion.AngleAxis(roll, _forward);

            public void Rotate(float pitch, float roll = 0f, float yaw = 0f) => Set(Pose(pitch, roll, yaw));

            public void Set(Quaternion pose)
            {
                if (_bone != null) _bone.localRotation = pose;
            }
        }

        public static FigurenPose For(Transform model, bool handsInPockets = false)
        {
            var bones = new Dictionary<string, Transform>();
            foreach (var t in model.GetComponentsInChildren<Transform>())
                bones[t.name] = t;
            if (!bones.ContainsKey("Left_UpperArm") || !bones.ContainsKey("Right_UpperArm") || !bones.ContainsKey("Hips"))
                return null;
            return new FigurenPose(model, bones, handsInPockets);
        }

        FigurenPose(Transform model, Dictionary<string, Transform> bones, bool handsInPockets)
        {
            _model = model;
            _handsInPockets = handsInPockets;
            Transform Bone(string name) => bones.TryGetValue(name, out var bone) ? bone : null;
            _hipsBone = Bone("Hips");
            _hipsRest = _hipsBone.localPosition;
            _hips = new Joint(_hipsBone, model);
            _head = new Joint(Bone("Head"), model);
            _spine = new Joint(Bone("Spine"), model);
            for (int i = 0; i < _arms.Length; i++)
            {
                string side = i == 0 ? "Left_" : "Right_";
                var shoulder = Bone(side + "UpperArm");
                var elbow = Bone(side + "LowerArm");
                _restArm[i] = elbow == null ? 0f : Mathf.Clamp(
                    Vector3.SignedAngle(Vector3.ProjectOnPlane(elbow.position - shoulder.position, model.forward),
                        -model.up, model.forward), -75f, 75f);
                _arms[i] = new Joint(shoulder, model);
                _forearms[i] = new Joint(elbow, model);
                _elbows[i] = new Joint(elbow, model, _restArm[i]);
                _thighs[i] = new Joint(Bone(side + "UpperLeg"), model);
                _shins[i] = new Joint(Bone(side + "LowerLeg"), model);
                _feet[i] = new Joint(Bone(side + "Foot"), model);
            }
            Transform hip = Bone("Left_UpperLeg"), knee = Bone("Left_LowerLeg");
            if (hip == null) return;
            float hipHeight = Vector3.Dot(hip.position - model.position, model.up);
            _stiffLegs = knee == null;
            _thighLength = _stiffLegs ? hipHeight : Vector3.Distance(hip.position, knee.position);
            _shinLength = _stiffLegs ? 0f : Mathf.Max(0.1f, hipHeight - _thighLength);
        }

        public void Animate(float dt, float speed, bool sprint, bool talking, bool inAir = false, float vape = 0f)
        {
            float leg = _thighLength > 0f ? _thighLength + _shinLength : 0.8f;
            float move = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(0.05f, 0.6f, speed));
            float run = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(2f, 4.5f, speed));
            float fast = Mathf.InverseLerp(5f, 11.5f, speed);
            // Ein Schritt (halber Zyklus): gehend wächst die Länge mit dem Tempo, rennend kommt die Flugphase dazu.
            float walkStep = leg * 0.72f * Mathf.Sqrt(Mathf.Clamp(speed, 0.3f, 2.5f) / 1.3f);
            float step = Mathf.Lerp(walkStep, Mathf.Max(walkStep, speed / Mathf.Lerp(3f, 4.4f, fast)), run);
            step = Mathf.Max(step, speed / 4.5f); // kurze Beine trippeln sonst zu schnell
            float swingAngle = move * Mathf.Lerp(Mathf.Asin(Mathf.Min(0.6f, step / (2f * leg))) * Mathf.Rad2Deg,
                Mathf.Lerp(36f, 50f, fast), run);
            _phase = Mathf.Repeat(_phase + dt * Mathf.Lerp(1.7f, Mathf.PI * speed / step, move), Mathf.PI * 2f);
            _airPose = Mathf.MoveTowards(_airPose, inAir ? 1f : 0f, dt * 12f);
            float ground = 1f - _airPose;

            float reach = 0f;
            for (int i = 0; i < _thighs.Length; i++)
            {
                float phase = _phase + i * Mathf.PI;
                float hip = Mathf.Sin(phase) * swingAngle + 7f * run * move;
                // Schwungphase (Bein kommt nach vorn): Knie stark beugen. Standphase: beim Auftreten leicht federn.
                float lift = Mathf.Pow(Mathf.Max(0f, Mathf.Cos(phase + 0.4f)), 1.4f) * Mathf.Lerp(54f, Mathf.Lerp(88f, 112f, fast), run);
                float load = Mathf.Pow(Mathf.Max(0f, Mathf.Cos(phase - 2.3f)), 3f) * Mathf.Lerp(9f, 24f, run);
                float knee = (lift + load + 3f) * move;
                // Fuß: Ferse zuerst aufsetzen, flach stehen, über die Zehen abrollen.
                float toes = (38f * Bump(phase + 1.25f) - 14f * Bump(phase - 1.5f)) * move;

                _thighs[i].Rotate(Mathf.Lerp(-hip, i == 0 ? -31f : -14f, _airPose));
                _shins[i].Rotate(Mathf.Lerp(knee, i == 0 ? 33f : 43f, _airPose));
                _feet[i].Rotate(Mathf.Clamp(toes + hip - knee, -30f, 40f) * ground * move);
                reach = Mathf.Max(reach, _thighLength * Mathf.Cos(hip * Mathf.Deg2Rad)
                    + _shinLength * Mathf.Cos((hip - knee) * Mathf.Deg2Rad));
            }

            // Hüfte sinkt so weit, dass das tragende Bein den Boden berührt. Im Rennen hebt der Sprung zwischen den Schritten.
            float stride = Mathf.Sin(_phase);
            float bob = _thighLength > 0f ? reach - _thighLength - _shinLength
                : Mathf.Abs(Mathf.Cos(_phase)) * 0.05f * move;
            bob += stride * stride * run * leg * 0.09f;
            _hipsBone.localPosition = _hipsRest + _hipsBone.parent.InverseTransformVector(_model.up * (bob * ground));
            float twist = stride * Mathf.Lerp(5f, 9f, run) * move * ground;
            float sway = Mathf.Cos(_phase) * (_stiffLegs ? 9f : Mathf.Lerp(2.5f, 1.5f, run)) * move * ground;
            _hips.Rotate(0f, sway, twist);

            float lean = move * Mathf.Lerp(2.5f, Mathf.Lerp(8f, 15f, fast), run) + Mathf.Sin(_phase * 2f) * Mathf.Lerp(1.1f, 0.7f, move);
            lean = Mathf.Lerp(lean, 10f, _airPose);
            _spine.Rotate(lean, -sway * 1.3f, -twist * 2f);
            _head.Rotate((talking ? Mathf.Sin(Time.time * 7f) * 6f : Mathf.Sin(_phase) * 1.4f * (1f - move)) - lean * 0.6f * move, 0f, twist);

            for (int i = 0; i < _arms.Length; i++)
            {
                float forward = i == 0 ? -stride : stride;
                float gesture = talking && i == 0 ? Mathf.Sin(Time.time * 4.5f) * 10f - 18f : 0f;
                if (_handsInPockets)
                {
                    float inward = i == 0 ? 8f : -8f;
                    _arms[i].Rotate(-8f, _restArm[i] + inward);
                    _forearms[i].Rotate(-34f, inward);
                    continue;
                }
                float swing = Mathf.Lerp(-forward * Mathf.Lerp(24f, Mathf.Lerp(34f, 48f, fast), run) * move + gesture, i == 0 ? 27f : -24f, _airPose);
                float bend = Mathf.Lerp(Mathf.Lerp(6f, 14f + 9f * forward, move), 82f + 12f * forward, run * move);
                float toMouth = i == 1 ? vape : 0f;
                _arms[i].Rotate(Mathf.Lerp(swing, -42f, toMouth), _restArm[i]);
                _elbows[i].Set(Quaternion.Slerp(_elbows[i].Pose(-bend), _forearms[i].Pose(-105f, 28f), toMouth));
            }
        }

        /// <summary>Auf dem Fahrrad: Hüfte auf dem Sattel, Beine treten, Hände am Lenker.</summary>
        public void Radeln(float dt, float speed)
        {
            _phase = Mathf.Repeat(_phase + dt * speed * 1.1f, Mathf.PI * 2f);
            for (int i = 0; i < _thighs.Length; i++)
            {
                float tritt = Mathf.Sin(_phase + i * Mathf.PI);
                _thighs[i].Rotate(-60f - 20f * tritt);
                _shins[i].Rotate(76f + 18f * tritt);
                _feet[i].Rotate(-12f);
                _arms[i].Rotate(-60f, _restArm[i]);
                _elbows[i].Set(_elbows[i].Pose(-14f));
            }
            _hipsBone.localPosition = _hipsRest;
            _hips.Rotate(0f, Mathf.Sin(_phase) * 2f);
            _spine.Rotate(12f);
            _head.Rotate(-8f);
        }

        static float Bump(float x) => Mathf.Pow(Mathf.Max(0f, Mathf.Cos(x)), 4f);
    }
}
