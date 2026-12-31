using System.Collections.Generic;
using UnityEngine;

namespace Deutschland.World
{
    internal sealed class HarborGantry
    {
        const int Yellow=0xFFCA0C, Ochre=0xD99308, Steel=0x525E67, Dark=0x232E38,
            White=0xFFF9E6, Glass=0x26516C, Red=0xC74224;
        readonly Dictionary<int,List<CombineInstance>> parts=new();
        Transform root;

        void Part(int color,Vector3 position,Vector3 size,Quaternion rotation,bool wheel=false)
        {
            if(!parts.TryGetValue(color,out var batch)) parts[color]=batch=new List<CombineInstance>();
            batch.Add(new CombineInstance { mesh=wheel ? WorldMaterials.SphereMesh : WorldMaterials.CubeMesh,
                transform=Matrix4x4.TRS(position,rotation,size) });
        }

        void Box(int color,float x,float y,float z,float w,float h,float d,bool solid=false)
        {
            var p=new Vector3(x,y,z);
            var size=new Vector3(w,h,d);
            Part(color,p,size,Quaternion.identity);
            if(!solid) return;
            var col=root.gameObject.AddComponent<BoxCollider>();
            col.center=p;
            col.size=size;
        }

        void Beam(int color,Vector3 a,Vector3 b,float width)
        {
            Part(color,(a+b)*.5f,new Vector3(width,width,(b-a).magnitude),
                Quaternion.FromToRotation(Vector3.forward,b-a));
        }

