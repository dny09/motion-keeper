using UnityEngine;

namespace MotionKeeper3D
{
    // First native 3D playable prototype. All measurements are in metres.
    public sealed partial class MotionKeeperGame : MonoBehaviour
    {
        public const float HalfWidth = 4.5f, HalfLength = 13f, GoalHalf = 3.66f, GoalHeight = 2.44f;
        public const string Version = "0.1.0";
        private enum Mode { Practice, Duel, FreeKick, Machine }
        private enum Possession { Player, Rival, Free, Goal, Setup, Clearance }
        private enum CameraView { Behind, SideField, SideFollow }
        private Mode mode = Mode.Practice;
        private Possession owner;
        private KeeperRig player, rival;
        private Rigidbody ball;
        private TrailRenderer ballTrail;
        private Camera matchCamera;
        private int technique, aimCol = 1, aimRow = 1, us, them, attempts, zoomPercent = 100;
        private float charge, holdAge, releaseTimer, resetTimer, diveAge, catchCooldown, recoveryTimer;
        private bool charging, kicking, finished;
        private float kickPower, lastSpeed;
        private int kickTechnique, kickCol, kickRow;
        private Vector3 moveInput, previousBall;
        private Vector3 touchMoveInput;
        private bool touchMode, touchShootPressed, touchShootReleased;
        private CameraView cameraView;
        private Vector3 followFocus, followVelocity;
        private float followDistance, distanceVelocity;
        private int touchShootFinger = -1, cameraFinger = -1;
        private float cameraPitch, dragStartPitch, dragStartY, pitchLabelUntil;
        private Vector3 catchOffset;
        private Vector2 gestureStart, gestureDelta;
        private bool gestureAttack, gestureUsed;
        private float gesturePower;
        private int bufferedSave=-1;
        private const float DiveLead=KeeperRig.ContactTime;
        private bool followSaveHint;
        private float diveRate=1f;
        private string notice = "";
        private GUIStyle titleStyle, labelStyle, smallStyle, selectedStyle;
        private readonly string[] names = { "LATERAL CONTROLADO", "BOTE PRONTO", "FRONTAL BOMBEADO", "LATERAL TENDIDO" };
        private readonly KeyCode[] aimKeys = { KeyCode.Q, KeyCode.W, KeyCode.E, KeyCode.A, KeyCode.S, KeyCode.D, KeyCode.Z, KeyCode.X, KeyCode.C };
        private readonly KeyCode[] techKeys = { KeyCode.Alpha1, KeyCode.Alpha2, KeyCode.Alpha3, KeyCode.Alpha4 };

        void Start()
        {
            touchMode = Application.isMobilePlatform;
            Application.targetFrameRate = 60;
            Time.fixedDeltaTime = .01f;
            PitchBuilder.Create();
            player = KeeperRig.Create("Portero", new Color(.98f,.38f,.08f), new Color(.10f,.14f,.20f));
            rival = KeeperRig.Create("Rival", new Color(.16f,.57f,.91f), new Color(.10f,.16f,.26f));
            ball = PitchBuilder.CreateBall();
            ballTrail = ball.gameObject.AddComponent<TrailRenderer>();
            ballTrail.sharedMaterial = new Material(Resources.Load<Shader>("BallTrail"));
            ballTrail.emitting = false;
            ballTrail.time = .22f;
            ballTrail.minVertexDistance = .045f;
            ballTrail.startWidth = .26f;
            ballTrail.endWidth = .02f;
            ballTrail.numCornerVertices = 3;
            ballTrail.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            ballTrail.receiveShadows = false;
            matchCamera = new GameObject("Camara 3D").AddComponent<Camera>();
            matchCamera.tag = "MainCamera";
            matchCamera.fieldOfView = 68f;
            matchCamera.nearClipPlane = .05f;
            matchCamera.farClipPlane = 100f;
            matchCamera.backgroundColor = new Color(.055f,.105f,.17f);
            matchCamera.clearFlags = CameraClearFlags.SolidColor;
            ResetMatch(Mode.Practice);
            UpdateCamera(true);
            // Optional scenery must not prevent the match and camera from starting.
            PitchBuilder.CreateNightScene();
            matchCamera.clearFlags = CameraClearFlags.Skybox;
            InitSession();
        }

        void ResetMatch(Mode next)
        {
            if(next==Mode.Duel || next==Mode.Practice) MKInput(31);
            if(mode!=next)zoomPercent=100;
            mode = next; if(mode!=Mode.Duel) level=Mathf.Min(level,2); us = them = attempts = 0; lastSpeed = 0; finished = false;
            rival.gameObject.SetActive(mode == Mode.Duel);
            player.ResetAt(new Vector3(0,0,-HalfLength+1.3f), 0);
            rival.ResetAt(new Vector3(0,0,HalfLength-1.3f), 180);
            RestartPossession(true);
            ResetSession();
            notice = mode == Mode.Practice ? "PRÁCTICA DE DESPEJES" : "PRIMERO A TRES GOLES";
        }

        void RestartPossession(bool ours)
        {
            rival.EndDive();
            rivalDiveAge=0;
            kicking = charging = false;
            charge = releaseTimer = diveAge = resetTimer = recoveryTimer = 0;
            catchCooldown = .12f; holdAge = 0;
            SetOwner(ours ? Possession.Player : Possession.Rival);
        }

        void SetOwner(Possession next,bool caught=false)
        {
            ClearRebound();
            saveZone=-1; grabUntil=0;
            touchShootFinger=-1;
            bufferedSave=-1;
            followSaveHint=false;
            Time.timeScale=1f;
            ballTrail.emitting = false;
            ballTrail.Clear();
            owner = next; holdAge = 0;
            if(next==Possession.Rival)
            {
                rivalRelease=Random.Range(.95f,1.52f)-level*.14f;
                rivalStyle=Random.value<.28f ? 3 : Random.Range(0,2);
                rivalPower=Random.Range(.45f,.70f)+level*.095f;
            }
            else if(next==Possession.Free)
            {
                rivalReadDelay=Random.Range(.26f,.40f)-level*.067f;
                rivalError=Random.Range(-1f,1f)*(.53f-level*.14f);
            }
            bool held = next == Possession.Player || next == Possession.Rival;
            if (held)
            {
                if (!ball.isKinematic) { ball.linearVelocity = Vector3.zero; ball.angularVelocity = Vector3.zero; }
                ball.isKinematic = true; ball.detectCollisions = false;
                Vector3 grip = (next == Possession.Player ? player : rival).Grip;
                catchOffset = caught ? ball.position-grip : Vector3.zero;
                if(!caught) ball.position = grip;
                previousBall = ball.position;
            }
            else
            {
                ball.isKinematic = false; ball.detectCollisions = true;
                previousBall = ball.position;
            }
        }

        Vector3 HeldPosition(KeeperRig keeper)
        {
            float settle=Mathf.SmoothStep(0,1,Mathf.Clamp01(holdAge/.12f));
            Vector3 point=keeper.Grip+catchOffset*(1-settle);
            point.y=Mathf.Max(.11f,point.y);
            return point;
        }

        readonly TouchJoystick joystick = new TouchJoystick();
        GUIStyle mobileText;

