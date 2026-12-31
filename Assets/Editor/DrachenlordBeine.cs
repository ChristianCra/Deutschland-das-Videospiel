using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEngine;

namespace Deutschland.EditorTools
{
    /// <summary>
    /// Drachenlord.fbx hat keine Beinknochen. Beim Import kommen Oberschenkel, Unterschenkel und Füße dazu,
    /// damit FigurenPose ihn laufen lassen kann. So bleibt das FBX unverändert und das Repo klein.
    /// </summary>
    sealed class DrachenlordBeine : AssetPostprocessor
    {
        // Höhen in Metern bei 1,85 m Körpergröße.
        const float Hoehe = 1.85f, Huefte = .80f, Knie = .43f, Knoechel = .12f;

        public override uint GetVersion() => 2;

        void OnPostprocessModel(GameObject root)
        {
            if (!assetPath.EndsWith("/Drachenlord.fbx")) return;
            var skin = root.GetComponentInChildren<SkinnedMeshRenderer>();
            var hips = skin == null ? null : skin.bones.FirstOrDefault(b => b.name == "Hips");
            if (hips == null || skin.bones.Any(b => b.name == "Left_UpperLeg")) return;

            var mesh = skin.sharedMesh;
            var bones = skin.bones.ToList();
            int oldCount = bones.Count;
            var toRoot = root.transform.worldToLocalMatrix * bones[0].localToWorldMatrix * mesh.bindposes[0];
            // Das FBX steht quer: links/rechts kommt von den Schultern.
            Vector3 Local(string name) => root.transform.InverseTransformPoint(bones.First(b => b.name == name).position);
            var links = (Local("Left_UpperArm") - Local("Right_UpperArm")).normalized;
            var facing = Quaternion.LookRotation(Vector3.Cross(links, Vector3.up), Vector3.up);
            var points = mesh.vertices.Select(v => Quaternion.Inverse(facing) * toRoot.MultiplyPoint3x4(v)).ToArray();
            float unit = points.Max(p => p.y) / Hoehe;

            int Bone(Transform parent, string name, float x, float y, float z)
            {
                var bone = new GameObject(name).transform;
                bone.position = root.transform.TransformPoint(facing * new Vector3(x, y, z) * unit);
                bone.SetParent(parent, true);
                bones.Add(bone);
                return bones.Count - 1;
            }
            var leg = new int[2, 3];
            for (int s = 0; s < 2; s++)
            {
                string side = s == 0 ? "Left_" : "Right_";
                float x = s == 0 ? 1f : -1f;
                leg[s, 0] = Bone(hips, side + "UpperLeg", x * .15f, Huefte, 0f);
                leg[s, 1] = Bone(bones[leg[s, 0]], side + "LowerLeg", x * .18f, Knie, .02f);
                leg[s, 2] = Bone(bones[leg[s, 1]], side + "Foot", x * .20f, Knoechel, -.02f);
            }

            var weights = mesh.boneWeights;
            for (int i = 0; i < weights.Length; i++)
            {
                Vector3 p = points[i] / unit;
                float amount = Blend(Huefte + .04f, Huefte - .18f, p.y);
                bool hand = Mathf.Abs(p.x) > .42f && p.y > .6f;
                if (amount <= 0f || hand) continue;
                var old = weights[i];
                var w = new Dictionary<int, float>();
                void Add(int bone, float value) => w[bone] = (w.TryGetValue(bone, out float v) ? v : 0f) + value;
                Add(old.boneIndex0, old.weight0 * (1f - amount));
                Add(old.boneIndex1, old.weight1 * (1f - amount));
                Add(old.boneIndex2, old.weight2 * (1f - amount));
                Add(old.boneIndex3, old.weight3 * (1f - amount));
                float left = Blend(-.05f, .05f, p.x), shin = Blend(Knie + .08f, Knie - .08f, p.y), foot = Blend(Knoechel + .05f, Knoechel - .03f, p.y);
                for (int s = 0; s < 2; s++)
                {
                    float part = amount * (s == 0 ? left : 1f - left);
                    Add(leg[s, 0], part * (1f - shin));
                    Add(leg[s, 1], part * shin * (1f - foot));
                    Add(leg[s, 2], part * shin * foot);
                }
                var top = w.OrderByDescending(e => e.Value).Take(4).ToArray();
                float sum = top.Sum(e => e.Value);
                KeyValuePair<int, float> Get(int k) => k < top.Length ? top[k] : default;
                weights[i] = new BoneWeight
                {
                    boneIndex0 = Get(0).Key, weight0 = Get(0).Value / sum,
                    boneIndex1 = Get(1).Key, weight1 = Get(1).Value / sum,
                    boneIndex2 = Get(2).Key, weight2 = Get(2).Value / sum,
                    boneIndex3 = Get(3).Key, weight3 = Get(3).Value / sum
                };
            }
            mesh.boneWeights = weights;
            mesh.bindposes = mesh.bindposes.Concat(bones.Skip(oldCount)
                .Select(b => b.worldToLocalMatrix * root.transform.localToWorldMatrix * toRoot)).ToArray();
            skin.bones = bones.ToArray();
        }

        static float Blend(float from, float to, float value) => Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(from, to, value));
    }
}
