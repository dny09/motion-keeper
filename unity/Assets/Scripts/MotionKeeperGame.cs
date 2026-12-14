using UnityEngine;

namespace MotionKeeper3D
{
    // First native 3D playable prototype. All measurements are in metres.
    public sealed class MotionKeeperGame : MonoBehaviour
    {
        public const float HalfWidth = 4.5f, HalfLength = 13f, GoalHalf = 3.66f, GoalHeight = 2.44f;
        public const string Version = "0.1.0";
        private enum Mode { Practice, Duel }
        private enum Possession { Player, Rival, Free, Goal }
        private Mode mode = Mode.Practice;
        private Possession owner;
        private KeeperRig player, rival;
        private Rigidbody ball;
        private Camera matchCamera;
        private int technique, aimCol = 1, aimRow = 1, us, them, attempts;
        private float charge, holdAge, releaseTimer, resetTimer, diveAge, catchCooldown;
        private bool charging, kicking, finished;
        private float kickPower, lastSpeed;
        private int kickTechnique, kickCol, kickRow, diveDir;
        private float diveHeight;
        private Vector3 moveInput, previousBall, diveVector;
        private string notice = "";
        private GUIStyle titleStyle, labelStyle, smallStyle, selectedStyle;
        private readonly string[] names = { "LATERAL CONTROLADO", "BOTE PRONTO", "FRONTAL BOMBEADO", "LATERAL TENDIDO" };
        private readonly KeyCode[] aimKeys = { KeyCode.Q, KeyCode.W, KeyCode.E, KeyCode.A, KeyCode.S, KeyCode.D, KeyCode.Z, KeyCode.X, KeyCode.C };
        private readonly KeyCode[] techKeys = { KeyCode.Alpha1, KeyCode.Alpha2, KeyCode.Alpha3, KeyCode.Alpha4 };

        void Start()
        {
            Application.targetFrameRate = 60;
            Time.fixedDeltaTime = .01f;
            PitchBuilder.Create();
            player = KeeperRig.Create("Portero", new Color(.98f,.38f,.08f), new Color(.10f,.14f,.20f));
            rival = KeeperRig.Create("Rival", new Color(.16f,.57f,.91f), new Color(.10f,.16f,.26f));
            ball = PitchBuilder.CreateBall();
            matchCamera = new GameObject("Camara 3D").AddComponent<Camera>();
            matchCamera.tag = "MainCamera";
            matchCamera.fieldOfView = 57f;
            matchCamera.nearClipPlane = .05f;
            matchCamera.farClipPlane = 100f;
            matchCamera.backgroundColor = new Color(.035f,.055f,.065f);
            matchCamera.clearFlags = CameraClearFlags.SolidColor;
            ResetMatch(Mode.Practice);
            UpdateCamera(true);
        }

        void ResetMatch(Mode next)
        {
            mode = next; us = them = attempts = 0; lastSpeed = 0; finished = false;
            rival.gameObject.SetActive(mode == Mode.Duel);
            player.ResetAt(new Vector3(0,0,-HalfLength+1.3f), 0);
            rival.ResetAt(new Vector3(0,0,HalfLength-1.3f), 180);
            RestartPossession(true);
            notice = mode == Mode.Practice ? "PRÁCTICA DE DESPEJES" : "PRIMERO A TRES GOLES";
        }

        void RestartPossession(bool ours)
        {
            kicking = charging = false;
            charge = releaseTimer = diveAge = resetTimer = 0;
            catchCooldown = .12f; holdAge = 0;
            SetOwner(ours ? Possession.Player : Possession.Rival);
        }

        void SetOwner(Possession next)
        {
            owner = next; holdAge = 0;
            bool held = next == Possession.Player || next == Possession.Rival;
            if (held)
            {
                if (!ball.isKinematic) { ball.linearVelocity = Vector3.zero; ball.angularVelocity = Vector3.zero; }
                ball.isKinematic = true; ball.detectCollisions = false;
                ball.position = (next == Possession.Player ? player : rival).Grip;
                previousBall = ball.position;
            }
            else
            {
                ball.isKinematic = false; ball.detectCollisions = true;
                previousBall = ball.position;
            }
        }