        int saveZone = -1;
        int touchSave = -1;
        bool tapAssist;
        float grabUntil, saveETA, saveOffset, saveX, saveHeight;

        // Predict the crossing at the defender, not the intended target at the goal.
        int PredictSave()
        {
            if(!Defending || owner!=Possession.Free || diveAge>0 || finished) return -1;
            if(!PredictCrossing(player.Position.z+.25f,-1,out Vector3 hit,out saveETA)) return -1;
            float dx=hit.x-player.Position.x;
            saveX=dx;
            saveHeight=hit.y;
            saveOffset=Mathf.Abs(dx);
            int column=dx<-.43f ? 0 : dx>.43f ? 2 : 1;
            int row=hit.y>1.40f ? 0 : hit.y<.72f ? 2 : 1;
            return row*3+column;
        }

        bool PredictCrossing(float plane,int direction,out Vector3 hit,out float eta)
        {
            hit=Vector3.zero;
            eta=0;
            Vector3 p=ball.position, v=ball.linearVelocity;
            if(v.z*direction<=1f || (plane-p.z)*direction<=0) return false;
            float dt=Time.fixedDeltaTime;
            float damping=1f-ball.linearDamping*dt;
            Vector3 gravityStep=Physics.gravity*dt;
            float threshold=Physics.bounceThreshold;
            float bounce=ball.GetComponent<SphereCollider>().sharedMaterial.bounciness;
            for(float t=0;t<1.6f;t+=dt)
            {
                Vector3 prev=p;
                v=(v+gravityStep+Vector3.right*((wind+curve)*dt))*damping;
                p+=v*dt;
                if(p.y<.11f && v.y<0)
                {
                    p.y=.11f;
                    v.y=v.y < -threshold ? -v.y*bounce : 0;
                }
                if(Mathf.Abs(p.x)>HalfWidth-.11f && p.y<.81f && p.x*v.x>0)
                {
                    p.x=Mathf.Sign(p.x)*(HalfWidth-.11f);
                    v.x*=-bounce;
                }
                if((plane-p.z)*direction>0) continue;
                float fraction=Mathf.InverseLerp(prev.z,p.z,plane);
                hit=Vector3.Lerp(prev,p,fraction);
                eta=t+dt*fraction;
                return true;
            }
            return false;
        }

        void DrawSaveHint(float width,float height,Color lime,Color ink)
        {
            if(CanRecover || (pursuit>0 && saveZone<0))
            {
                Rect rebound=new Rect(width*.5f-150,height-88,300,64);
                TouchLayout.Round(rebound,CanRecover?lime:ink,16);
                GUI.color=CanRecover?ink:lime;
                GUI.Label(rebound,CanRecover ? (touchMode?"TOCA PARA IR AL REBOTE":"ESPACIO  ·  IR AL REBOTE") :
                    (quickRise?"LEVANTÁNDOSE":"A POR EL REBOTE"),selectedStyle);
                GUI.color=Color.white;
                if(CanRecover) Panel(new Rect(rebound.x+15,rebound.y+53,270*reboundWindow/1.1f,4),ink);
                return;
            }
            if(diveAge>0)
            {
                float remaining=Mathf.Max(0,player.DiveDuration-diveAge);
                if(quickRise && diveAge>=player.LandingTime) remaining/=RiseRate;
                float recovery=Mathf.InverseLerp(player.LandingTime,player.DiveDuration,diveAge);
                Rect badge=new Rect(width*.5f-118,height-74,236,50);
                TouchLayout.Round(badge,ink,14);
                string text=diveAge<player.LandingTime ? player.DiveLabel :
                    "LEVANTARSE   "+remaining.ToString("0.0")+" s";
                GUI.Label(new Rect(badge.x,badge.y+2,badge.width,35),text,selectedStyle);
                Panel(new Rect(badge.x+14,badge.y+37,208,5),Color.gray);
                Panel(new Rect(badge.x+14,badge.y+37,208*recovery,5),lime);
                return;
            }
            if(saveZone<0) return;
            string side=saveZone%3==0 ? "IZQUIERDA" : saveZone%3==2 ? "DERECHA" : "CENTRO";
            string level=saveZone<3 ? "ALTO" : saveZone<6 ? "MEDIO" : "BAJO";
            string action=saveZone==4 ? "ATRAPA" : side+"  /  "+level;
            bool ready=NeedsCorrection || (bufferedSave<0 && Time.time>=grabUntil);
            string cue=NeedsCorrection ? "CORRIGE" : ready ? "ATAJA" : "LISTO";
            string key=ready || NeedsCorrection ? (touchMode ? "TOCA" : "ESPACIO") : "OK";
            Rect box=new Rect(width*.5f-150,height-88,300,64);
            TouchLayout.Round(box,ink,16);
            for(int i=0;i<9;i++)
                TouchLayout.Disc(new Vector2(box.x+17+i%3*16,box.y+16+i/3*16),
                    i==saveZone?7:3,i==saveZone?lime:Color.gray);
            GUI.Label(new Rect(box.x+55,box.y+6,156,26),action,selectedStyle);
            GUI.color=NeedsCorrection ? new Color(1,.61f,.24f) : ready ? lime : Color.white;
            GUI.Label(new Rect(box.x+55,box.y+30,156,26),cue,selectedStyle);
            GUI.color=Color.white;
            Rect button=new Rect(box.x+211,box.y+9,80,46);
            TouchLayout.Round(button,ready ? lime : new Color(.53f,.85f,.92f),11);
            GUI.color=ink;
            GUI.Label(button,key,selectedStyle);
            GUI.color=Color.white;
            if(bufferedSave>=0)
                Panel(new Rect(box.x+16,box.yMax-5,268*Mathf.Clamp01((saveETA-DiveLead)/(1.6f-DiveLead)),3),lime);
        }

        // Only a finger that starts on the open pitch can adjust elevation.
        void ReadCameraDrag(TouchLayout layout)
        {
            Rect field = new Rect(272,80,layout.width*.60f-272,layout.height-180);
            for (int i=0;i<Input.touchCount;i++)
            {
                Touch finger=Input.GetTouch(i);
                if (finger.phase==TouchPhase.Ended || finger.phase==TouchPhase.Canceled) continue;
                Vector2 pos=layout.Position(finger);
                if (cameraFinger<0 && finger.phase==TouchPhase.Began && field.Contains(pos))
                {
                    cameraFinger=finger.fingerId;
                    dragStartY=pos.y;
                    dragStartPitch=cameraPitch;
                }
                if (finger.fingerId!=cameraFinger) continue;
                float delta=dragStartY-pos.y;
                if (Mathf.Abs(delta)>6 || cameraPitch!=dragStartPitch)
                {
                    cameraPitch=Mathf.Clamp(dragStartPitch+delta*.12f,-9f,32f);
                    pitchLabelUntil=Time.unscaledTime+.65f;
                }
                return;
            }
            cameraFinger=-1;
        }

        static int GestureZone(Vector2 delta)
        {
            // Screen coordinates grow downward. Split the stroke into eight sectors.
            float cutoff=delta.magnitude*.3826834f;
            int col=Mathf.Abs(delta.x)<cutoff ? 1 : delta.x<0 ? 0 : 2;
            int row=Mathf.Abs(delta.y)<cutoff ? 1 : delta.y<0 ? 0 : 2;
            return row*3+col;
        }

