using System.Collections.Generic;
using UnityEngine;

namespace Deutschland.World
{
    // Local +Z follows the tracks north. The stair starts at the end of the footpath from the roundabout.
    internal sealed class AlmaniStation
    {
        const int Ink=0x172034, Blue=0x1151AA, White=0xFFF9E6, Gold=0xFFBB16,
            Steel=0x8797A4, Slate=0x394756, Paving=0xB6B6AA, Glass=0x193449,
            Mint=0x67EECF, Red=0xFF3454, Black=0x10121D, Violet=0x9256FF;
        internal static Color PavingColor => ColorOf(Paving);
        internal static Color GuideColor => ColorOf(Gold);
        const float H=4.5f;
        readonly Dictionary<Material,List<CombineInstance>> batches = new();
        Transform root;
        Vector3 origin;
        Quaternion rotation = Quaternion.identity;

        static Color ColorOf(int rgb) => new Color32((byte)(rgb>>16),(byte)(rgb>>8),(byte)rgb,255);
        Vector3 At(float x,float y,float z) => origin + rotation * new Vector3(x,y,z);

        void Shape(int color,Vector3 p,Vector3 size,Quaternion q,bool round=false)
        {
            Color c=ColorOf(color);
            var mat=color==Mint || color==Red || color==Violet ? WorldMaterials.Glow(c,c,true) : WorldMaterials.Get(c);
            if (!batches.TryGetValue(mat,out var parts)) batches[mat]=parts=new List<CombineInstance>();
            parts.Add(new CombineInstance { mesh=round ? WorldMaterials.SphereMesh : WorldMaterials.CubeMesh,
                transform=Matrix4x4.TRS(p,q,size) });
        }

        void Box(int c,float x,float y,float z,float w,float h,float d,bool solid=false)
        {
            Shape(c,At(x,y,z),new Vector3(w,h,d),rotation);
            if (solid) Barrier(x,y,z,w,h,d);
        }

        void Barrier(float x,float y,float z,float w,float h,float d,float pitch=0)
        {
            var obj=new GameObject("Kollision").transform;
            obj.SetParent(root,false);
            obj.localPosition=At(x,y,z);
            obj.localRotation=rotation*Quaternion.Euler(pitch,0,0);
            obj.gameObject.AddComponent<BoxCollider>().size=new Vector3(w,h,d);
        }

        void Oval(int c,float x,float y,float z,float w,float h,float d,float roll=0) =>
            Shape(c,At(x,y,z),new Vector3(w,h,d),rotation*Quaternion.Euler(0,0,roll),true);

        void Line(int c,Vector3 a,Vector3 b,float width,bool soft=false)
        {
            var delta=b-a;
            Shape(c,origin+rotation*((a+b)/2),new Vector3(width,width,delta.magnitude+(soft?width*.66f:0)),
                rotation*Quaternion.FromToRotation(Vector3.forward,delta),soft);
        }

        void Label(string value,float x,float y,float z,float height,int c=White,float yaw=0)
        {
            var t=new GameObject(value).transform;
            t.SetParent(root,false);
            t.localPosition=At(x,y,z);
            t.localRotation=rotation*Quaternion.Euler(0,yaw,0);
            var label=t.gameObject.AddComponent<TextMesh>();
            label.anchor=TextAnchor.MiddleCenter;
            label.alignment=TextAlignment.Center;
            label.fontSize=80;
            label.fontStyle=FontStyle.Bold;
            label.characterSize=height/6;
            label.color=ColorOf(c);
            label.text=value;
            var renderer=t.GetComponent<MeshRenderer>();
            renderer.sharedMaterial=Deutschland.Vehicles.Modell.Fahrzeugmodelle.SchriftMaterial(label.font);
            renderer.shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.Off;
        }