        void Update()
        {
            if (Input.GetKeyDown(KeyCode.F1)) ResetMatch(Mode.Practice);
            if (Input.GetKeyDown(KeyCode.F2)) ResetMatch(Mode.Duel);
            if (Input.GetKeyDown(KeyCode.R)) ResetMatch(mode);
            if (finished) return;
            moveInput = new Vector3(
                (Input.GetKey(KeyCode.RightArrow)?1:0)-(Input.GetKey(KeyCode.LeftArrow)?1:0),
                0, (Input.GetKey(KeyCode.UpArrow)?1:0)-(Input.GetKey(KeyCode.DownArrow)?1:0));
            moveInput = Vector3.ClampMagnitude(moveInput,1);
            for (int i=0;i<4;i++) if (Input.GetKeyDown(techKeys[i])) technique=i;
            if (owner == Possession.Player && !kicking)
            {
                for (int i=0;i<9;i++) if (Input.GetKeyDown(aimKeys[i])) { aimCol=i%3; aimRow=i/3; }
                if (Input.GetKeyDown(KeyCode.Space)) { charging=true; charge=0; }
                if (charging) charge=Mathf.Clamp01(charge+Time.deltaTime/.85f);
                if (charging && Input.GetKeyUp(KeyCode.Space)) QueueKick(Mathf.Max(.18f,charge));
            }
            else if (owner == Possession.Free && mode == Mode.Duel && diveAge <= 0 && !kicking)
            {
                for (int i=0;i<9;i++)
                    if (i!=4 && Input.GetKeyDown(aimKeys[i])) StartDive(i%3-1,1-i/3);
                if (Input.GetKeyDown(KeyCode.Space)) StartDive(moveInput.x < -.1f?-1:moveInput.x>.1f?1:0,0);
            }
            UpdateCamera(false);
        }

        void QueueKick(float power)
        {
            if (kicking || owner!=Possession.Player) return;
            charging=false; kicking=true; kickPower=power;
            kickTechnique=technique; kickCol=aimCol; kickRow=aimRow;
            releaseTimer=0;
            player.FaceField(false);
        }

        void StartDive(int direction, int height)
        {
            diveDir=direction; diveHeight=height;
            diveVector=new Vector3(direction==0?0:direction,0,direction==0?.5f:.12f);
            diveAge=.001f; player.BeginDive(direction,height);
        }

        void FixedUpdate()
        {
            if (ball==null || finished) return;
            float dt=Time.fixedDeltaTime;
            catchCooldown=Mathf.Max(0,catchCooldown-dt);
            holdAge+=dt;
            bool holding=owner==Possession.Player;
            if (owner==Possession.Goal)
            {
                player.Move(Vector3.zero,dt,false,-1);
                if (mode==Mode.Duel) rival.Move(Vector3.zero,dt,false,1);
                if ((resetTimer-=dt)<=0)
                {
                    if (mode==Mode.Duel && (us>=3||them>=3)) { finished=true; notice=us>=3?"VICTORIA":"DERROTA"; return; }
                    RestartPossession(mode==Mode.Practice||notice=="GOL DEL RIVAL");
                }
                return;
            }
            if (diveAge>0)
            {
                diveAge+=dt;
                player.Dive(diveVector,diveHeight,diveAge,dt,-1);
                if (diveAge>=.95f) { diveAge=0; player.EndDive(); }
            }
            else
            {
                player.Move(kicking?moveInput*.42f:moveInput,dt,holding,-1);
                if (kicking) player.FaceField(false);
            }
            if (mode==Mode.Duel) UpdateRival(dt);

            if (holding)
            {
                if (kicking)
                {
                    releaseTimer+=dt;
                    float release=kickTechnique==1?.18f:.24f;
                    float contact=kickTechnique==1?.52f:kickTechnique==3?.46f:.48f;
                    player.KickPose(kickTechnique,releaseTimer,contact);
                    if (releaseTimer>=release && releaseTimer<contact)
                    {
                        // The drop is visual and timed; the ball stays linked to
                        // the kicking motion until actual release at contact.
                        float u=Mathf.InverseLerp(release,contact,releaseTimer);
                        ball.MovePosition(player.DropPoint(kickTechnique,u));
                    }
                    else if (releaseTimer<release) ball.MovePosition(player.Grip);
                    if (releaseTimer>=contact)
                    {
                        Vector3 from=player.DropPoint(kickTechnique,1);
                        Vector3 target=AimTarget(kickCol,kickRow,true);
                        from.z=Mathf.Min(from.z,-.15f); // Contact must remain in the player's half.
                        Launch(from,target,kickTechnique,kickPower);
                        lastSpeed=ball.linearVelocity.magnitude*3.6f; attempts++;
                        kicking=false; player.FinishKick(); catchCooldown=.38f;
                    }
                }
                else ball.MovePosition(player.Grip);
                return;
            }
            if (owner==Possession.Rival)
            {
                ball.MovePosition(rival.Grip);
                if (holdAge>1.15f)
                {
                    float tx=player.Position.x>0?-2.7f:2.7f;
                    Launch(new Vector3(rival.Grip.x,rival.Grip.y,Mathf.Max(.15f,rival.Grip.z)),new Vector3(tx,.65f,-HalfLength),holdAge>1.5f?2:0,.65f);
                    catchCooldown=.32f;
                }
                return;
            }
            if (owner!=Possession.Free) return;

            // Score on crossing the goal line, not on contacting a net.
            Vector3 p=ball.position;
            if (previousBall.z<HalfLength && p.z>=HalfLength && InGoal(p,previousBall,HalfLength))
            { us++; Score("¡GOL!"); return; }
            if (previousBall.z>-HalfLength && p.z<=-HalfLength && InGoal(p,previousBall,-HalfLength))
            { if(mode==Mode.Duel)them++; Score("GOL DEL RIVAL"); return; }
            previousBall=p;
            if (catchCooldown<=0)
            {
                float speed=ball.linearVelocity.magnitude;
                if (player.TryReach(p,speed,Input.GetKey(KeyCode.S),diveAge>0,out bool grab))
                {
                    if (grab) { SetOwner(Possession.Player); player.EndDive(); diveAge=0; }
                    else Deflect(player,true);
                    return;
                }
                if (mode==Mode.Duel && rival.TryReach(p,speed,true,false,out grab))
                {
                    if (grab) SetOwner(Possession.Rival); else Deflect(rival,false);
                    return;
                }
            }
            // Practice restarts only when a shot ends; duel retains rebounds.
            if (mode==Mode.Practice && (holdAge>5.2f || (holdAge>1.7f && ball.linearVelocity.magnitude<.7f)))
                RestartPossession(true);
            else if (p.y < -2 || Mathf.Abs(p.x)>HalfWidth+3 || Mathf.Abs(p.z)>HalfLength+4)
            { ball.position=new Vector3(Mathf.Clamp(p.x,-4,4),.13f,Mathf.Clamp(p.z,-12,12)); ball.linearVelocity=Vector3.zero; previousBall=ball.position; }
        }