        void ReadTouchControls()
        {
            var layout = new TouchLayout(Screen.safeArea);
            touchSave=-1;
            tapAssist=false;
            gesturePower=0;
            Rect actionArea=new Rect(layout.width*.60f,80,layout.width*.40f-208,layout.height-180);
            ReadCameraDrag(layout);
            joystick.Read(layout);
            touchMoveInput = joystick.Movement;
            touchShootPressed = touchShootReleased = false;
            bool shotActive = false;
            for (int i = 0; i < Input.touchCount; i++)
            {
                Touch finger = Input.GetTouch(i);
                Vector2 pos = layout.Position(finger);
                if (finger.phase == TouchPhase.Began)
                {
                    bool onButton=Vector2.Distance(pos,layout.Shot)<=TouchLayout.ShotRadius;
                    bool onHint=new Rect(layout.width*.5f-150,layout.height-88,300,64).Contains(pos);
                    if(CanRecover && (onHint || onButton || actionArea.Contains(pos)))
                    {
                        reboundTap=true;
                        continue;
                    }
                    if (saveZone>=0 && onHint)
                    {
                        touchSave=saveZone;
                        tapAssist=true;
                    }
                    if (touchShootFinger<0 && diveAge<=0 && !kicking && (owner!=Possession.Player || recoveryTimer<=0) &&
                        (owner==Possession.Player || (Defending && owner==Possession.Free)) &&
                        (onButton || actionArea.Contains(pos)) && touchSave<0)
                    {
                        touchShootFinger=finger.fingerId;
                        gestureStart=pos;
                        gestureDelta=Vector2.zero;
                        gestureUsed=false;
                        gestureAttack=owner==Possession.Player;
                        touchShootPressed=gestureAttack;
                    }
                    for (int aim = 0; aim < 9; aim++)
                        if (layout.Aim(aim).Contains(pos))
                        {
                            if(saveZone>=0) touchSave=aim;
                            else { aimCol=aim%3; aimRow=aim/3; }
                        }
                    for (int style = 0; style < 4; style++)
                        if (layout.Style(style).Contains(pos)) technique = style;
                    if (layout.Practice.Contains(pos)) { OpenSession(); return; }
                    if (layout.Duel.Contains(pos)) ResetMatch(Mode.Duel);
                    if (layout.Camera.Contains(pos)) ToggleCamera();
                    if (layout.Minus.Contains(pos)) AdjustZoom(-10);
                    if (layout.Plus.Contains(pos)) AdjustZoom(10);
                }
                if (finger.fingerId != touchShootFinger) continue;
                if (finger.phase==TouchPhase.Canceled) { charging=false; continue; }
                bool released=finger.phase==TouchPhase.Ended;
                shotActive=!released;
                gestureDelta=pos-gestureStart;
                float length=gestureDelta.magnitude;
                if(gestureAttack)
                {
                    if(length>=18)
                    {
                        int zone=GestureZone(gestureDelta);
                        aimCol=zone%3;
                        aimRow=zone/3;
                        gesturePower=Mathf.Clamp01(length/145f);
                    }
                    touchShootReleased=released;
                }
                else if(diveAge<=0 && ((!gestureUsed && (length>=40 || released)) ||
                    (gestureUsed && bufferedSave>=0 && length>=40 && GestureZone(gestureDelta)!=bufferedSave)))
                {
                    // A second direction can replace the first until takeoff.
                    tapAssist=length<18 && saveZone>=0;
                    touchSave=length>=18 ? GestureZone(gestureDelta) : saveZone;
                    if(touchSave<0) touchSave=4;
                    gestureUsed=true;
                }
            }
            if (!shotActive)
            {
                if (touchShootFinger >= 0 && !touchShootReleased) charging = false;
                touchShootFinger = -1;
            }
        }

        void DrawTouchControls(Color lime, Color ink)
        {
            var layout = new TouchLayout(Screen.safeArea);
            GUI.matrix = Matrix4x4.TRS(layout.origin,Quaternion.identity,Vector3.one*layout.scale);
            if (mobileText == null) mobileText = new GUIStyle(selectedStyle){fontSize=18};
            Color dark = new Color(.025f,.08f,.11f,.78f);
            float mid = layout.width*.5f;
            void Tile(Rect rect, string label, bool active = false)
            {
                TouchLayout.Round(rect,active ? lime : dark,14);
                GUI.color = active ? ink : Color.white;
                GUI.Label(rect,label,mobileText);
                GUI.color = Color.white;
            }
            Tile(layout.Practice,"SESIÓN");
            Tile(layout.Duel,"GK VS GK",mode==Mode.Duel);
            Tile(new Rect(mid-130,12,212,56),Training ? saves+" PARADAS / "+shots : mode==Mode.Practice ? "TIROS  "+onTarget+" / "+attempts : us+"   :   "+them);
            Tile(layout.Camera,CameraButtonLabel());
            Tile(layout.Minus,"-");
            Tile(new Rect(layout.width-141,12,66,56),zoomPercent+"%");
            Tile(layout.Plus,"+");
            if (Time.unscaledTime<pitchLabelUntil && !finished && owner!=Possession.Goal)
                Tile(new Rect(mid-98,82,196,40),"ALTURA  "+Mathf.RoundToInt(cameraPitch).ToString("+0;-0;0")+"°");

            Tile(new Rect(16,80,184,206),"");
            GUI.Label(new Rect(16,81,184,30),saveZone>=0?"ATAJA":"APUNTA",mobileText);
            for (int i=0;i<9;i++)
            {
                Rect cell = layout.Aim(i);
                bool selected = i==(saveZone>=0 ? saveZone : aimRow*3+aimCol);
                TouchLayout.Round(new Rect(cell.x+2,cell.y+2,56,52),new Color(1,1,1,.13f),9);
                TouchLayout.Disc(cell.center,selected ? 14 : 6,selected ? lime : Color.white);
                if(selected) TouchLayout.Disc(cell.center,6,ink);
            }
            for (int i=0;i<4;i++) Tile(layout.Style(i),names[i],i==technique);
            joystick.Draw(layout.Stick,lime);
            DrawSaveHint(layout.width,layout.height,lime,ink);

            float power = charging ? Mathf.Max(charge,gesturePower) : kicking ? kickPower : 0;
            Vector2 shot = layout.Shot;
            bool attack = owner==Possession.Player;
            bool prompt=CanRecover || NeedsCorrection || (saveZone>=0 && bufferedSave<0 && Time.time>=grabUntil);
            TouchLayout.Disc(shot,TouchLayout.ShotRadius,lime);
            TouchLayout.Disc(shot,TouchLayout.ShotRadius-5,charging || prompt ? lime : ink);
            GUI.color = charging || prompt ? ink : Color.white;
            GUI.Label(new Rect(shot.x-78,shot.y-45,156,90), charging ? "SUELTA\n"+Mathf.RoundToInt(power*100)+"%" :
                CanRecover ? "TOCA PARA\nRECUPERAR" : NeedsCorrection ? "CORRIGE\nO TOCA" :
                pursuit>0 && saveZone<0 ? "REBOTE" : diveAge>0 ? (attack ? "BALÓN SEGURO" : player.DiveLabel) :
                prompt ? "TOCA PARA\nATAJAR" : saveZone>=0 ? "LISTO" :
                attack ? "DESLIZA\nY SUELTA" : "DESLIZA\nPARA ATAJAR",mobileText);
            GUI.color = Color.white;
            if(touchShootFinger>=0 && gestureDelta.magnitude>=18)
            {
                Vector2 tip=shot+gestureDelta.normalized*73;
                TouchLayout.Disc(tip,15,ink);
                TouchLayout.Disc(tip,10,lime);
            }
            if (charging || kicking)
            {
                Rect bar = new Rect(shot.x-86,shot.y-107,172,10);
                TouchLayout.Round(bar,dark,5);
                Panel(new Rect(bar.x,bar.y,bar.width*power,bar.height),lime);
                if (technique==3) Tile(new Rect(shot.x-96,shot.y-151,192,38),"PRECISIÓN "+Mathf.RoundToInt(100-45*power*power)+"%");
            }
            else if (lastSpeed>0) Tile(new Rect(shot.x-74,shot.y-142,148,40),Mathf.RoundToInt(lastSpeed)+" km/h");
            if(mode==Mode.Practice && fastestPunt>0) GUI.Label(new Rect(shot.x-90,shot.y-169,180,26),"MEJOR  "+fastestPunt+" km/h",selectedStyle);
            if(Training) DrawTraining(layout.width,layout.height,ink,lime);
            else if(finished) DrawDuelResult(layout.width,layout.height,ink);
            else if (owner==Possession.Goal) Tile(new Rect(mid-165,86,330,56),notice,true);
        }