        internal void Build(Transform parent,List<Object> meshes)
        {
            root=new GameObject("U Kreisverkehr · Die Almani Show").transform;
            root.SetParent(parent,false);
            root.SetPositionAndRotation(new Vector3(Opening.center.x,0,Opening.yMin),Quaternion.identity);
            Entrance();
            Lift();
            origin=Vector3.down*Depth;
            Tunnel();
            Platform();
            Studio();
            var entry=new GameObject("Treppenlicht").transform;
            entry.SetParent(root,false);
            entry.localPosition=new Vector3(0,-1.9f,10);
            var light=entry.gameObject.AddComponent<Light>();
            light.type=LightType.Point;
            light.range=14;
            light.intensity=1.35f;
            light.color=new Color(1f,.93f,.84f);
            var fixture=new GameObject("Bahnsteiglicht").transform;
            fixture.SetParent(root,false);
            fixture.localPosition=new Vector3(0,-2.25f,17);
            var lamp=fixture.gameObject.AddComponent<Light>();
            lamp.type=LightType.Point;
            lamp.range=13;
            lamp.intensity=1.15f;
            foreach(var pair in batches)
            {
                var mesh=new Mesh { name="U Kreisverkehr", indexFormat=UnityEngine.Rendering.IndexFormat.UInt32 };
                mesh.CombineMeshes(pair.Value.ToArray());
                meshes.Add(mesh);
                var part=new GameObject(pair.Key.name).transform;
                part.SetParent(root,false);
                part.gameObject.AddComponent<MeshFilter>().sharedMesh=mesh;
                part.gameObject.AddComponent<MeshRenderer>().sharedMaterial=pair.Key;
            }
        }

        internal static readonly Rect Opening = new Rect(32.9f,8.5f,3.2f,10f);
        const float Depth = 10f; // Local track coordinates use the viaduct datum, street level is +10.
        internal static void OpenGround(Transform world)
        {
            // The starter district has a decorative slab above the map-wide collision box.
            foreach(string path in new[]{"Karte/Boden Umland","Boden Prototyp"})
            {
                var slab=world.Find(path);
                var renderer=slab.GetComponent<MeshRenderer>();
                var bounds=renderer.bounds;
                var collider=slab.GetComponent<BoxCollider>();
                bool visible=renderer.enabled;
                renderer.enabled=false;
                if(collider) collider.enabled=false;
                void Strip(float left,float right,float bottom,float top)
                {
                    var part=new GameObject("Boden am U-Bahnhof").transform;
                    part.SetParent(world,false);
                    part.position=new Vector3((left+right)/2,bounds.center.y,(bottom+top)/2);
                    part.localScale=new Vector3(right-left,bounds.size.y,top-bottom);
                    if(collider) part.gameObject.AddComponent<BoxCollider>();
                    if(!visible) return;
                    part.gameObject.AddComponent<MeshFilter>().sharedMesh=slab.GetComponent<MeshFilter>().sharedMesh;
                    part.gameObject.AddComponent<MeshRenderer>().sharedMaterial=renderer.sharedMaterial;
                }
                Strip(bounds.min.x,Opening.xMin,bounds.min.z,bounds.max.z);
                Strip(Opening.xMax,bounds.max.x,bounds.min.z,bounds.max.z);
                Strip(Opening.xMin,Opening.xMax,bounds.min.z,Opening.yMin);
                Strip(Opening.xMin,Opening.xMax,Opening.yMax,bounds.max.z);
            }
        }