        void UpdateRival(float dt)
        {
            Vector3 target=rival.Position;
            if (owner==Possession.Rival)
                target=new Vector3(Mathf.Clamp(player.Position.x*.5f,-2.5f,2.5f),0,2.4f);
            else if (owner==Possession.Free && ball.position.z>0)
                target=new Vector3(Mathf.Clamp(ball.position.x,-4,4),0,Mathf.Clamp(ball.position.z,.55f,HalfLength-.5f));
            else target=new Vector3(Mathf.Clamp(player.Position.x*.36f,-2.2f,2.2f),0,HalfLength-1.25f);
            Vector3 input=Vector3.ClampMagnitude((target-rival.Position)*1.5f,1);
            rival.Move(input,dt,owner==Possession.Rival,1);
            if(owner==Possession.Rival) rival.FaceField(true);
        }

        static bool InGoal(Vector3 now,Vector3 before,float z)
        {
            float t=Mathf.InverseLerp(before.z,now.z,z);
            Vector3 cross=Vector3.Lerp(before,now,t);
            return Mathf.Abs(cross.x)<GoalHalf-.11f && cross.y>.02f && cross.y<GoalHeight-.11f;
        }
        void Score(string msg) { owner=Possession.Goal; notice=msg; resetTimer=1.15f; }

        void Deflect(KeeperRig keeper,bool ours)
        {
            Vector3 away=ball.position-(keeper.Position+Vector3.up*.9f);
            away.y=Mathf.Max(.18f,away.y); away.z=ours?Mathf.Abs(away.z)+.25f:-Mathf.Abs(away.z)-.25f;
            ball.linearVelocity=away.normalized*Mathf.Clamp(ball.linearVelocity.magnitude*.56f,3,15);
            catchCooldown=.23f;
        }

        Vector3 AimTarget(int col,int row,bool ours) => new Vector3((col-1)*2.85f, 2.08f-row*.87f, ours?HalfLength:-HalfLength);

        void Launch(Vector3 from,Vector3 target,int style,float power)
        {
            // Distinct arcs, true rigidbody motion after contact.
            from.y=Mathf.Max(.13f,from.y);
            from.z=Mathf.Clamp(from.z,-HalfLength+.15f,HalfLength-.15f);
            Vector3 delta=target-from;
            float range=new Vector2(delta.x,delta.z).magnitude;
            float pace=style==2?Mathf.Lerp(9,15,power):style==3?Mathf.Lerp(18,29,power):style==1?Mathf.Lerp(15,24,power):Mathf.Lerp(13,21,power);
            float flight=Mathf.Clamp(range/pace,.28f,2.4f);
            SetOwner(Possession.Free);
            ball.position=from;
            previousBall=from;
            ball.linearVelocity=new Vector3(delta.x/flight,(delta.y+.5f*9.81f*flight*flight)/flight,delta.z/flight);
            ball.angularVelocity=new Vector3(style==1?18:style==2?-13:8,style==3?12:0,0);
            holdAge=0;
        }