        void LateUpdate()
        {
            // Stop adding points on slow rolls. Existing points fade out naturally.
            ballTrail.emitting = (owner==Possession.Free || owner==Possession.Clearance) && ball.linearVelocity.sqrMagnitude>9f;
        }

        void OnDisable()
        {
            Time.timeScale=1f;
        }

        void Update()
        {
            PollControls();
            if(Input.GetKeyDown(KeyCode.P) || Input.GetKeyDown(KeyCode.Escape))
            {
                if(sessionOpen) CloseSession(); else OpenSession();
                return;
            }
            if(sessionOpen) return;
            saveZone=PredictSave();
            // Give the player extra real time without changing the shot's physics.
            bool reacting=saveZone>=0 && (bufferedSave<0 || NeedsCorrection) && Time.time>=grabUntil;
            Time.timeScale=ReactionScale(reactionMode,saveETA,reacting);
            reboundTap=false;
            if(Input.touchCount>0)touchMode=true;
            if (touchMode) ReadTouchControls();
            if(sessionOpen) return;
            if (Input.GetKeyDown(KeyCode.F3)) ResetMatch(Mode.FreeKick);
            if (Input.GetKeyDown(KeyCode.F4)) ResetMatch(Mode.Machine);
            if (Input.GetKeyDown(KeyCode.F1)) ResetMatch(Mode.Practice);
            if (Input.GetKeyDown(KeyCode.F2)) ResetMatch(Mode.Duel);
            if (Input.GetKeyDown(KeyCode.R)) ResetMatch(mode);
            if (Input.GetKeyDown(KeyCode.V)) ToggleCamera();
            if (Input.GetKeyDown(KeyCode.Minus)||Input.GetKeyDown(KeyCode.KeypadMinus))AdjustZoom(-10);
            if (Input.GetKeyDown(KeyCode.Plus)||Input.GetKeyDown(KeyCode.Equals)||Input.GetKeyDown(KeyCode.KeypadPlus))AdjustZoom(10);
            if (finished) { UpdateCamera(false); return; }
            moveInput = new Vector3(
                (Input.GetKey(KeyCode.RightArrow)?1:0)-(Input.GetKey(KeyCode.LeftArrow)?1:0),
                0, (Input.GetKey(KeyCode.UpArrow)?1:0)-(Input.GetKey(KeyCode.DownArrow)?1:0));
            moveInput = Vector3.ClampMagnitude(moveInput+touchMoveInput+extraMove,1);
            if(cameraView!=CameraView.Behind)
            {
                Vector3 right=Vector3.ProjectOnPlane(matchCamera.transform.right,Vector3.up).normalized;
                Vector3 up=Vector3.ProjectOnPlane(matchCamera.transform.up,Vector3.up).normalized;
                if(right.sqrMagnitude>.01f&&up.sqrMagnitude>.01f)
                    moveInput=Vector3.ClampMagnitude(right*moveInput.x+up*moveInput.z,1);
            }
            for (int i=0;i<4;i++) if (Input.GetKeyDown(techKeys[i])) technique=i;
            if(CanRecover && (reboundTap || Input.GetKeyDown(KeyCode.Space) || padPressed))
            {
                RequestRecovery();
                UpdateCamera(false);
                return;
            }
            if (owner == Possession.Player && diveAge<=0 && !kicking && recoveryTimer<=0)
            {
                for (int i=0;i<9;i++) if (Input.GetKeyDown(aimKeys[i])) { aimCol=i%3; aimRow=i/3; }
                if (Input.GetKeyDown(KeyCode.Space) || touchShootPressed || padPressed) { charging=true; charge=0; }
                if (charging) charge=Mathf.Clamp01(charge+Time.deltaTime/.85f);
                if (charging && (Input.GetKeyUp(KeyCode.Space) || touchShootReleased || padReleased)) QueueKick(Mathf.Max(gesturePower,Mathf.Max(.18f,charge)));
            }
            else if (owner == Possession.Free && Defending && diveAge <= 0 && !kicking)
            {
                int zone=touchSave>=0 ? touchSave : inputZone;
                bool assisted=tapAssist;
                if(Input.GetKeyDown(KeyCode.Space))
                {
                    assisted=saveZone>=0;
                    zone=assisted ? saveZone : aimRow*3+(moveInput.x<-.1f?0:moveInput.x>.1f?2:1);
                }
                for(int i=0;i<9;i++)
                    if (Input.GetKeyDown(aimKeys[i]) && (i!=4 || saveZone>=0))
                    {
                        zone=i;
                        assisted=false;
                    }
                if(zone>=0)
                {
                    if(Training && !reacted)
                    {
                        reacted=true;
                        reactionSum+=Time.unscaledTime-shotTime;
                        reactions++;
                    }
                    bufferedSave=zone;
                    followSaveHint=assisted;
                }
                if(bufferedSave>=0)
                {
                    if(saveZone<0 && zone<0) bufferedSave=-1;
                    else
                    {
                        int chosen=ResolveSave(bufferedSave,saveZone,followSaveHint,saveETA);
                        if(chosen>=0)
                        {
                            bool sameSide=saveZone>=0 && chosen%3==saveZone%3;
                            bufferedSave=-1;
                            if(chosen==4 && (!sameSide || (holdAge+saveETA>.60f && ball.linearVelocity.magnitude<18))) grabUntil=Time.time+.60f;
                            else StartDive(chosen%3-1,1-chosen/3);
                        }
                    }
                }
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
            bool aligned=saveZone>=0 && saveZone%3-1==direction;
            float offset=aligned?saveX:direction*2.55f;
            float target=aligned && height==1-saveZone/3 ? saveHeight : 1.12f+height*.89f;
            diveRate=aligned ? Mathf.Clamp(DiveLead/Mathf.Max(.1f,saveETA),1f,1.6f) : 1f;
            saveZone=bufferedSave=-1;
            ClearRebound();
            diveAge=.001f;
            player.BeginDive(offset,target,ball.linearVelocity.magnitude,aligned?holdAge+saveETA:1f);
        }

        void FixedUpdate()
        {
            if (ball==null || finished || sessionOpen) return;
            if(owner==Possession.Free || owner==Possession.Clearance)
                ball.AddForce(Vector3.right*(wind+curve),ForceMode.Acceleration);
            float dt=Time.fixedDeltaTime;
            catchCooldown=Mathf.Max(0,catchCooldown-dt);
            recoveryTimer=Mathf.Max(0,recoveryTimer-dt);
            reboundWindow=Mathf.Max(0,reboundWindow-dt);
            if(pursuit>0 && (moveInput.sqrMagnitude>.04f || saveZone>=0 || ball.position.z>=0)) pursuit=0;
            holdAge+=dt;
            bool holding=owner==Possession.Player;
            bool animating=diveAge>0;
            if (animating)
            {
                float diveStep=diveAge<DiveLead ? dt*diveRate : dt;
                diveStep=RecoveryStep(diveAge,player.LandingTime,quickRise,diveStep);
                diveAge+=diveStep;
                player.Dive(diveAge,diveStep,holding,holdAge);
                if (diveAge>=player.DiveDuration) { diveAge=0; quickRise=false; player.EndDive(); }
            }
            if (owner==Possession.Goal)
            {
                if(!animating) player.Move(Vector3.zero,dt,false,-1);
                if(rivalDiveAge>0) UpdateRival(dt);
                else if(mode==Mode.Duel) rival.Move(Vector3.zero,dt,false,1);
                if ((resetTimer-=dt)<=0)
                {
                    if (mode==Mode.Duel && (us>=3||them>=3)) { finished=true; notice=us>=3?"VICTORIA":"DERROTA"; return; }
                    if(Training) AdvanceSeries();
                    else RestartPossession(mode==Mode.Practice||notice=="GOL DEL RIVAL");
                }
                return;
            }
            if (!animating)
            {
                Vector3 movement=kicking?moveInput*.42f:recoveryTimer>0?moveInput*.55f:moveInput;
                if(pursuit>0)
                {
                    pursuit=Mathf.Max(0,pursuit-dt);
                    movement=ChaseRebound(player.Position,ball.position,ball.linearVelocity);
                    if(movement==Vector3.zero) pursuit=0;
                }
                if(bufferedSave>=0 && followSaveHint && saveZone>=0 && saveOffset>2.8f && movement.sqrMagnitude<.01f)
                    movement=Vector3.right*(saveZone%3-1);
                float shotIn=owner==Possession.Setup && tracking!=1 && tracking!=2 ? resetTimer :
                    owner==Possession.Rival && rivalDiveAge<=0 ? rivalRelease-holdAge : 10f;
                player.Move(movement,dt,holding,-1,ball.position,shotIn);
                if (kicking) player.FaceField(false);
            }
            if(owner==Possession.Setup)
            {
                if(tracking==1 || tracking==2) return;
                if((resetTimer-=dt)<=0) FireTrainingShot();
                return;
            }
            if(owner==Possession.Clearance)
            {
                if(holdAge>1.25f || ball.position.z>11) AdvanceSeries();
                return;
            }
            if (mode==Mode.Duel) UpdateRival(dt);

            if (holding)
            {
                if (kicking)
                {
                    releaseTimer+=dt;
                    float release=kickTechnique==1?.18f:.24f;
                    float contact=KickContact;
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
                        if(kickTechnique==3)
                        {
                            float spread=.12f+2.1f*kickPower*kickPower;
                            target.x=Mathf.Clamp(target.x+Random.Range(-spread,spread),-HalfWidth+.25f,HalfWidth-.25f);
                        }
                        from.z=Mathf.Min(from.z,-.15f); // Contact must remain in the player's half.
                        Launch(from,target,kickTechnique,kickPower);
                        if(Training) owner=Possession.Clearance;
                        lastSpeed=ball.linearVelocity.magnitude*3.6f; attempts++;
                        fastestPunt=Mathf.Max(fastestPunt,Mathf.RoundToInt(lastSpeed));
                        kicking=false; player.FinishKick(kickTechnique); catchCooldown=.38f;
                        if(kickTechnique==3)recoveryTimer=.55f;
                    }
                }
                else if(Training && holdAge>6 && !charging && !animating) AdvanceSeries();
                else ball.MovePosition(HeldPosition(player));
                return;
            }
            if (owner==Possession.Rival)
            {
                ball.MovePosition(HeldPosition(rival));
                if(rivalDiveAge<=0 && holdAge>rivalRelease) RivalShot();
                return;
            }
            if (owner!=Possession.Free) return;

            if(mode==Mode.Machine) MachineDeflection(ball.position);
            // Score on crossing the goal line, not on contacting a net.
            Vector3 p=ball.position;
            if (previousBall.z<HalfLength && p.z>=HalfLength && InGoal(p,previousBall,HalfLength))
            { if(Training) RecordShot(touched,false); else { us++; onTarget++; Score("¡GOL!"); } return; }
            if (previousBall.z>-HalfLength && p.z<=-HalfLength && InGoal(p,previousBall,-HalfLength))
            { if(Training) RecordShot(false,false); else { if(mode==Mode.Duel)them++; Score("GOL DEL RIVAL"); } return; }
            if(Training && (holdAge>4 || p.z < -HalfLength-.2f || (ball.linearVelocity.z>0 && (touched || p.z>0))))
            {
                if(touched) RecordShot(true,false);
                else PrepareShot();
                return;
            }
            previousBall=p;
            if (catchCooldown<=0)
            {
                float speed=ball.linearVelocity.magnitude;
                if (player.TryReach(p,speed,Input.GetKey(KeyCode.S)||Time.time<grabUntil||pursuit>0,diveAge>0,out bool grab,Defending && (diveAge>0 || Time.time<grabUntil)))
                {
                    if(mode==Mode.Duel && p.z<0 && ball.linearVelocity.z<0 && !touched)
                    {
                        duelSaves++;
                        touched=true;
                    }
                    if(Training) touched=true;
                    if(grab && Training) RecordShot(true,true);
                    else if (grab) SetOwner(Possession.Player,true);
                    else Deflect(player,true);
                    return;
                }
                if (mode==Mode.Duel && rival.TryReach(p,speed,true,rivalDiveAge>0,out grab))
                {
                    if (grab) SetOwner(Possession.Rival,true); else Deflect(rival,false);
                    return;
                }
            }
            // Practice restarts only when a shot ends; duel retains rebounds.
            if (mode==Mode.Practice && (holdAge>5.2f || (holdAge>1.7f && ball.linearVelocity.magnitude<.7f)))
                RestartPossession(true);
            else if (p.y < -2 || Mathf.Abs(p.x)>HalfWidth+3 || Mathf.Abs(p.z)>HalfLength+4)
            {
                ballTrail.emitting=false;
                ballTrail.Clear();
                ball.position=new Vector3(Mathf.Clamp(p.x,-4,4),.13f,Mathf.Clamp(p.z,-12,12));
                ball.linearVelocity=Vector3.zero;
                previousBall=ball.position;
            }
        }

