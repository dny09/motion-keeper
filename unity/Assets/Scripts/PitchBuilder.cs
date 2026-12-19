using System.Collections.Generic;
using UnityEngine;

namespace MotionKeeper3D
{
    public static class PitchBuilder
    {
        private static readonly Dictionary<Renderer,Material> nearSidelineMaterials=new Dictionary<Renderer,Material>();
        private static Material nearSidelineGhost;

        public static void SetNearSidelineGhosted(bool ghosted)
        {
            if(nearSidelineMaterials.Count==0)
            {
                foreach(Renderer renderer in Object.FindObjectsByType<Renderer>(FindObjectsSortMode.None))
                {
                    if(renderer.transform.position.x<=0)continue;
                    string name=renderer.gameObject.name;
                    if(name=="Side rebound"||name=="Side terrace"||name=="Street fence"||name=="Side rail"||name=="Pitch advertising"||
                       name=="Floodlight mast"||name=="Floodlight housing"||name=="Floodlight panel")
                        nearSidelineMaterials.Add(renderer,renderer.sharedMaterial);
                }
            }
            if(nearSidelineGhost==null)
            {
                Shader shader=Resources.Load<Shader>("SideStandGhost");
                if(shader!=null)
                {
                    nearSidelineGhost=new Material(shader);
                    nearSidelineGhost.color=new Color(.42f,.70f,.73f,.025f);
                }
            }
            foreach(KeyValuePair<Renderer,Material> pair in nearSidelineMaterials)
            {
                if(pair.Key==null)continue;
                pair.Key.sharedMaterial=ghosted&&nearSidelineGhost!=null?nearSidelineGhost:pair.Value;
                bool panel=pair.Key.name=="Street fence" || pair.Key.name=="Floodlight panel" || pair.Key.name=="Pitch advertising";
                pair.Key.enabled=!ghosted || (!panel && nearSidelineGhost!=null);
            }
        }

        public static Material Mat(Color color)
        {
            Material baseMaterial=Resources.Load<Material>("MotionKeeperBase");
            if(baseMaterial!=null){Material instance=new Material(baseMaterial);instance.color=color;return instance;}
            Shader shader=Shader.Find("Standard");
            if(shader==null) shader=Shader.Find("Universal Render Pipeline/Lit");
            if(shader==null) shader=Shader.Find("Sprites/Default");
            Material m=new Material(shader);m.color=color;return m;
        }
        static GameObject Box(string name,Vector3 position,Vector3 scale,Material material,bool solid=true)
        {
            GameObject g=GameObject.CreatePrimitive(PrimitiveType.Cube);g.name=name;g.transform.position=position;g.transform.localScale=scale;g.GetComponent<Renderer>().sharedMaterial=material;
            if(!solid){g.GetComponent<Collider>().enabled=false;Object.Destroy(g.GetComponent<Collider>());}
            return g;
        }
        public static void Create()
        {
            Material grass=Mat(new Color(.15f,.34f,.16f)),dark=Mat(new Color(.12f,.29f,.13f)),white=Mat(new Color(.87f,.92f,.82f)),board=Mat(new Color(.10f,.20f,.20f)),net=Mat(new Color(.63f,.73f,.69f));
            Box("Ground",new Vector3(0,-.10f,0),new Vector3(9,.2f,26),grass);
            for(int i=0;i<10;i++)Box("Turf stripe",new Vector3(0,.002f,-11.7f+i*2.6f),new Vector3(9,.004f,2.6f),i%2==0?grass:dark,false);
            for(int side=-1;side<=1;side+=2)
            {
                Box("Touchline",new Vector3(side*4.42f,.015f,0),new Vector3(.045f,.01f,26),white,false);
                Box("Side rebound",new Vector3(side*4.58f,.35f,0),new Vector3(.16f,.7f,26.4f),board);
                Box("Goal line",new Vector3(0,.015f,side*13),new Vector3(9,.01f,.045f),white,false);
                Goal(side,white,net,board);
                Box("Penalty line",new Vector3(0,.015f,side*9.2f),new Vector3(7.9f,.01f,.045f),white,false);
                for(int j=-1;j<=1;j+=2)Box("Box line",new Vector3(j*3.95f,.015f,side*11.1f),new Vector3(.045f,.01f,3.8f),white,false);
            }
            Box("Halfway",new Vector3(0,.015f,0),new Vector3(9,.01f,.045f),white,false);
            for(int i=0;i<48;i++)
            {
                float a=i*Mathf.PI*2/48,b=(i+1)*Mathf.PI*2/48;
                Vector3 p=new Vector3(Mathf.Sin(a)*1.1f,.015f,Mathf.Cos(a)*1.1f),q=new Vector3(Mathf.Sin(b)*1.1f,.015f,Mathf.Cos(b)*1.1f);
                GameObject line=Box("Circle", (p+q)*.5f,new Vector3(.04f,.01f,Vector3.Distance(p,q)),white,false);line.transform.rotation=Quaternion.LookRotation(q-p);
            }
        }