        void UpdateCamera(bool snap)
        {
            if (matchCamera==null||player==null) return;
            Vector3 p=player.Position;
            Vector3 target=new Vector3(p.x*.60f,4.4f,Mathf.Clamp(p.z-6.2f,-19f,-3.2f));
            matchCamera.transform.position=snap?target:Vector3.Lerp(matchCamera.transform.position,target,1-Mathf.Exp(-Time.deltaTime*6));
            matchCamera.transform.LookAt(new Vector3(p.x*.25f,.95f,Mathf.Min(9,p.z+8.5f)));
        }

        void OnGUI()
        {
            if(player==null)return;
            if(titleStyle==null)
            {
                titleStyle=new GUIStyle(GUI.skin.label){fontSize=22,fontStyle=FontStyle.Bold,alignment=TextAnchor.MiddleCenter};
                labelStyle=new GUIStyle(GUI.skin.label){fontSize=14,fontStyle=FontStyle.Bold,wordWrap=true};
                smallStyle=new GUIStyle(GUI.skin.label){fontSize=11,wordWrap=true};
                selectedStyle=new GUIStyle(labelStyle){alignment=TextAnchor.MiddleCenter};
            }
            // The two side panels use the camera's reserved black margins.
            float w=Screen.width,h=Screen.height,side=Mathf.Clamp(w*.14f,92,190);
            matchCamera.rect=new Rect(side/w,0,Mathf.Max(.1f,1-2*side/w),1);
            GUI.Box(new Rect(0,0,side,h),"");
            GUI.Box(new Rect(w-side,0,side,h),"");
            GUI.Label(new Rect(10,12,side-20,48),"MOTION KEEPER 3D\n"+Version,labelStyle);
            GUI.Label(new Rect(10,78,side-20,30),mode==Mode.Practice?"PRÁCTICA":"GK VS GK",labelStyle);
            GUI.Label(new Rect(10,112,side-20,50),mode==Mode.Practice?attempts+" intentos":us+" : "+them,titleStyle);
            GUI.Label(new Rect(10,172,side-20,26),"PUNTERÍA",smallStyle);
            float cell=(side-24)/3;
            for(int i=0;i<9;i++)
            {
                Rect r=new Rect(12+i%3*cell,204+i/3*cell,cell-2,cell-2);
                GUI.color=owner==Possession.Player && i==aimRow*3+aimCol?new Color(.84f,1,.40f):Color.white;
                GUI.Box(r,"");GUI.Label(r,"QWEASDZXC"[i].ToString(),selectedStyle);
            }
            GUI.color=Color.white;
            GUI.Label(new Rect(10,Mathf.Min(h-100,216+3*cell),side-20,90),"F1 Práctica\nF2 GK vs GK\nR Reiniciar",smallStyle);
            float right=w-side+10;
            GUI.Label(new Rect(right,18,side-20,28),"TIPO DE GOLPEO",smallStyle);
            for(int i=0;i<4;i++)
            {
                GUI.color=i==technique?new Color(.84f,1,.4f):Color.white;
                GUI.Label(new Rect(right,50+i*46,side-20,45),(i+1)+"  "+names[i],labelStyle);
            }
            GUI.color=Color.white;
            GUI.Label(new Rect(right,238,side-20,28),"POTENCIA "+Mathf.RoundToInt((charging?charge:kicking?kickPower:0)*100)+"%",smallStyle);
            GUI.Box(new Rect(right,270,side-20,10),"");
            GUI.color=new Color(.84f,1,.4f);GUI.DrawTexture(new Rect(right,270,(side-20)*(charging?charge:kicking?kickPower:0),10),Texture2D.whiteTexture);GUI.color=Color.white;
            GUI.Label(new Rect(right,290,side-20,65),"Mantén ESPACIO\ny suelta",smallStyle);
            if(lastSpeed>0)GUI.Label(new Rect(right,352,side-20,44),Mathf.RoundToInt(lastSpeed)+" km/h",labelStyle);
            GUI.Label(new Rect(right,h-80,side-20,70),"Flechas: mover\nQWE/ASD/ZXC: apuntar\nSin balón: estirada",smallStyle);
            if(owner==Possession.Goal||finished)GUI.Label(new Rect(side,h*.14f,w-2*side,50),notice,titleStyle);
        }
    }
}