        float rivalDiveAge, rivalRelease, rivalPower, rivalReadDelay, rivalError;
        int rivalStyle;
        float rivalDiveRate=1f;

        void RivalShot()
        {
            // Lead a moving keeper slightly, and chip over one who has come out.
            float projected=player.Position.x+player.Velocity.x*.23f;
            float side=Mathf.Abs(projected)<.35f ? (Random.value<.5f?-1:1) : -Mathf.Sign(projected);
            bool chip=player.Position.z>-6 && rival.Position.z>3;
            int style=chip ? 2 : rivalStyle;
            float x=side*Random.Range(2.15f,3.05f);
            float y=chip ? 1.55f : style==3 ? .25f : Random.Range(.55f,1.95f);
            Vector3 from=rival.Grip;
            from.z=Mathf.Max(.15f,from.z);
            Launch(from,new Vector3(x,y,-HalfLength),style,chip ? .88f : rivalPower);
            catchCooldown=.32f;
        }

        void UpdateRival(float dt)
        {
            bool holding=owner==Possession.Rival;
            if(rivalDiveAge>0)
            {
                float step=rivalDiveAge<DiveLead ? dt*rivalDiveRate : dt;
                rivalDiveAge+=step;
                rival.Dive(rivalDiveAge,step,holding,holdAge,true);
                if(rivalDiveAge>=rival.DiveDuration)
                {
                    rival.EndDive();
                    rivalDiveAge=0;
                    if(holding) { holdAge=0; catchOffset=Vector3.zero; }
                }
                return;
            }
            Vector3 p=rival.Position;
            Vector3 target=new Vector3(Mathf.Clamp(ball.position.x*.4f,-2.3f,2.3f),0,HalfLength-1.45f);
            if(holding)
                target=new Vector3(Mathf.Clamp(-player.Position.x*.4f,-2,2),0,3.2f);
            else if(owner==Possession.Free && holdAge>=rivalReadDelay)
            {
                if(PredictCrossing(p.z-.25f,1,out Vector3 hit,out float eta))
                {
                    float dx=hit.x+rivalError-p.x;
                    float gap=Mathf.Abs(dx);
                    target=new Vector3(Mathf.Clamp(hit.x+rivalError,-3.8f,3.8f),0,p.z);
                    bool canCatch=gap<=.43f && hit.y>=.72f && hit.y<=1.4f &&
                        holdAge+eta>.60f && ball.linearVelocity.magnitude<18;
                    if(eta<=DiveLead && eta>.13f && gap<3.65f && hit.y<2.8f && !canCatch)
                    {
                        rivalDiveRate=Mathf.Clamp(DiveLead/eta,1f,1.6f);
                        rival.BeginDive(-dx,hit.y,ball.linearVelocity.magnitude,holdAge+eta);
                        rivalDiveAge=.001f;
                        return;
                    }
                }
                else if(ball.position.z>0 && (ball.linearVelocity.sqrMagnitude<36 || ball.position.z>p.z))
                    target=new Vector3(ball.position.x,0,Mathf.Clamp(ball.position.z,.55f,HalfLength-.4f));
            }
            Vector3 input=Vector3.ClampMagnitude((target-p)*2,1);
            float shotIn=kicking ? KickContact-releaseTimer : 10f;
            rival.Move(input,dt,holding,1,ball.position,shotIn);
            if(holding) rival.FaceField(true);
        }