        public static void CreateNightScene()
        {
            RenderSettings.ambientMode=UnityEngine.Rendering.AmbientMode.Flat;
            RenderSettings.ambientLight=new Color(.31f,.37f,.55f);
            Light moon=new GameObject("Moonlight").AddComponent<Light>();
            moon.type=LightType.Directional;
            moon.color=new Color(.72f,.84f,1);
            moon.intensity=.82f;
            moon.shadows=LightShadows.Soft;
            moon.transform.rotation=Quaternion.Euler(48,-28,0);
            Stadium();
            RenderSettings.skybox=new Material(Resources.Load<Shader>("StreetNight"));
        }

        static void Stadium()
        {
            Shader detail=Resources.Load<Shader>("StreetDetail");
            Material Finish(Color tint,int style)
            {
                Material material=new Material(detail);
                material.color=tint;
                material.SetFloat("_Style",style);
                return material;
            }
            // Decorative panels share one mesh. They never need a physics collider,
            // which can be stripped from WebGL builds using CreatePrimitive(Quad).
            Mesh quad=new Mesh { name="Street panel" };
            quad.vertices=new[] {
                new Vector3(-.5f,-.5f,0),new Vector3(.5f,-.5f,0),
                new Vector3(-.5f,.5f,0),new Vector3(.5f,.5f,0)
            };
            quad.uv=new[] { Vector2.zero,Vector2.right,Vector2.up,Vector2.one };
            quad.triangles=new[] { 0,2,1,1,2,3 };
            void Panel(string name,Vector3 point,Vector2 size,Quaternion rotation,Material material)
            {
                GameObject panel=new GameObject(name);
                panel.AddComponent<MeshFilter>().sharedMesh=quad;
                panel.transform.SetPositionAndRotation(point,rotation);
                panel.transform.localScale=new Vector3(size.x,size.y,1);
                Renderer renderer=panel.AddComponent<MeshRenderer>();
                renderer.sharedMaterial=material;
                renderer.shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.Off;
            }

            Material asphalt=Mat(new Color(.04f,.07f,.13f));
            Material steel=Mat(new Color(.18f,.25f,.34f));
            Material concrete=Mat(new Color(.12f,.16f,.24f));
            Material fence=Finish(new Color(.45f,.65f,.82f),0);
            Material lamps=Finish(new Color(.43f,.82f,1),1);
            Material cyan=Finish(new Color(.03f,.91f,.98f),2);
            Material coral=Finish(new Color(1,.24f,.42f),2);
            Box("Stadium floor",new Vector3(0,-.27f,0),new Vector3(38,.16f,43),asphalt,false);
            for(int side=-1;side<=1;side+=2)
            {
                Quaternion wall=Quaternion.Euler(0,90*side,0);
                Panel("Pitch advertising",new Vector3(side*4.49f,.36f,0),new Vector2(26,.68f),wall,side<0?cyan:coral);
                Panel("Street fence",new Vector3(side*7,2.8f,0),new Vector2(32,4.4f),wall,fence);
                Box("Side rail",new Vector3(side*7,5,0),new Vector3(.07f,.075f,32),steel,false);
                for(int tier=0;tier<3;tier++)
                    Box("Side terrace",new Vector3(side*(5.4f+tier*.64f),.15f+tier*.36f,0),
                        new Vector3(.65f,.4f,32),tier==1?asphalt:concrete,false);

                for(int end=-1;end<=1;end+=2)
                {
                    Vector3 top=new Vector3(side*6.9f,7.4f,end*8.6f);
                    Vector3 direction=(new Vector3(-side*1.5f,0,end*5)-top).normalized;
                    Quaternion angle=Quaternion.LookRotation(direction);
                    Box("Floodlight mast",new Vector3(top.x,top.y*.5f,top.z),
                        new Vector3(.14f,top.y,.14f),steel,false);
                    Box("Floodlight housing",top,new Vector3(2.6f,.9f,.22f),asphalt,false).transform.rotation=angle;
                    Panel("Floodlight panel",top+direction*.13f,new Vector2(4.8f,4.6f),angle,lamps);
                    Light flood=new GameObject("Court spotlight").AddComponent<Light>();
                    flood.transform.SetPositionAndRotation(top+direction*.2f,angle);
                    flood.type=LightType.Spot;
                    flood.color=end>0?new Color(.68f,.89f,1):new Color(1,.82f,.71f);
                    flood.range=22;
                    flood.spotAngle=82;
                    flood.innerSpotAngle=48;
                    flood.intensity=4.8f;
                    flood.shadows=LightShadows.None;
                }
            }
            Box("End wall",new Vector3(0,.75f,16),new Vector3(14,1.5f,.2f),concrete,false);
            Panel("End mural",new Vector3(0,.85f,15.88f),new Vector2(14,1.28f),Quaternion.identity,coral);
            Panel("End fence",new Vector3(0,3.25f,16),new Vector2(14,3.5f),Quaternion.identity,fence);
            Box("End rail",new Vector3(0,5,16),new Vector3(14,.075f,.07f),steel,false);
        }