        void Entrance()
        {
            Box(Paving, .9f,.03f,-1.9f,1.8f,.06f,3.8f,true);
            Box(Slate,-2.8f,.03f,-1.9f,5.6f,.06f,3.8f,true);
            for(int i=0;i<7;i++) Box(Paving,-.4f-i*.8f,.065f,-1.9f,.785f,.025f,3.7f);
            Box(Gold,-2.8f,.081f,-1.9f,5.55f,.01f,.23f);
            Box(Gold,0,.085f,-.95f,.23f,.016f,1.9f);
            Box(Slate,-4,1.65f,-.25f,.13f,3.3f,.13f,true);
            Box(Blue,-4,3,-.25f,.23f,1.35f,1.35f);
            Label("U",-3.87f,3,-.25f,1,White,-90);
            Label("U",-4.13f,3,-.25f,1,White,90);
            Label("U",-4,3,-.94f,1);
            // Sloped collision keeps both directions smooth between the visible step edges.
            Barrier(0,-2.81f,4.96f,3.2f,.2f,11.45f,28.811f);
            for(int i=0;i<32;i++)
            {
                float y=-i*5.5f/32,z=(i+.5f)*10/32;
                Box(Paving,0,y-.16f,z,3.2f,.32f,10f/32);
                Box(i%4==0?Gold:White,0,y+.004f,z+.127f,3.2f,.01f,.05f);
            }
            foreach(int s in new[]{-1,1})
            {
                float x=s*1.7f;
                Box(Steel,x,-2.8f,5,.21f,6,10,true);
                Box(Blue,x,.12f,5,.29f,.26f,10);
                Box(Slate,x,.92f,5,.09f,.09f,10);
                Barrier(x,.6f,5,.15f,1.2f,10);
                Line(Gold,new(s*1.49f,1,0),new(s*1.49f,-4.5f,10),.09f);
                for(int i=0;i<=10;i++)
                {
                    Box(Slate,x,.56f,i,.07f,.97f,.07f);
                    Box(Slate,s*1.56f,1-i*.55f,i,.22f,.065f,.065f);
                    Box(Blue,s*1.58f,-.55f*i-.21f,i,.04f,.16f,1);
                }
                Box(Slate,x,1.6f,0,.14f,3.2f,.14f);
            }
            Box(Blue,0,.56f,10.08f,3.6f,1.12f,.16f,true);
            Box(Slate,0,-3.15f,-.1f,3.3f,6.2f,.2f);
            Box(Blue,0,3.06f,0,3.6f,.7f,.17f);
            Label("U   Kreisverkehr",0,3.06f,-.1f,.35f);
            Label("Ausgang",0,3.06f,.1f,.35f,White,180);
        }

        void Lift()
        {
            // Both landings share a shaft. Only the approaches and closed doors are accessible.
            origin=new Vector3(-2.1f,0,13.4f);
            rotation=Quaternion.Euler(0,90,0);
            Box(Slate,0,.026f,-2.62f,3.8f,.052f,3.24f,true);
            for(int i=0;i<5;i++)
                Box(Paving,0,.057f,-1.34f-i*.64f,3.76f,.018f,.62f);
            Box(Gold,0,.072f,-3.48f,.23f,.016f,1.47f);
            Box(Slate,0,1.61f,0,2.38f,3.22f,2.38f,true);
            Box(Blue,0,3.18f,0,2.6f,.2f,2.6f);
            Box(Steel,0,3.34f,0,2.4f,.12f,2.4f);
            foreach(int s in new[]{-1,1})
            {
                Box(Glass,1.2f*s,1.7f,0,.04f,2.6f,2.1f);
                Box(Blue,1.23f*s,2.48f,0,.04f,.6f,2.12f);
                Label("U   Aufzug",1.26f*s,2.48f,0,.265f,White,-90*s);
                for(int i=-1;i<=1;i++) Box(Steel,1.24f*s,1.3f,i*.96f,.06f,1.9f,.06f);
            }
            Landing();
            origin.y=H-Depth;
            rotation=Quaternion.Euler(0,180,0);
            Box(Slate,0,2.22f,0,2.38f,4.44f,2.38f,true);
            Landing();
            rotation=Quaternion.identity;
            origin=Vector3.zero;
        }

