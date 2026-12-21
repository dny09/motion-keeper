using UnityEngine;
using Style = MotionKeeper3D.KeeperRig.SaveStyle;

namespace MotionKeeper3D
{
    // Exercise the actual procedural rig at the match's fixed timestep before CI builds.
    internal static class FootworkCheck
    {
        static void Check(bool ok,string message)
        {
            if(!ok) throw new System.InvalidOperationException("Footwork: "+message);
        }

        static void CheckSaves(KeeperRig rig,bool rival)
        {
            float facing=rival?-1:1;
            Vector3 origin=Vector3.back*(facing*10);
            void Shot(Style style,float offset,float height,float speed,float flight)
            {
                foreach(int side in new[]{-1,1})
                {
                    rig.ResetAt(origin,rival?180:0);
                    rig.BeginDive(side*offset,height,speed,flight);
                    Check(rig.Style==style,"selection "+style);
                    for(int i=1;i<=42;i++) rig.Dive(i*.01f,.01f,false,0,rival);
                    Vector3 hit=origin+new Vector3(side*offset*facing,height,.25f*facing);
                    Check(rig.TryReach(hit,speed,true,true,out bool grab), "contact "+style);
                    if(style==Style.Foot || style==Style.TopHand) Check(!grab,"parry "+style);
                    for(int i=43;i<=Mathf.CeilToInt(rig.DiveDuration*100);i++)
                        rig.Dive(i*.01f,.01f,grab,i*.01f-KeeperRig.ContactTime,rival);
                    rig.EndDive();
                    Check(Mathf.Abs(rig.Position.x)<=4.13f && rig.Grip.y>.7f,"recovery "+style);
                }
            }
            Shot(Style.Collapse,.85f,.22f,13,1);
            Shot(Style.Slide,2.35f,.13f,18,1);
            Shot(Style.Lateral,1.60f,1.1f,16,1);
            Shot(Style.FullStretch,2.78f,1.35f,21,1);
            Shot(Style.TopHand,2.45f,2.1f,19,1);
            Shot(Style.Cross,.12f,.88f,21,.45f);
            Shot(Style.Foot,.85f,.22f,20,1);
            Shot(Style.Vertical,.14f,2.2f,17,1);
        }

        static void CheckAssists()
        {
            Check(MotionKeeperGame.ReactionScale(0,1.2f,true)==.45f,"extended reaction");
            Check(MotionKeeperGame.ReactionScale(1,1,true)==.60f,"normal reaction");
            Check(MotionKeeperGame.ReactionScale(2,.3f,true)==1,"full speed");
            Check(MotionKeeperGame.ReactionScale(0,.7f,false)==1,"release slow motion");
            Check(MotionKeeperGame.ResolveSave(3,2,false,.9f)==-1,"wait for correction");
            Check(MotionKeeperGame.ResolveSave(5,2,false,.4f)==2,"correct side and follow height");
            Check(MotionKeeperGame.ResolveSave(8,2,false,.4f)==8,"respect manual diagonal");
            Check(MotionKeeperGame.ResolveSave(3,2,true,.4f)==2,"tap follows deflection");
            Check(MotionKeeperGame.RecoveryStep(.4f,.6f,true,.01f)==.01f,"finish landing");
            Check(MotionKeeperGame.RecoveryStep(.7f,.6f,true,.01f)>.01f,"quick recovery");
            Vector3 keeper=Vector3.back*6;
            Vector3 chase=MotionKeeperGame.ChaseRebound(keeper,keeper+Vector3.right,Vector3.forward);
            Check(chase.x>0 && chase.z>0 && chase.magnitude<=1.001f,"lead a loose ball");
            Check(MotionKeeperGame.ChaseRebound(keeper,Vector3.back*.5f,Vector3.zero)==Vector3.zero,"limit pursuit");
            Check(MotionKeeperGame.ChaseRebound(Vector3.back,Vector3.forward,Vector3.zero)==Vector3.zero,"respect halfway line");
        }

        public static void Run()
        {
            CheckAssists();
            KeeperRig rig=KeeperRig.Create("Footwork test",Color.white,Color.black);
            try
            {
                CheckSaves(rig,false);
                CheckSaves(rig,true);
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