        static GameObject GoalBox(int side,string name,Vector3 position,Vector3 scale,Material material,bool solid=true)
        {
            GameObject g=Box(name,position,scale,material,solid);
            // Keep the near goal frame visible while clearing its net from the camera's view.
            if(side<0 && (name.StartsWith("Net") || name=="Goal floor"))g.GetComponent<Renderer>().enabled=false;
            return g;
        }
        static void Goal(int side,Material white,Material net,Material board)
        {
            float z=side*13f,back=z+side*1.35f,w=MotionKeeperGame.GoalHalf,h=MotionKeeperGame.GoalHeight;
            for(int d=-1;d<=1;d+=2)
            {
                GoalBox(side,"Post",new Vector3(d*w,h*.5f,z),new Vector3(.11f,h,.11f),white);
                GoalBox(side,"End rebound",new Vector3(d*(w+4.5f)*.5f,.35f,z),new Vector3(4.5f-w,.7f,.16f),board);
                GoalBox(side,"Net side stop",new Vector3(d*w,h*.5f,(z+back)*.5f),new Vector3(.045f,h,1.35f),net);
            }
            GoalBox(side,"Crossbar",new Vector3(0,h,z),new Vector3(2*w+.11f,.11f,.11f),white);
            GoalBox(side,"Goal floor",new Vector3(0,-.09f,(z+back)*.5f),new Vector3(2*w,.18f,1.4f),board);
            for(int i=0;i<=24;i++){float x=Mathf.Lerp(-w,w,i/24f);GoalBox(side,"Net vertical",new Vector3(x,h*.5f,back),new Vector3(.018f,h,.018f),net,false);}
            for(int i=0;i<=12;i++){float y=h*i/12f;GoalBox(side,"Net horizontal",new Vector3(0,y,back),new Vector3(2*w,.018f,.018f),net,false);}
            GameObject stop=GoalBox(side,"Net back collider",new Vector3(0,h*.5f,back+.04f*side),new Vector3(2*w,h,.09f),net);
            stop.GetComponent<Renderer>().enabled=false;
            GameObject roof=GoalBox(side,"Net roof collider",new Vector3(0,h,(z+back)*.5f),new Vector3(2*w,.06f,1.35f),net);
            roof.GetComponent<Renderer>().enabled=false;
        }
        public static Rigidbody CreateBall()
        {
            GameObject o=GameObject.CreatePrimitive(PrimitiveType.Sphere);o.name="Balón físico";o.transform.localScale=Vector3.one*.22f;
            o.GetComponent<Renderer>().sharedMaterial=Mat(new Color(.94f,.93f,.84f));
            Rigidbody b=o.AddComponent<Rigidbody>();b.mass=.43f;b.linearDamping=.08f;b.angularDamping=.25f;b.interpolation=RigidbodyInterpolation.Interpolate;b.collisionDetectionMode=CollisionDetectionMode.ContinuousDynamic;
            PhysicsMaterial m=new PhysicsMaterial("Football");m.bounciness=.59f;m.dynamicFriction=.36f;m.staticFriction=.42f;m.bounceCombine=PhysicsMaterialCombine.Maximum;
            o.GetComponent<SphereCollider>().material=m;
            return b;
        }
    }
}