        void Landing()
        {
            Box(Ink,0,1.29f,-1.21f,2.1f,2.58f,.06f);
            foreach(int s in new[]{-1,1})
            {
                Box(Steel,s*.443f,1.24f,-1.25f,.866f,2.44f,.055f);
                Box(White,s*.928f,1.24f,-1.26f,.046f,2.48f,.06f);
            }
            Box(Ink,1.077f,1.29f,-1.23f,.16f,.45f,.1f);
            Oval(Red,1.077f,1.36f,-1.29f,.08f,.08f,.023f);
            Box(Blue,0,2.82f,-1.22f,2.36f,.51f,.08f);
            Label("U   Aufzug",0,2.82f,-1.28f,.29f);
            Box(Ink,0,1.68f,-1.3f,1.73f,1.07f,.035f);
            Box(Gold,0,1.68f,-1.33f,1.67f,1.01f,.03f);
            Box(0xB12124,0,2.024f,-1.353f,1.67f,.316f,.014f);
            Label("AUSSER BETRIEB",0,2.024f,-1.37f,.127f);
            Label("Bauarbeiten vorraussichtlich\nbis ende des Jahrhunderts\n(Mauersegler brüten\nim Aufzugschacht)",0,1.525f,-1.36f,.088f,Black);
            // Interlocking red-white barriers with weighted feet and warning beacons.
            foreach(int s in new[]{-1,1})
            {
                foreach(float z in new[]{-2.67f,1.42f})
                {
                    Box(Black,s*1.41f,.125f,z,.41f,.19f,.43f);
                    Box(White,s*1.41f,.63f,z,.09f,1.15f,.09f);
                    Oval(Gold,s*1.41f,1.28f,z,.195f,.245f,.195f);
                }
                Barrier(s*1.41f,.58f,-.625f,.12f,1.16f,4.09f);
            }
            foreach(float y in new[]{.41f,.98f})
            {
                for(int i=0;i<11;i++)
                    Box(i%2==0?0xCE2829:White,(i-5)*.256f,y,-2.67f,.256f,.205f,.09f);
                foreach(int s in new[]{-1,1})
                    for(int i=0;i<15;i++)
                        Box(i%2==0?0xCE2829:White,s*1.41f,y,-2.53f+i*.272f,.09f,.205f,.272f);
                Box(White,0,y,1.42f,2.82f,.205f,.09f);
            }
            Barrier(0,.58f,-2.67f,2.82f,1.16f,.12f);
            Barrier(0,.58f,1.42f,2.82f,1.16f,.12f);
        }

        void Tunnel()
        {
            Box(Slate,0,9.24f,23,16,.47f,26);
            Box(Steel,0,6.65f,27.15f,8.85f,4.6f,.25f,true);
            foreach(int s in new[]{-1,1})
            {
                float x=s*6.15f;
                Box(Slate,s*7.99f,6.15f,11,.2f,5.9f,50);
                Box(Slate,x,9.24f,11,3.6f,.47f,50);
                Box(Steel,s*3,6.65f,9.9f,2.8f,4.6f,.2f,true);
                Box(Slate,s*3,6.2f,1,2.79f,5.6f,17.8f);
                for(int i=0;i<18;i++)
                {
                    Box(i%2==0?Paving:White,s*7.86f,6.21f,10.5f+i,.09f,4.97f,.98f);
                    Box(Blue,s*7.79f,6.18f,10.5f+i,.08f,.75f,1);
                }
                foreach(int dir in new[]{-1,1})
                {
                    float end=dir<0?-7:29;
                    Box(Black,x,5.63f,end+dir*6.9f,3.65f,6.86f,.22f);
                    Shape(Ink,At(x,2.82f,end+dir*3.5f),new Vector3(3.55f,.5f,7.04f),Quaternion.Euler(dir*5.71f,0,0));
                    Box(Ink,s*4.39f,6.2f,end+dir*3.5f,.14f,5.7f,7);
                    foreach(float rail in new[]{x-.72f,x+.72f}) Shape(Steel,At(rail,3.25f,end+dir*3.5f),new Vector3(.12f,.18f,7.04f),Quaternion.Euler(dir*5.71f,0,0));
                    Box(Red,x+1.43f,5.3f,end+dir*2,.128f,.13f,.1f);
                }
            }
        }

