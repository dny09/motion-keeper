using UnityEngine;

namespace MotionKeeper3D
{
    public sealed partial class MotionKeeperGame
    {
        const int SeriesLength=18;
        bool Training => mode==Mode.FreeKick || mode==Mode.Machine;
        bool Defending => mode!=Mode.Practice;
        enum Weather { Dry, Rain, Wind }
        Weather weather;
        int level;
        readonly string[] levels={"ACADEMIA","PROFESIONAL","ÉLITE","LEYENDA"};
        readonly string[] modes={"PRÁCTICA","GK VS GK","TIRO LIBRE","MÁQUINA"};
        readonly string[] climates={"SECO","LLUVIA","VIENTO"};
        readonly bool[] saved=new bool[SeriesLength];
        int shots, saves, streak, bestStreak, points, reactions, best, onTarget;
        float reactionSum, shotTime, curve, wind;
        bool reacted, touched;
        int fastestPunt, duelSaves, legacySaves;
        GameObject wall, machine;
        readonly Transform[] blockers=new Transform[5];
        Vector3 launchPoint;
        string RecordKey => "mk3d."+mode+"."+level+"."+weather;

        void BuildEquipment()
        {
            wall=new GameObject("Barrera");
            machine=new GameObject("Máquina");
            Material jersey=PitchBuilder.Mat(new Color(.92f,.22f,.09f));
            Material marker=PitchBuilder.Mat(new Color(.84f,1,.1f));
            Material metal=PitchBuilder.Mat(new Color(.15f,.19f,.25f));
            GameObject Part(Transform parent,PrimitiveType type,Vector3 pos,Vector3 size,Material mat,bool solid=false)
            {
                GameObject g=GameObject.CreatePrimitive(type);
                g.transform.SetParent(parent,false);
                g.transform.localPosition=pos;
                g.transform.localScale=size;
                g.GetComponent<Renderer>().sharedMaterial=mat;
                Collider c=g.GetComponent<Collider>();
                if(c!=null)c.enabled=solid;
                return g;
            }
            for(int i=0;i<4;i++)
            {
                Transform mannequin=new GameObject("Defensa").transform;
                mannequin.SetParent(wall.transform,false);
                mannequin.localPosition=Vector3.right*((i-1.5f)*.58f);
                Part(mannequin,PrimitiveType.Capsule,Vector3.up*1.12f,new Vector3(.5f,.43f,.32f),jersey);
                Part(mannequin,PrimitiveType.Sphere,Vector3.up*1.66f,Vector3.one*.28f,metal);
                for(int j=-1;j<=1;j+=2)
                    Part(mannequin,PrimitiveType.Capsule,new Vector3(.13f*j,.42f,0),new Vector3(.15f,.42f,.15f),metal);
                BoxCollider body=mannequin.gameObject.AddComponent<BoxCollider>();
                body.center=Vector3.up*.90f;
                body.size=new Vector3(.51f,1.8f,.31f);
            }
            for(int i=0;i<5;i++)
            {
                Vector3 pos=new Vector3(i<3?(i-1)*1.72f:i==3?-1:1,.09f,i<3?-4.2f:-8.8f);
                blockers[i]=Part(machine.transform,PrimitiveType.Cube,pos,new Vector3(.98f,.18f,.18f),marker).transform;
                blockers[i].localRotation=Quaternion.Euler(0,i%2==0?27:-27,0);
            }
            wall.SetActive(false);
            machine.SetActive(false);
        }

