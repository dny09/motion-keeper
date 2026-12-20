using UnityEngine;

namespace MotionKeeper3D
{
    // Exercise the actual procedural rig at the match's fixed timestep before CI builds.
    internal static class FootworkCheck
    {
        static void Check(bool ok,string message)
        {
            if(!ok) throw new System.InvalidOperationException("Footwork: "+message);
        }

        public static void Run()
        {
            KeeperRig rig=KeeperRig.Create("Footwork test",Color.white,Color.black);
            try
            {
                Transform visual=rig.transform.Find("Articulated 3D rig");
                Transform left=visual.Find("Bota L"), right=visual.Find("Bota R");
                foreach(int side in new[]{-1,1})
                {
                    Vector3 forward=Vector3.forward*-side;
                    Vector3 ball=forward*10+Vector3.up;
                    rig.ResetAt(-forward*6,side<0?0:180);
                    void Step(Vector3 direction,float time=10)
                    {
                        rig.Move(direction,.01f,false,side,ball,time);
                        Check(Vector3.Dot(rig.transform.forward,forward)>.9f,"turned away from ball");
                    }
                    for(int i=0;i<45;i++) Step(-forward);
                    Check(Vector3.Dot(rig.Position,forward)<-6.5f,"retreat");
                    for(int i=0;i<40;i++) Step(Vector3.zero);
                    bool crossed=false;
                    for(int i=0;i<80;i++)
                    {
                        Step(Vector3.right);
                        float separation=Vector3.Dot(right.position-left.position,rig.transform.right);
                        if(i<20) Check(separation>0,"crossed at low speed");
                        if(separation<0) crossed=true;
                    }
                    Check(crossed,"missing crossover");
                    Step(Vector3.left);
                    Check(rig.Velocity.x>0,"instant reversal");
                    for(int i=0;i<35;i++) Step(Vector3.left);
                    Check(rig.Velocity.x<0,"failed to reverse");
                    for(int i=0;i<75;i++) Step(Vector3.zero);
                    float peak=0;
                    for(int i=24;i>=0;i--)
                    {
                        Step(Vector3.zero,i*.01f);
                        peak=Mathf.Max(peak,Mathf.Min(left.position.y,right.position.y));
                    }
                    Check(peak>.078f && left.position.y<.06f && right.position.y<.06f,"split step");
                    rig.Move(Vector3.zero,.01f,true,side,ball);
                    Check(Vector3.Distance(rig.Grip,rig.Position)<1.7f,"grip after catch");
                }
            }
            finally { Object.DestroyImmediate(rig.gameObject); }
        }
    }
}