        void Platform()
        {
            Box(Slate,0,H-.34f,18.5f,8.8f,.68f,17,true);
            Box(Paving,0,H-.04f,18.5f,8.82f,.09f,17);
            for(int i=10;i<27;i++) Box(Steel,0,H+.007f,i,8.8f,.005f,.017f);
            foreach(int s in new[]{-1,1})
            {
                float x=s*6.15f;
                Box(Slate,x,3.14f,11,3.55f,.5f,36,true);
                for(int i=-6;i<29;i++) Box(Ink,x,3.46f,i,2.55f,.14f,.29f);
                foreach(float rail in new[]{x-.72f,x+.72f}) Box(Steel,rail,3.6f,11,.12f,.18f,36);
                for(int i=-5;i<29;i+=8)
                {
                    Box(Steel,x,1.45f,i,1.05f,2.9f,1.1f,true);
                    Box(Slate,x,2.72f,i,3.5f,.45f,1.25f);
                }
                Box(White,s*4.25f,H+.01f,18,.28f,.02f,18);
                Box(Gold,s*3.86f,H+.014f,18,.22f,.02f,18);
                for(int i=0;i<72;i++) Box(Ink,s*3.86f,H+.026f,9.12f+.25f*i,.18f,.008f,.025f);
                Box(Blue,s*3.03f,H+.54f,9.04f,2.74f,1.08f,.1f,true);
                Box(Steel,s*4.32f,H+ .56f,18,.065f,.08f,18);
                Box(Steel,s*4.32f,H+1,18,.065f,.08f,18);
                Barrier(s*4.32f,H+.55f,18,.09f,1.1f,18);
                for(int i=9;i<=27;i+=2) Box(Slate,s*4.32f,H+.5f,i,.07f,1,.07f);
                for(int i=12;i<=26;i+=7)
                {
                    Box(Blue,s*3.25f,4.46f,i,.22f,8.92f,.26f,true);
                    Box(Gold,s*3.25f,5.65f,i,.24f,.24f,.28f);
                    Box(Slate,s*3.25f,8.81f,i,2.15f,.23f,.35f);
                }
                Box(Ink,s*1.24f,7.88f,11.13f,2.38f,.96f,.15f);
                Box(Gold,s*1.24f,7.44f,11.04f,2.38f,.065f,.04f);
                Label(s<0?"Gleis  9 3/4":"Gleis  NaN",s*1.24f,7.91f,11.03f,.293f);
                Box(Steel,s*1.24f,8.58f,11.13f,.06f,.55f,.06f);
                Box(Mint,s*2.1f,8.85f,18,.12f,.05f,16);
            }
            Box(Blue,0,H+.55f,26.95f,8.8f,1.1f,.1f,true);
            Box(Ink,0,9.12f,18.5f,9.4f,.42f,17,true);
            Box(Gold,0,8.86f,10.02f,9.44f,.14f,.06f);
            Box(Blue,0,7.88f,26.8f,7,1.12f,.16f);
            Label("U   Kreisverkehr",0,7.88f,26.69f,.54f);
            Train();
        }

        void Train()
        {
            const float x=-6.15f;
            for(int i=0;i<2;i++)
            {
                float z=1.5f+i*16.5f;
                Box(Ink,x,4.05f,z,2.44f,.72f,16);
                Box(Gold,x,5.77f,z,2.92f,2.98f,16.3f,true);
                Box(Slate,x,7.31f,z,2.74f,.17f,16);
                Box(Glass,x,6.02f,z-8.17f,2.62f,1.55f,.06f);
                Box(Ink,x,6.89f,z-8.18f,2.5f,.37f,.06f);
                Label("U  Kreisverkehr",x,6.89f,z-8.22f,.22f,Gold);
                foreach(int s in new[]{-1,1})
                {
                    Box(White,x+s,4.87f,z-8.18f,.36f,.18f,.08f);
                    float side=x+s*1.47f;
                    for(int j=-1;j<=1;j++)
                    {
                        float door=z+j*5.25f;
                        Box(Ink,side,5.68f,door,.045f,2.45f,1.84f);
                        foreach(int k in new[]{-1,1})
                        {
                            Box(Gold,side+s*.03f,5.68f,door+k*.445f,.04f,2.37f,.85f);
                            Box(Glass,side+s*.06f,6.14f,door+k*.445f,.04f,1.12f,.66f);
                            Box(Glass,side,6.14f,door+k*1.82f,.06f,1.24f,1.42f);
                            Box(Steel,side+s*.04f,6.55f,door+k*1.82f,.025f,.03f,1.39f);
                        }
                    }
                }
            }
        }