        void ResetSession()
        {
            if(Training && !wall) BuildEquipment();
            if(wall) wall.SetActive(mode==Mode.FreeKick);
            if(machine) machine.SetActive(mode==Mode.Machine);
            // The machine feeds low balls at a controlled speed. Ground friction
            // otherwise stops the slowest shots before they reach the keeper.
            PhysicsMaterial football=ball.GetComponent<SphereCollider>().material;
            football.frictionCombine=mode==Mode.Machine ? PhysicsMaterialCombine.Minimum : PhysicsMaterialCombine.Average;
            football.dynamicFriction=mode==Mode.Machine ? 0 : .36f;
            football.staticFriction=mode==Mode.Machine ? 0 : .42f;
            fastestPunt=duelSaves=0;
            legacySaves=Training ? (int)MKInput(40+(mode==Mode.FreeKick?3:0)+level) : 0;
            shots=saves=streak=bestStreak=points=reactions=onTarget=0;
            reactionSum=curve=0;
            wind=weather==Weather.Wind ? (Random.value<.5f?-1.4f:1.4f) : 0;
            best=PlayerPrefs.GetInt(RecordKey,0);
            if(Training) PrepareShot();
        }

        void PrepareShot()
        {
            player.ResetAt(new Vector3(0,0,-11.7f),0);
            RestartPossession(true);
            owner=Possession.Setup;
            touched=reacted=false;
            curve=0;
            launchPoint=new Vector3(Random.Range(-2,3)*1.45f,.115f,11.7f);
            ball.position=launchPoint;
            wall.transform.position=new Vector3(launchPoint.x*(1-9.15f/(launchPoint.z+HalfLength)),0,launchPoint.z-9.15f);
            resetTimer=1.45f;
        }

        void FireTrainingShot()
        {
            bool free=mode==Mode.FreeKick;
            float pace=(free?16:12.2f)+level*3.2f+shots*.12f;
            float x=Random.Range(-2,3)*1.38f;
            float y=Random.Range(.55f,2.12f);
            if(free)
            {
                // Keep the parabola above the wall, or bend around its outside edge.
                bool around=Random.value<.36f;
                if(around)
                {
                    x=(Random.value<.5f?-1:1)*2.9f;
                    curve=-Mathf.Sign(x)*4.8f;
                    y=Random.Range(.22f,.95f);
                }
                else
                {
                    pace=Mathf.Min(pace,19.6f);
                    curve=Random.Range(-3f,3f);
                }
            }
            else if(Random.value<.65f)
            {
                Vector3 block=blockers[Random.Range(0,blockers.Length)].position;
                x=launchPoint.x+(block.x-launchPoint.x)*(launchPoint.z+HalfLength)/(launchPoint.z-block.z);
            }
            float time=(launchPoint.z+HalfLength)/pace;
            SetOwner(Possession.Free);
            ball.position=previousBall=launchPoint;
            ball.linearDamping=0;
            ball.GetComponent<SphereCollider>().material.bounciness=weather==Weather.Rain?.30f:.51f;
            float vy=free ? (y-launchPoint.y)/time-Physics.gravity.y*(time+.01f)*.5f : .08f;
            ball.linearVelocity=new Vector3((x-launchPoint.x)/time-(curve+wind)*time*.5f,vy,-pace);
            ball.angularVelocity=new Vector3(-pace,curve*4,0);
            lastSpeed=ball.linearVelocity.magnitude*3.6f;
            shotTime=Time.unscaledTime;
            PlayCue(0);
        }

        // Low angled deflectors redirect shots forward, including at high speeds.
        void MachineDeflection(Vector3 p)
        {
            if(p.y>.32f || touched) return;
            foreach(Transform block in blockers)
            {
                Vector3 a=block.InverseTransformPoint(previousBall);
                Vector3 b=block.InverseTransformPoint(p);
                if(a.z<=0 || b.z>0 || Mathf.Abs(Mathf.Lerp(a.x,b.x,Mathf.InverseLerp(a.z,b.z,0)))>.6f) continue;
                Vector3 v=ball.linearVelocity;
                float shift=block.forward.x>0?-1.6f:1.6f;
                float goalX=Mathf.Clamp(p.x+shift,-3f,3f);
                v.z=-Mathf.Max(9,Mathf.Abs(v.z)*.93f);
                v.x=(goalX-p.x)*(-v.z)/(HalfLength+p.z);
                v.y=Random.Range(.45f,2.8f);
                ball.linearVelocity=v;
                PlayCue(3);
                break;
            }
        }