        float KickContact => kickTechnique==1?.52f:kickTechnique==3?.46f:.48f;

        static bool InGoal(Vector3 now,Vector3 before,float z)
        {
            float t=Mathf.InverseLerp(before.z,now.z,z);
            Vector3 cross=Vector3.Lerp(before,now,t);
            return Mathf.Abs(cross.x)<GoalHalf-.11f && cross.y>.02f && cross.y<GoalHeight-.11f;
        }
        void Score(string msg)
        {
            PlayCue(msg=="¡ATAJADA!" ? 1 : 2);
            ClearRebound();
            owner=Possession.Goal;
            notice=msg;
            resetTimer=1.15f;
            if(diveAge>0) resetTimer=Mathf.Max(resetTimer,player.DiveDuration-diveAge);
            if(rivalDiveAge>0) resetTimer=Mathf.Max(resetTimer,rival.DiveDuration-rivalDiveAge);
        }

        void Deflect(KeeperRig keeper,bool ours)
        {
            Vector3 away=ball.position-(keeper.Position+Vector3.up*.9f);
            away.y=Mathf.Max(.18f,away.y); away.z=ours?Mathf.Abs(away.z)+.25f:-Mathf.Abs(away.z)-.25f;
            PlayCue(3);
            // Compact blocks absorb more pace, leaving a playable second ball.
            bool compact=mode==Mode.Duel && (ours?diveAge:rivalDiveAge)>0 &&
                (keeper.Style==KeeperRig.SaveStyle.Cross || keeper.Style==KeeperRig.SaveStyle.Collapse);
            float retention=compact?.22f:.56f;
            ball.linearVelocity=away.normalized*Mathf.Clamp(ball.linearVelocity.magnitude*retention,3,15);
            catchCooldown=.23f;
            if(!ours) ClearRebound();
            else if(mode==Mode.Duel)
            {
                reboundWindow=1.1f;
                pursuit=0;
            }
        }

        Vector3 AimTarget(int col,int row,bool ours) => new Vector3((col-1)*2.85f, 2.08f-row*.87f, ours?HalfLength:-HalfLength);

        void Launch(Vector3 from,Vector3 target,int style,float power)
        {
            PlayCue(0);
            // Distinct arcs, true rigidbody motion after contact.
            from.y=Mathf.Max(.13f,from.y);
            from.z=Mathf.Clamp(from.z,-HalfLength+.15f,HalfLength-.15f);
            Vector3 delta=target-from;
            float range=new Vector2(delta.x,delta.z).magnitude;
            float pace=style==2?Mathf.Lerp(9,15,power):style==3?Mathf.Lerp(18,29,power):style==1?Mathf.Lerp(15,24,power):Mathf.Lerp(13,21,power);
            float flight=Mathf.Clamp(range/pace,.28f,2.4f);
            touched=false;
            SetOwner(Possession.Free);
            ball.position=from;
            previousBall=from;
            if(style==3)
            {
                Vector2 ground=new Vector2(delta.x,delta.z).normalized;
                // Keep driven kicks low by default, but honor an explicit high target.
                float rise=target.y>1.6f ? (target.y-from.y+4.905f*flight*flight)/flight :
                    target.y<.5f ? .25f : .55f+power*.35f;
                ball.linearVelocity=new Vector3(ground.x*pace,rise,ground.y*pace);
            }
            else ball.linearVelocity=new Vector3(delta.x/flight,(delta.y+.5f*9.81f*flight*flight)/flight,delta.z/flight);
            ball.GetComponent<SphereCollider>().material.bounciness=style==3?.22f:.59f;
            ball.linearDamping=style==3?.14f:.08f;
            if(weather==Weather.Rain) ball.GetComponent<SphereCollider>().material.bounciness*=.65f;
            ball.angularVelocity=new Vector3(style==1?18:style==2?-13:8,style==3?12:0,0);
            holdAge=0;
        }