        void Studio()
        {
            origin=new Vector3(0,H-Depth,19);
            Barrier(0,.66f,.32f,3.8f,1.32f,2.4f);
            Box(Steel,0,.79f,0,3.55f,.09f,1.04f);
            Box(Black,0,.84f,0,3.52f,.025f,1.02f);
            foreach(int s in new[]{-1,1})
            {
                foreach(float z in new[]{-.4f,.4f}) Box(Slate,s*1.6f,.39f,z,.07f,.78f,.07f);
                float x=s*.53f;
                Box(Slate,x,.875f,0,.43f,.04f,.28f);
                Box(Steel,x,1,0,.065f,.28f,.06f);
                Box(Black,x,1.26f,0,1.01f,.56f,.085f);
                Box(Glass,x,1.26f,.046f,.95f,.5f,.014f);
                for(int i=0;i<6;i++) Box(i%2==0?Violet:Mint,x+.09f*(i%3),1.43f-i*.065f,.057f,.48f,.03f,.008f);
                Box(Black,x,.875f,.34f,.78f,.04f,.21f);
                for(int i=0;i<12;i++) Box(i%2==0?Mint:Violet,x-.33f+i*.06f,.9f,.34f,.045f,.01f,.15f);
                Line(Ink,new(s*1.6f,.85f,.28f),new(s*1.5f,1.54f,.4f),.034f);
                Line(Ink,new(s*1.5f,1.54f,.4f),new(s*1.19f,1.43f,.58f),.034f);
                Oval(Black,s*1.19f,1.4f,.58f,.115f,.24f,.12f,25*s);
            }
            Box(White,-.53f,1.27f,-.05f,.91f,.41f,.012f);
            Label("DIE ALMANI SHOW",-.53f,1.34f,-.061f,.068f,Ink);
            Box(Violet,-.53f,1.209f,-.062f,.8f,.106f,.01f);
            Label("twitch.tv/almanishow",-.53f,1.21f,-.073f,.058f);
            Box(Slate,.55f,1.28f,-.49f,.035f,.9f,.035f);
            Box(Black,.55f,1.72f,-.49f,.29f,.19f,.15f);
            Oval(Glass,.55f,1.72f,-.39f,.17f,.17f,.18f);
            Box(Red,.55f,1.72f,-.57f,.23f,.115f,.012f);
            Label("LIVE",.55f,1.72f,-.581f,.067f);
            Line(Red,new(.68f,1.7f,-.5f),new(.86f,.87f,-.56f),.018f);
            Line(Red,new(.86f,.87f,-.56f),new(.92f,.05f,-.58f),.018f);
            Box(Ink,-1.56f,.39f,-.43f,.42f,.78f,.48f);
            foreach(float y in new[]{.22f,.57f})
            {
                Oval(Violet,-1.56f,y,-.68f,.31f,.31f,.04f);
                Oval(Black,-1.56f,y,-.7f,.24f,.24f,.03f);
            }
            for(int i=-1;i<=1;i++)
            {
                origin=new Vector3(i*1.39f,H-Depth,i==0?1.12f+19:19.85f);
                rotation=Quaternion.Euler(0,i*14,0);
                Host(i);
                AlmaniHost.Place(root, origin, i + 1);
            }
        }

