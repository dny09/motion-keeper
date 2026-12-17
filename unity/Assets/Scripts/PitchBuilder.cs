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
                    if(name=="Side rebound"||name=="Side terrace"||name=="Side rail"||name=="Pitch advertising"||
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
                pair.Key.enabled=!ghosted||nearSidelineGhost!=null;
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
            Stadium();
            GameObject sun=new GameObject("Floodlight");Light light=sun.AddComponent<Light>();light.type=LightType.Directional;light.intensity=1.15f;light.shadows=LightShadows.Soft;sun.transform.rotation=Quaternion.Euler(48,-28,0);
            RenderSettings.ambientLight=new Color(.42f,.52f,.62f);
        }
        static void Stadium()
        {
            Material baseMat=Mat(new Color(.035f,.09f,.14f)),stand=Mat(new Color(.075f,.17f,.21f)),seat=Mat(new Color(.10f,.24f,.28f));
            Material rail=Mat(new Color(.23f,.43f,.46f)),glow=Mat(new Color(.87f,.96f,.66f)),banner=Mat(new Color(.36f,.77f,.58f));
            Box("Stadium floor",new Vector3(0,-.27f,0),new Vector3(38,.16f,43),baseMat,false);
            for(int side=-1;side<=1;side+=2)
            {
                for(int tier=0;tier<4;tier++)
                {
                    float x=side*(6.0f+tier*.85f),y=.2f+tier*.62f;
                    Box("Side terrace",new Vector3(x,y,0),new Vector3(.9f,.55f,36),tier%2==0?stand:seat,false);
                    Box("Side rail",new Vector3(x-side*.48f,y+.32f,0),new Vector3(.045f,.07f,36),rail,false);
                }
                Box("Pitch advertising",new Vector3(side*4.9f,.42f,0),new Vector3(.08f,.8f,25),banner,false);
                for(int z=-12;z<=12;z+=8)
                {
                    float x=side*9.1f;
                    Box("Floodlight mast",new Vector3(x,4.2f,z),new Vector3(.18f,8.4f,.18f),rail,false);
                    Box("Floodlight housing",new Vector3(x-side*.15f,8.3f,z),new Vector3(1.6f,.6f,.32f),stand,false);
                    for(int lamp=0;lamp<4;lamp++)Box("Floodlight panel",new Vector3(x-side*.22f+(lamp-1.5f)*.35f,8.32f,z-side*.19f),new Vector3(.25f,.34f,.04f),glow,false);
                    GameObject source=new GameObject("Stadium lamp");source.transform.position=new Vector3(x,8.1f,z);
                    Light flood=source.AddComponent<Light>();flood.type=LightType.Point;flood.color=new Color(.83f,.93f,1);flood.range=18;flood.intensity=1.8f;
                }
            }
            for(int tier=0;tier<5;tier++)
            {
                float z=17f+tier*.85f,y=.2f+tier*.62f;
                Box("End terrace",new Vector3(0,y,z),new Vector3(25,.55f,.9f),tier%2==0?stand:seat,false);
            }
            Box("Stadium fascia",new Vector3(0,3.4f,21.1f),new Vector3(24,.45f,.16f),banner,false);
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
