using System.Collections.Generic;
using UnityEngine;

namespace Deutschland.World
{
    internal static class RoundaboutWalk
    {
        static readonly Vector3 Center = new(24,0,-10);
        internal static float StopDistance(Vector3 node) => Vector3.Distance(node,Center)-14.04f;
        internal static bool CoversCurb(Vector3 p) => (p-Center).sqrMagnitude < 19f*19f ||
            (p.x>=28f && p.x<=31 && p.z<23f && p.z>5f);
        const float HalfRoad = 4f;

        public static void Build(Transform parent,List<Object> assets)
        {
            var bed = new MeshBuilder();
            var slabs = new MeshBuilder();
            var guide = new MeshBuilder();
            var stripes = new MeshBuilder();

            // End each arc exactly at the kerb, flattening the last slabs into the crossing.
            void Arc(float start,float end,int count)
            {
                Vector3 Point(float t,float radius,float height)
                {
                    float cut = Mathf.Asin(HalfRoad/radius);
                    float angle = Mathf.Lerp(start*Mathf.Deg2Rad+cut,end*Mathf.Deg2Rad-cut,t);
                    float flare = Mathf.Clamp01(1f-Mathf.Min(t,1-t)*count/3);
                    float r = radius+flare*.55f;
                    angle += (t<.5f ? 1 : -1)*(Mathf.Asin(HalfRoad/r)-cut);
                    return Center + new Vector3(r*Mathf.Cos(angle),height,r*Mathf.Sin(angle));
                }
                for(int i=0;i<count;i++)
                {
                    float a=(float)i/count,b=(float)(i+1)/count;
                    void Band(MeshBuilder mesh,float inner,float outer,float y,float inset)
                    {
                        float l=a+inset/count,r=b-inset/count;
                        mesh.Quad(Point(l,inner,y),Point(l,outer,y),Point(r,outer,y),Point(r,inner,y));
                    }
                    Band(bed,14.48f,16.86f,.055f,0);
                    Band(slabs,14.52f,16.82f,.066f,.011f);
                    Band(guide,15.56f,15.78f,.075f,0);
                }
            }
            Arc(0,90,21);
            Arc(90,180,21);
            Arc(180,360,51);

            foreach(var dir in new[]{Vector3.right,Vector3.forward,Vector3.left})
            {
                var across=Vector3.Cross(Vector3.up,dir);
                float yaw=Quaternion.LookRotation(dir).eulerAngles.y;
                for(int i=0;i<8;i++)
                    LowPoly.Box(stripes,Center+dir*15.72f+across*(i-3.5f)+Vector3.up*.045f,
                        new Vector3(.5f,.008f,2.38f),yaw);
                foreach(int side in new[]{-1,1})
                {
                    // Paved landings tie the circular path into the straight street pavements.
                    var p=Center+dir*16.02f+side*across*5.25f;
                    LowPoly.Box(bed,p+Vector3.up*.041f,new Vector3(2.5f,.005f,3.98f),yaw);
                    for(int i=-2;i<=2;i++)
                        LowPoly.Box(slabs,p+dir*(i*.795f)+Vector3.up*.047f,new Vector3(2.48f,.004f,.78f),yaw);
                    LowPoly.Box(guide,Center+dir*15.72f+side*across*4.18f+Vector3.up*.079f,
                        new Vector3(.35f,.004f,2.33f),yaw);
                }
            }
            // The southern pavements are offset by the parking lanes.
            foreach(int side in new[]{-1,1})
            {
                var p=Center+Vector3.right*(side*15.35f)+Vector3.back*7.96f;
                LowPoly.Box(bed,p+Vector3.up*.041f,new Vector3(4.05f,.005f,3.04f));
                for(int i=-2;i<=2;i++)
                    LowPoly.Box(slabs,p+Vector3.right*(i*.81f)+Vector3.up*.047f,new Vector3(.795f,.004f,3.02f));
            }

            // Continue the station paving along the east side of Hafenstraße to the lift.
            LowPoly.Box(bed,new Vector3(29.25f,.024f,14.4f),new Vector3(2.5f,.007f,16.8f));
            for(int i=0;i<21;i++)
                LowPoly.Box(slabs,new Vector3(29.25f,.032f,6.4f+i*.8f),new Vector3(2.48f,.006f,.785f));
            LowPoly.Box(guide,new Vector3(28.55f,.08f,6.17f),new Vector3(.23f,.008f,1.08f));
            LowPoly.Box(guide,new Vector3(28.79f,.081f,6.6f),new Vector3(.66f,.008f,.23f));

            void Emit(MeshBuilder builder,string name,Material material)
            {
                var mesh=builder.ToMesh(name);
                assets.Add(mesh);
                var part=new GameObject(name,typeof(MeshFilter),typeof(MeshRenderer));
                part.transform.SetParent(parent,false);
                part.GetComponent<MeshFilter>().sharedMesh=mesh;
                part.GetComponent<MeshRenderer>().sharedMaterial=material;
            }
            Emit(bed,"Kreisel · Fugen",WorldMaterials.Get(new Color32(57,71,86,255)));
            Emit(slabs,"Kreisel · Gehwegplatten",WorldMaterials.Get(AlmaniStation.PavingColor));
            Emit(guide,"Kreisel · Leitstreifen",WorldMaterials.Get(AlmaniStation.GuideColor));
            Emit(stripes,"Kreisel · Fußgängerüberwege",WorldMaterials.Get(new Color32(255,255,248,255)));
        }
    }
}