        void Host(int id)
        {
            int skin=id==0?0xFFCA98:0xECAA82, shirt=id==0?0xD6D1BA:Black;
            int pants=id<0?0x547CB1:Slate, hair=id<0?0x75452B:id==0?0xFFE599:Ink;
            Box(Black,0,.52f,0,.74f,.13f,.64f);
            Box(Slate,0,.27f,0,.11f,.54f,.11f);
            Box(Black,0,.08f,0,.76f,.09f,.47f);
            Oval(Ink,0,1.03f,.25f,.84f,1.16f,.23f);
            Oval(shirt,0,1.01f,0,.81f,.99f,.5f);
            Oval(skin,0,1.48f,0,.31f,.39f,.33f);
            Oval(skin,0,1.84f,0,.69f,.78f,.64f);
            Oval(skin,0,1.68f,-.075f,.57f,.47f,.51f);
            Oval(skin,0,1.75f,-.334f,.116f,.127f,.119f);
            Oval(0x743D38,0,1.61f,-.325f,.157f,.025f,.02f,id*5);
            foreach(int s in new[]{-1,1})
            {
                Oval(skin,s*.34f,1.8f,0,.12f,.18f,.1f);
                Line(pants,new(s*.16f,.68f,0),new(s*.27f,.61f,-.57f),.314f,true);
                Line(pants,new(s*.27f,.62f,-.57f),new(s*.27f,.16f,-.49f),.255f,true);
                Oval(White,s*.27f,.12f,-.6f,.28f,.22f,.49f);
                var elbow=new Vector3(s*.47f,.95f,-.18f);
                var hand=new Vector3(s*(id>0?.11f:.31f),id>0?1.17f:.93f,-.49f);
                Line(id==0?skin:shirt,new(s*.31f,1.29f,0),elbow,.24f,true);
                Line(id==0?skin:shirt,elbow,hand,.18f,true);
                Oval(skin,hand.x,hand.y,hand.z,.165f,.17f,.19f);
                if(id==0) Oval(hair,s*.28f,1.77f,.18f,.21f,.73f,.32f,s*11);
                if(id>0)
                {
                    Oval(White,s*.128f,1.84f,-.302f,.13f,.104f,.044f);
                    Oval(Black,s*.122f,1.824f,-.327f,.055f,.069f,.022f);
                    Oval(Black,s*.132f,1.919f,-.29f,.175f,.037f,.04f,s*9);
                    Oval(Slate,s*.09f,1.58f,-.273f,.29f,.15f,.09f,s*31);
                }
                else
                {
                    Oval(Ink,s*.145f,1.868f,-.318f,.303f,.192f,.087f);
                    Oval(Glass,s*.144f,1.87f,-.334f,.268f,.156f,.088f);
                    Oval(White,s*.14f,1.899f,-.377f,.071f,.018f,.012f,33);
                    Line(Ink,new(s*.256f,1.88f,-.31f),new(s*.34f,1.87f,0),.032f);
                }
            }
            Oval(hair,0,2.096f,.041f,.737f,.383f,.685f);
            if(id<0)
            {
                for(int i=-3;i<=3;i++) Oval(0x97633F,i*.086f,2.163f,-.076f,.119f,.22f,.549f,-26);
                Line(0xC68A46,new(.29f,1.414f,-.16f),new(-.16f,.98f,-.264f),.088f);
                Oval(0xCE8840,-.105f,1.04f,-.278f,.366f,.41f,.186f,29);
                Line(0x77431E,new(-.24f,1.17f,-.36f),new(.01f,1.07f,-.36f),.024f);
            }
            else if(id==0)
            {
                for(int i=-3;i<=3;i++) Oval(0xFFF0B3,i*.088f,2.155f,-.07f,.149f,.26f,.46f,23);
                Oval(Black,0,1.899f,-.279f,.748f,.32f,.298f);
                Oval(Glass,0,1.906f,-.306f,.68f,.25f,.283f);
                Oval(Mint,-.084f,1.924f,-.446f,.06f,.169f,.012f,-34);
                Oval(White,-.018f,1.924f,-.45f,.019f,.164f,.012f,-34);
            }
            else
            {
                Oval(Black,0,2.129f,0,.76f,.52f,.715f);
                Oval(Black,0,2.022f,-.309f,.742f,.079f,.533f);
                Oval(Glass,0,2.113f,-.355f,.54f,.135f,.069f);
                Box(Ink,0,1.24f,-.51f,.199f,.333f,.052f);
                Oval(Steel,.061f,1.362f,-.54f,.043f,.043f,.01f);
            }
        }
    }
}
