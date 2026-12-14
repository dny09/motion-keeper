using UnityEngine;

namespace MotionKeeper3D
{
    public static class PitchBuilder
    {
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
            GameObject sun=new GameObject("Floodlight");Light light=sun.AddComponent<Light>();light.type=LightType.Directional;light.intensity=1.15f;light.shadows=LightShadows.Soft;sun.transform.rotation=Quaternion.Euler(48,-28,0);
            RenderSettings.ambientLight=new Color(.46f,.49f,.52f);
        }
        static void Goal(int side,Material white,Material net,Material board)
        {
            float z=side*13f,back=z+side*1.35f,w=MotionKeeperGame.GoalHalf,h=MotionKeeperGame.GoalHeight;
            for(int d=-1;d<=1;d+=2)
            {
                Box("Post",new Vector3(d*w,h*.5f,z),new Vector3(.11f,h,.11f),white);
                Box("End rebound",new Vector3(d*(w+4.5f)*.5f,.35f,z),new Vector3(4.5f-w,.7f,.16f),board);
                Box("Net side stop",new Vector3(d*w,h*.5f,(z+back)*.5f),new Vector3(.045f,h,1.35f),net);
            }
            Box("Crossbar",new Vector3(0,h,z),new Vector3(2*w+.11f,.11f,.11f),white);
            Box("Goal floor",new Vector3(0,-.09f,(z+back)*.5f),new Vector3(2*w,.18f,1.4f),board);
            for(int i=0;i<=24;i++){float x=Mathf.Lerp(-w,w,i/24f);Box("Net vertical",new Vector3(x,h*.5f,back),new Vector3(.018f,h,.018f),net,false);}
            for(int i=0;i<=12;i++){float y=h*i/12f;Box("Net horizontal",new Vector3(0,y,back),new Vector3(2*w,.018f,.018f),net,false);}
            GameObject stop=Box("Net back collider",new Vector3(0,h*.5f,back+.04f*side),new Vector3(2*w,h,.09f),net);
            stop.GetComponent<Renderer>().enabled=false;
            GameObject roof=Box("Net roof collider",new Vector3(0,h,(z+back)*.5f),new Vector3(2*w,.06f,1.35f),net);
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