        void ToggleCamera()
        {
            cameraView=(CameraView)(((int)cameraView+1)%3);
            if(cameraView==CameraView.SideFollow) followDistance=0;
            PitchBuilder.SetNearSidelineGhosted(cameraView!=CameraView.Behind);
        }

        string CameraButtonLabel()
        {
            if(cameraView==CameraView.SideField)return "LADO: CANCHA";
            if(cameraView==CameraView.SideFollow)return "LADO: SEGUIR";
            return "VISTA: DETRÁS";
        }

        Rect CameraButtonRect()
        {
            return new Rect(12,355,140,46);
        }

        Rect ZoomOutRect()
        {
            return new Rect(12,430,42,40);
        }

        Rect ZoomInRect()
        {
            return new Rect(110,430,42,40);
        }

        void AdjustZoom(int change)
        {
            zoomPercent=Mathf.Clamp(zoomPercent+change,40,200);
        }

        void FollowBall(bool snap)
        {
            // Keep the side angle stable so the movement controls stay screen-relative.
            Vector3 b = ball.position;
            Vector3 goal = new Vector3(0, 1.25f + Mathf.Clamp(b.y-1,0,5)*.14f,
                Mathf.Clamp(b.z*.16f,-2f,2f));
            float closeUp = Mathf.InverseLerp(100,200,zoomPercent);
            goal = Vector3.Lerp(goal,new Vector3(0,Mathf.Max(1.25f,b.y),b.z),closeUp*.82f);
            if (snap)
            {
                followFocus = goal;
                followVelocity = Vector3.zero;
                distanceVelocity = 0;
            }
            else followFocus = Vector3.SmoothDamp(followFocus,goal,ref followVelocity,Mathf.Lerp(.30f,.16f,closeUp));

            Quaternion rotation = Quaternion.LookRotation(new Vector3(-24,-6.55f,0))*Quaternion.Euler(cameraPitch,0,0);
            Quaternion inverse = Quaternion.Inverse(rotation);
            float tanY = Mathf.Tan(matchCamera.fieldOfView*Mathf.Deg2Rad*.5f);
            float tanX = tanY*matchCamera.aspect;
            if (touchMode)
            {
                var layout = new TouchLayout(Screen.safeArea);
                // Leave room for the aim pad, joystick, shot types and the top bar.
                float inset = Mathf.Max(layout.origin.x+260*layout.scale,
                    Screen.width-Screen.safeArea.xMax+218*layout.scale);
                tanX *= Mathf.Max(.36f,1-2*inset/Screen.width);
                tanY *= .70f;
            }
            else { tanX *= .95f; tanY *= .90f; }

            // In camera space a point fits if |x| <= (distance + z) * tanX,
            // and likewise for y. Enclose the goals, both keepers and lofted shots.
            float RequiredDistance(Vector3 point)
            {
                Vector3 local = inverse*(point-followFocus);
                return Mathf.Max(Mathf.Abs(local.x)/tanX,Mathf.Abs(local.y)/tanY)-local.z;
            }
            float ballMinimum = RequiredDistance(b)+.35f;
            float minimum = ballMinimum;
            // Measure the full-field reference from the wide view, even when
            // following the ball closely, so panning does not undo manual zoom.
            float panOffset = Mathf.Clamp(followFocus.z-Mathf.Clamp(followFocus.z,-2f,2f),-12f*closeUp,12f*closeUp);
            for (int side=-1;side<=1;side+=2)
                for (int edge=-1;edge<=1;edge+=2)
                    for (int level=0;level<=1;level++)
                    {
                        Vector3 corner = new Vector3(edge*HalfWidth,level*(GoalHeight+.1f),side*(HalfLength+1.45f)+panOffset);
                        minimum = Mathf.Max(minimum,RequiredDistance(corner));
                    }
            // Pull back immediately if necessary, ease back in after the play.
            float desired = (minimum+.4f)*100f/zoomPercent;
            float limit = Mathf.Max(ballMinimum,minimum*100f/Mathf.Max(100,zoomPercent));
            followDistance = snap ? Mathf.Max(limit,desired) : Mathf.Max(limit,
                Mathf.SmoothDamp(followDistance,desired,ref distanceVelocity,.38f));
            matchCamera.farClipPlane = Mathf.Max(100f,followDistance+30f);
            matchCamera.transform.SetPositionAndRotation(
                followFocus-rotation*Vector3.forward*followDistance,rotation);
        }

        void UpdateCamera(bool snap)
        {
            if (matchCamera==null||player==null) return;
            float scale=Mathf.Min(Screen.width/1000f,Screen.height/600f);
            float margin=touchMode ? 0 : 164f*scale/Mathf.Max(1,Screen.width);
            matchCamera.rect=new Rect(margin,0,1-2*margin,1);
            if(cameraView==CameraView.SideFollow)
            {
                FollowBall(snap || followDistance==0);
                return;
            }
            Vector3 p=player.Position;
            Vector3 baseTarget,focus;
            if(cameraView==CameraView.SideField)
            {
                baseTarget=new Vector3(24f,7.8f,0);
                focus=new Vector3(0,1.25f,0);
            }
            else if(mode==Mode.Duel)
            {
                baseTarget=new Vector3(p.x*.25f,8.2f,-24f);
                focus=new Vector3(p.x*.1f,1.25f,0);
            }
            else
            {
                baseTarget=new Vector3(p.x*.45f,4.4f,Mathf.Clamp(p.z-8f,-20f,-4f));
                focus=new Vector3(p.x*.15f,1.2f,Mathf.Min(9,p.z+4f));
            }
            Vector3 target=focus+(baseTarget-focus)/(1.4f*zoomPercent/100f);
            if (cameraView==CameraView.Behind && zoomPercent>100)
            {
                // Dolly toward the keeper instead of passing through him in a duel.
                Vector3 anchor=p+Vector3.up*1.1f;
                Vector3 wide=focus+(baseTarget-focus)/1.4f;
                target=anchor+(wide-anchor)*(100f/zoomPercent);
                focus=Vector3.Lerp(focus,anchor,(zoomPercent-100)/100f);
            }
            Vector3 right=Vector3.Cross(Vector3.up,focus-target).normalized;
            target=focus+Quaternion.AngleAxis(cameraPitch,right)*(target-focus);
            float blend=1-Mathf.Exp(-Time.deltaTime*6);
            matchCamera.transform.position=snap?target:Vector3.Lerp(matchCamera.transform.position,target,blend);
            Quaternion facing=Quaternion.LookRotation(focus-matchCamera.transform.position,Vector3.up);
            matchCamera.transform.rotation=snap?facing:Quaternion.Slerp(matchCamera.transform.rotation,facing,blend);
        }