        void RecordShot(bool stopped,bool caught)
        {
            if(shots>=SeriesLength) return;
            saved[shots++]=stopped;
            Debug.Log("Training "+mode+" "+shots+"/"+SeriesLength);
            streak=stopped?streak+1:0;
            bestStreak=Mathf.Max(streak,bestStreak);
            if(stopped)
            {
                saves++;
                points+=Mathf.RoundToInt((100+(caught?35:0)+(diveAge>0?25:0)+Mathf.Min(70,lastSpeed*.65f))*(1+Mathf.Min(streak-1,5)*.12f));
            }
            curve=0;
            if(caught)
            {
                SetOwner(Possession.Player,true);
                PlayCue(1);
                notice="BLOCAJE";
            }
            else Score(stopped?"¡ATAJADA!":"GOL");
        }

        void AdvanceSeries()
        {
            if(shots<SeriesLength) { PrepareShot(); return; }
            best=Mathf.Max(points,best);
            PlayerPrefs.SetInt(RecordKey,best);
            PlayerPrefs.Save();
            finished=true;
            notice="SESIÓN COMPLETADA";
            Time.timeScale=1;
        }

        void DrawDuelResult(float w,float h,Color ink)
        {
            Rect card=new Rect(w*.5f-222,h*.5f-109,444,218);
            TouchLayout.Round(card,ink,20);
            GUI.Label(new Rect(card.x,card.y+22,444,48),notice+"    "+us+" – "+them,titleStyle);
            GUI.Label(new Rect(card.x,card.y+72,444,82),duelSaves+" ATAJADAS     "+attempts+" DISPAROS\n\n"+
                Mathf.RoundToInt(100f*us/Mathf.Max(1,attempts))+"% CONVERSIÓN",selectedStyle);
            GUI.Label(new Rect(card.x,card.y+157,444,40),"SESIÓN para la revancha",selectedStyle);
        }

        void DrawTraining(float w,float h,Color ink,Color lime)
        {
            float x=w*.5f;
            if(finished)
            {
                TouchLayout.Round(new Rect(x-238,h*.5f-145,476,290),ink,24);
                GUI.Label(new Rect(x-225,h*.5f-127,450,52),saves+" / 18 ATAJADAS",titleStyle);
                string reaction=reactions>0?Mathf.RoundToInt(reactionSum*1000/reactions)+" ms":"—";
                GUI.Label(new Rect(x-220,h*.5f-75,440,130),
                    Mathf.RoundToInt(saves*100f/SeriesLength)+"% EFECTIVIDAD    ·    RACHA "+bestStreak+
                    "\n\nREACCIÓN MEDIA   "+reaction+"\n\n"+points+" PTS    ·    RÉCORD "+best,selectedStyle);
                if(legacySaves>0) GUI.Label(new Rect(x-210,h*.5f+54,420,30),"Mejor marca anterior   "+legacySaves+" / 18",selectedStyle);
                GUI.Label(new Rect(x-210,h*.5f+86,420,40),"Abre SESIÓN para volver a jugar",selectedStyle);
                return;
            }
            TouchLayout.Round(new Rect(x-158,79,316,52),ink,12);
            string status=owner==Possession.Setup ? "PREPÁRATE" : owner==Possession.Player ? "DESPEJA" :
                owner==Possession.Goal ? notice : Mathf.RoundToInt(lastSpeed)+" km/h";
            GUI.Label(new Rect(x-154,80,308,29),status+"    ·    "+points+" PTS    ·    RACHA "+streak,selectedStyle);
            for(int i=0;i<SeriesLength;i++)
                TouchLayout.Disc(new Vector2(x-136+i*16,118),5,i>=shots?Color.gray:saved[i]?lime:new Color(1,.32f,.24f));
        }
    }
}