        public void Build(Transform parent,List<Object> assets,float centerX,int number,float trolley)
        {
            root=new GameObject("Portalkran R"+number).transform;
            root.SetParent(parent,false);
            root.position=new Vector3(centerX,0,40);
            foreach(int side in new[]{-1,1})
            {
                float x=side*4;
                // Parallel bridge girders with a cantilever above the quay.
                Box(Yellow,x,14.4f,1,1,1.35f,34);
                Box(Ochre,x,13.71f,1,1.1f,.12f,34);
                Box(Steel,x,15.1f,1,.18f,.12f,34);
                Box(Yellow,x+side*.84f,14.98f,1,.87f,.14f,34);
                for(int j=-15;j<=18;j+=2) Box(Steel,x+side*1.22f,15.52f,j,.05f,1.02f,.05f);
                for(int j=0;j<2;j++) Box(Yellow,x+side*1.22f,15.55f+j*.45f,1,.066f,.07f,34);

                float z=side*12.7f;
                Box(Yellow,0,14.38f,side<0?-15.65f:17.65f,8,1.22f,.7f);
                Box(Yellow,0,3.37f,z,8,.68f,.6f);
                Box(Ochre,0,3.02f,z,8,.09f,.64f);
                foreach(int leg in new[]{-1,1})
                {
                    float lx=leg*4;
                    Box(Yellow,lx,7.53f,z,.92f,12.68f,1.15f,true);
                    Box(Ochre,lx,1.66f,z,1.21f,.54f,1.42f);
                    Box(Yellow,lx,.97f,z,3.02f,.64f,1.34f,true);
                    Box(Dark,lx,.4f,z,2.52f,.74f,.91f,true);
                    for(int i=-1;i<=1;i++)
                    {
                        Part(Dark,new Vector3(lx+i*.89f,.45f,z),new Vector3(.86f,.86f,1.14f),Quaternion.identity,true);
                        Box(Steel,lx+i*.89f,.45f,z+side*.59f,.32f,.32f,.09f);
                    }
                    for(int i=-3;i<=3;i++)
                        Part(Dark,new Vector3(lx+i*.39f,.99f,z+side*.678f),new Vector3(.17f,.52f,.04f),Quaternion.Euler(0,0,-28));
                    Beam(Yellow,new(lx,10.65f,z),new(lx,13.89f,z-side*3.1f),.34f);
                    Beam(Yellow,new(lx,11.3f,z),new(lx-leg*2.35f,14.03f,z),.34f);
                    Box(Steel,lx,13.45f,z,1.26f,.26f,1.5f);
                }
            }

            // Maintenance stair with alternating flights and landings.
            for(int i=0;i<5;i++)
            {
                int sign=i%2==0?1:-1;
                float x=-5.15f,y=i*3;
                for(int j=0;j<12;j++)
                    Box(Steel,x,y+(j+1)*.25f,-12.7f+sign*(j-5.5f)*.265f,1,.095f,.29f);
                Box(Yellow,x,y+3,-12.7f+sign*2,1.22f,.16f,.92f);
                foreach(float rail in new[]{x-.5f,x+.5f})
                {
                    Beam(Steel,new(rail,y+1,-12.7f-sign*1.6f),new(rail,y+4,-12.7f+sign*1.6f),.067f);
                    for(int j=0;j<=4;j++) Box(Yellow,rail,y+.55f+j*.75f,-12.7f+sign*(j-2)*.8f,.056f,1.1f,.056f);
                }
            }
            Box(Steel,-5.15f,.32f,-12.7f,1.03f,.62f,4.8f,true);
            Box(Yellow,0,15.65f,trolley,9.95f,.95f,5.75f);
            Box(Yellow,.85f,17.13f,trolley,6.12f,2.4f,4.9f);
            Box(Ochre,.85f,18.42f,trolley,6.32f,.18f,5.08f);
            for(int i=0;i<12;i++) Box(Ochre,-1.92f+i*.49f,17.19f,trolley-2.46f,.04f,2.15f,.04f);
            Box(Yellow,-3.22f,13.17f,trolley,1.94f,3.66f,2.82f);
            Box(Glass,-3.22f,13.13f,trolley,2,2.08f,2.88f);
            foreach(int side in new[]{-1,1})
            {
                Box(Yellow,-3.22f+side*.94f,13.13f,trolley,.11f,2.16f,2.94f);
                Box(Yellow,-3.22f,13.13f,trolley+side*1.4f,2.06f,2.16f,.1f);
                Box(Glass,-3.22f,13.13f,trolley+side*1.46f,1.76f,1.88f,.05f);
                Box(White,0,15.64f,trolley+side*2.9f,4.6f,.87f,.08f);
                var sign=new GameObject("Traglast").transform;
                sign.SetParent(root,false);
                sign.localPosition=new Vector3(0,15.64f,trolley+side*2.96f);
                sign.localRotation=Quaternion.Euler(0,side>0?180:0,0);
                var label=sign.gameObject.AddComponent<TextMesh>();
                label.text="R"+number+"   HAFEN   35 t";
                label.color=new Color32(27,44,55,255);
                label.fontStyle=FontStyle.Bold;
                label.fontSize=80;
                label.characterSize=.073f;
                label.anchor=TextAnchor.MiddleCenter;
                sign.gameObject.AddComponent<WorldSign>().boardSize=new Vector2(4.6f,.87f);
            }
            float hook=number==1?5.4f:8.2f;
            Box(Dark,0,14.67f,trolley,4.45f,1.48f,2.87f);
            Box(Red,0,hook,trolley,5.8f,.45f,2.36f);
            foreach(int side in new[]{-1,1})
            {
                Box(Yellow,side*2.78f,hook,trolley,.38f,.63f,2.55f);
                foreach(int edge in new[]{-1,1})
                {
                    Beam(Dark,new(side*2,14,trolley+edge*1.2f),new(side*2.48f,hook,trolley+edge*.91f),.074f);
                    Box(Dark,side*2.65f,hook-.36f,trolley+edge*.94f,.33f,.34f,.33f);
                }
            }
            foreach(var pair in parts)
            {
                var mesh=new Mesh {name="Portalkran R"+number,indexFormat=UnityEngine.Rendering.IndexFormat.UInt32};
                mesh.CombineMeshes(pair.Value.ToArray());
                assets.Add(mesh);
                var obj=new GameObject(mesh.name,typeof(MeshFilter),typeof(MeshRenderer));
                obj.transform.SetParent(root,false);
                obj.GetComponent<MeshFilter>().sharedMesh=mesh;
                int c=pair.Key;
                obj.GetComponent<MeshRenderer>().sharedMaterial=WorldMaterials.Get(new Color32((byte)(c>>16),(byte)(c>>8),(byte)c,255));
            }
        }
    }
}