        static void Panel(Rect rect, Color color)
        {
            GUI.color=color;
            GUI.DrawTexture(rect,Texture2D.whiteTexture);
            GUI.color=Color.white;
        }

        void OnGUI()
        {
            if(player==null)return;
            float scale=Mathf.Min(Screen.width/1000f,Screen.height/600f);
            if(scale<=0)return;
            float w=Screen.width/scale,h=Screen.height/scale,side=164f;
            GUI.matrix=Matrix4x4.Scale(new Vector3(scale,scale,1));
            Color ink=new Color(.035f,.075f,.075f),card=new Color(.075f,.15f,.15f),lime=new Color(.86f,1f,.39f),muted=new Color(.76f,.85f,.81f);
            if(titleStyle==null)
            {
                titleStyle=new GUIStyle(GUI.skin.label){fontSize=28,fontStyle=FontStyle.Bold,alignment=TextAnchor.MiddleCenter,normal={textColor=Color.white}};
                labelStyle=new GUIStyle(GUI.skin.label){fontSize=15,fontStyle=FontStyle.Bold,wordWrap=true,normal={textColor=Color.white}};
                smallStyle=new GUIStyle(GUI.skin.label){fontSize=11,fontStyle=FontStyle.Bold,wordWrap=true,normal={textColor=muted}};
                selectedStyle=new GUIStyle(labelStyle){alignment=TextAnchor.MiddleCenter};
            }
            DrawWeather(w,h);
            if(sessionOpen) { DrawSession(w,h,ink,lime); return; }
            if(touchMode) { DrawTouchControls(lime,ink); return; }
            Panel(new Rect(0,0,side,h),ink);
            Panel(new Rect(w-side,0,side,h),ink);
            Panel(new Rect(side,0,w-2*side,5),lime);
            Panel(new Rect(0,0,side,5),lime);
            Panel(new Rect(w-side,0,side,5),lime);
            Panel(new Rect(12,16,side-24,39),card);
            if(GUI.Button(new Rect(12,16,side-24,39),"SESIÓN   [P]",selectedStyle))OpenSession();
            GUI.Label(new Rect(16,46,side-32,24),"MOTION KEEPER",smallStyle);
            Panel(new Rect(12,86,side-24,82),card);
            GUI.Label(new Rect(22,94,side-44,22),modes[(int)mode],smallStyle);
            GUI.Label(new Rect(18,116,side-36,42),Training?saves+" / "+shots:mode==Mode.Practice?onTarget+" / "+attempts:us+" : "+them,titleStyle);
            GUI.Label(new Rect(22,153,side-44,16),Training?"ATAJADAS / TIROS":mode==Mode.Practice?"A PUERTA / TIROS":"MARCADOR",smallStyle);
            DrawSaveHint(w,h,lime,ink);
            GUI.Label(new Rect(16,184,side-32,22),saveZone>=0?"ATAJA":"PUNTERÍA",smallStyle);
            for(int i=0;i<9;i++)
            {
                bool active=saveZone>=0 ? i==saveZone : owner==Possession.Player && i==aimRow*3+aimCol;
                Rect r=new Rect(16+i%3*44,212+i/3*44,40,40);
                Panel(r,active?lime:card);
                GUI.color=active?ink:Color.white;
                GUI.Label(r,"QWEASDZXC"[i].ToString(),selectedStyle);
                GUI.color=Color.white;
            }
            Panel(new Rect(12,h-95,side-24,81),card);
            GUI.Label(new Rect(22,h-88,side-44,72),"F1  Práctica\nF2  GK vs GK\nF3  Tiro libre\nF4  Máquina\nR    Reiniciar",smallStyle);
            Rect cameraButton=CameraButtonRect();
            Panel(cameraButton,card);
            if(GUI.Button(cameraButton,CameraButtonLabel(),selectedStyle))ToggleCamera();
            float zoomY=430;
            GUI.Label(new Rect(12,zoomY-18,140,18),"ZOOM",smallStyle);
            Rect zoomOut=ZoomOutRect(),zoomIn=ZoomInRect();
            Panel(new Rect(55,zoomY,54,40),card);
            GUI.Label(new Rect(55,zoomY,54,40),zoomPercent+"%",selectedStyle);
            Panel(zoomOut,card);Panel(zoomIn,card);
            if(GUI.Button(zoomOut,"-",selectedStyle))AdjustZoom(-10);
            if(GUI.Button(zoomIn,"+",selectedStyle))AdjustZoom(10);

            float right=w-side+12;
            GUI.Label(new Rect(right+4,24,side-32,22),"GOLPEO",smallStyle);
            for(int i=0;i<4;i++)
            {
                Rect r=new Rect(right,58+i*51,side-24,45);
                Panel(r,i==technique?new Color(.17f,.26f,.17f):card);
                if(i==technique)Panel(new Rect(r.x,r.y,4,r.height),lime);
                GUI.color=i==technique?lime:Color.white;
                GUI.Label(new Rect(r.x+11,r.y+5,25,34),(i+1).ToString(),labelStyle);
                GUI.Label(new Rect(r.x+34,r.y+5,r.width-40,37),names[i],smallStyle);
                GUI.color=Color.white;
            }
            float power=charging?charge:kicking?kickPower:0;
            float powerY=282;
            GUI.Label(new Rect(right+4,powerY,side-32,25),"POTENCIA  "+Mathf.RoundToInt(power*100)+"%",smallStyle);
            Panel(new Rect(right+4,powerY+32,side-32,9),card);
            Panel(new Rect(right+4,powerY+32,(side-32)*power,9),lime);
            GUI.Label(new Rect(right+4,powerY+53,side-32,43),"Mantén ESPACIO\ny suelta",smallStyle);
            if(technique==3)
            {
                int precision=Mathf.RoundToInt(100f-45f*power*power);
                GUI.color=lime;
                GUI.Label(new Rect(right+4,powerY+89,side-32,18),"PRECISIÓN  "+precision+"%",smallStyle);
                GUI.color=Color.white;
            }
            if(lastSpeed>0)
            {
                Panel(new Rect(right,powerY+109,side-24,59),card);
                GUI.color=lime;GUI.Label(new Rect(right+5,powerY+116,side-34,35),Mathf.RoundToInt(lastSpeed)+" km/h",titleStyle);GUI.color=Color.white;
            }
            if(mode==Mode.Practice && fastestPunt>0) GUI.Label(new Rect(right,454,side-24,30),"MEJOR  "+fastestPunt+" km/h",selectedStyle);
            Panel(new Rect(right,h-95,side-24,81),card);
            GUI.Label(new Rect(right+9,h-88,side-42,72),"FLECHAS  Mover\nQWE/ASD/ZXC  Apuntar\nSIN BALÓN  Estirada",smallStyle);
            if(Training) DrawTraining(w,h,ink,lime);
            else if(finished) DrawDuelResult(w,h,ink);
            else if(owner==Possession.Goal)
            {
                Panel(new Rect(side+80,46,w-2*side-160,54),ink);
                GUI.color=lime;GUI.Label(new Rect(side+80,51,w-2*side-160,44),notice,titleStyle);GUI.color=Color.white;
            }
        }
    }
}
