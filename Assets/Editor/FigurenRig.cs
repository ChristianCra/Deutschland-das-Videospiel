using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEngine;

namespace Deutschland.EditorTools
{
    /// <summary>
    /// Thorsten.fbx und HerrVonEierkopf.fbx sind Modelle in T-Haltung ohne Skelett. Beim Import kommen
    /// die Knochen dazu, die FigurenPose zum Laufen braucht.
    /// </summary>
    sealed class FigurenRig : AssetPostprocessor
    {
        public override uint GetVersion() => 3;

        /// <summary>Maße im Modell: Körpergröße 1, Blick nach +Z.</summary>
        sealed class Body
        {
            public float Ankle, Knee, Hip, LegX, LegTop, LegFull, Spine, Shoulder, ShoulderX, ArmX, ArmLow, Elbow, Neck;
            public System.Func<Vector3, bool> IsHead;
        }

        static readonly Dictionary<string, Body> Bodies = new Dictionary<string, Body>
        {
            ["/Thorsten.fbx"] = new Body
            {
                Ankle = .10f, Knee = .26f, Hip = .38f, LegX = .10f, LegTop = .42f, LegFull = .32f, Spine = .47f,
                Shoulder = .65f, ShoulderX = .175f, ArmX = .14f, ArmLow = .53f, Elbow = .30f, Neck = .70f,
                // Der Toasterkopf ist starr, auch der Hebel an der Seite.
                IsHead = p => p.y > .725f || p.y > .70f && Mathf.Abs(p.x) < .19f
            },
            ["/HerrVonEierkopf.fbx"] = new Body
            {
                // Das Jackett reicht bis .32 und schwingt nicht mit den Beinen.
                Ankle = .075f, Knee = .19f, Hip = .35f, LegX = .078f, LegTop = .335f, LegFull = .27f, Spine = .42f,
                Shoulder = .62f, ShoulderX = .17f, ArmX = .15f, ArmLow = .53f, Elbow = .32f, Neck = .66f,
                IsHead = p => p.y > .69f || new Vector2(p.x, p.z).magnitude < .15f * Mathf.Sqrt(Mathf.Max(0f, 1f - Mathf.Pow((p.y - .80f) / .16f, 2f)))
            }
        };

        Body Measures => Bodies.FirstOrDefault(b => assetPath.EndsWith(b.Key)).Value;

        void OnPreprocessModel()
        {
            if (Measures == null) return;
            var importer = (ModelImporter)assetImporter;
            importer.isReadable = true;
            importer.importAnimation = false;
            importer.animationType = ModelImporterAnimationType.None;
        }

        void OnPostprocessModel(GameObject root)
        {
            var m = Measures;
            if (m == null) return;
            var filter = root.GetComponentInChildren<MeshFilter>();
            if (filter == null) return;
            var mesh = filter.sharedMesh;
            var body = filter.gameObject;
            var materials = body.GetComponent<MeshRenderer>().sharedMaterials;

            var bones = new List<Transform>();
            var index = new Dictionary<string, int>();
            void Bone(string name, string parent, float x, float y, float z)
            {
                var bone = new GameObject(name).transform;
                bone.position = root.transform.TransformPoint(new Vector3(x, y, z));
                bone.SetParent(parent == null ? root.transform : bones[index[parent]], true);
                index[name] = bones.Count;
                bones.Add(bone);
            }
            Bone("Hips", null, 0f, m.Hip + .02f, 0f);
            Bone("Spine", "Hips", 0f, m.Spine, 0f);
            Bone("Head", "Spine", 0f, m.Neck, 0f);
            foreach (var (side, s) in new[] { ("Left_", -1f), ("Right_", 1f) })
            {
                Bone(side + "UpperArm", "Spine", s * m.ShoulderX, m.Shoulder, 0f);
                Bone(side + "LowerArm", side + "UpperArm", s * m.Elbow, m.Shoulder, 0f);
                Bone(side + "UpperLeg", "Hips", s * (m.LegX - .01f), m.Hip, 0f);
                Bone(side + "LowerLeg", side + "UpperLeg", s * m.LegX, m.Knee, 0f);
                Bone(side + "Foot", side + "LowerLeg", s * m.LegX, m.Ankle, -.01f);
            }

            var toRoot = root.transform.worldToLocalMatrix * body.transform.localToWorldMatrix;
            mesh.boneWeights = mesh.vertices.Select(v => Weigh(toRoot.MultiplyPoint3x4(v), index, m)).ToArray();
            mesh.bindposes = bones.Select(b => b.worldToLocalMatrix * body.transform.localToWorldMatrix).ToArray();
            Object.DestroyImmediate(body.GetComponent<MeshRenderer>());
            Object.DestroyImmediate(filter);
            var skin = body.AddComponent<SkinnedMeshRenderer>();
            skin.sharedMesh = mesh;
            skin.sharedMaterials = materials;
            skin.bones = bones.ToArray();
            skin.rootBone = bones[0];
            // Der Rahmen zählt ab dem Wurzelknochen. Etwas größer, damit schwingende Glieder nicht verschwinden.
            skin.localBounds = new Bounds(Vector3.up * .1f, new Vector3(1.1f, 1.2f, .8f));
        }

        static BoneWeight Weigh(Vector3 p, Dictionary<string, int> bones, Body m)
        {
            float x = Mathf.Abs(p.x);
            string side = p.x < 0f ? "Left_" : "Right_";
            if (m.IsHead(p)) return Blend(bones["Head"], bones["Head"], 0f);
            float arm = Step(m.ArmX, m.ArmX + .06f, x) * Step(m.ArmLow, m.ArmLow + .06f, p.y);
            if (arm > .5f) return Blend(bones[side + "UpperArm"], bones[side + "LowerArm"], Step(m.Elbow - .03f, m.Elbow + .03f, x), bones["Spine"], 1f - arm);
            if (arm > 0f) return Blend(bones["Spine"], bones[side + "UpperArm"], arm);
            if (p.y > m.LegTop) return Blend(bones["Hips"], bones["Spine"], Step(m.LegTop, m.LegTop + .10f, p.y));
            float leg = Step(m.LegTop, m.LegFull, p.y);
            if (p.y > m.Knee + .05f) return Blend(bones["Hips"], bones[side + "UpperLeg"], leg);
            if (p.y > m.Ankle + .04f) return Blend(bones[side + "UpperLeg"], bones[side + "LowerLeg"], Step(m.Knee + .05f, m.Knee - .05f, p.y));
            return Blend(bones[side + "LowerLeg"], bones[side + "Foot"], Step(m.Ankle + .04f, m.Ankle - .01f, p.y));
        }

        static float Step(float from, float to, float value) => Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(from, to, value));

        static BoneWeight Blend(int a, int b, float amount, int c = 0, float rest = 0f) => new BoneWeight
        {
            boneIndex0 = a, weight0 = (1f - amount) * (1f - rest),
            boneIndex1 = b, weight1 = amount * (1f - rest),
            boneIndex2 = c, weight2 = rest
        };
    }
}
