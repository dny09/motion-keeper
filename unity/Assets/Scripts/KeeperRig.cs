using UnityEngine;

namespace MotionKeeper3D
{
    // The procedural joints still drive movement and ball contact. A CC0
    // skinned character follows those joints when its FBX is available.
    public sealed class KeeperRig : MonoBehaviour
    {
        private Transform hips, chest, head, visual, lUpper, lLower, rUpper, rLower;
        private Transform lArm,lFore,rArm,rFore,lBoot,rBoot,lHand,rHand;
        private Transform skinRoot,skinHead,skinLeftFoot,skinRightFoot;
        private Transform skinLeftToe,skinRightToe,skinLeftArm,skinLeftForeArm,skinLeftHand;
        private Transform skinRightArm,skinRightForeArm,skinRightHand;
        private Transform skinLeftUpLeg,skinLeftLeg,skinRightUpLeg,skinRightLeg;
        private Vector3 velocity, leftFoot, rightFoot, leftStart, rightStart, stepTarget;
        private float held, stepAge, stepDuration, yaw, kickBlend, backpedalBlend;
        private float ready, crossover, brake, hop, load, lookYaw, lookPitch, idleClock;
        private Quaternion headRest;
        private bool stepping, stepLeft, diving;
        private int diveSide, recoveryStyle;

        private Vector3 diveLeftHand,diveRightHand;
        private Vector3 grip;
        public Vector3 Position => transform.position;
        public Vector3 Velocity => velocity;
        public Vector3 Grip => transform.TransformPoint(grip);

        public static KeeperRig Create(string name,Color shirt,Color shorts)
        {
            GameObject obj=new GameObject(name);KeeperRig k=obj.AddComponent<KeeperRig>();
            k.visual=new GameObject("Articulated 3D rig").transform;k.visual.SetParent(obj.transform,false);
            Material jersey=PitchBuilder.Mat(shirt),pants=PitchBuilder.Mat(shorts),skin=PitchBuilder.Mat(new Color(.73f,.47f,.30f)),boot=PitchBuilder.Mat(new Color(.035f,.055f,.09f)),glove=PitchBuilder.Mat(new Color(.87f,.96f,.74f));
            k.hips=k.Shape("Pelvis",PrimitiveType.Sphere,pants,new Vector3(.39f,.25f,.29f));
            k.chest=k.Shape("Torso",PrimitiveType.Sphere,jersey,new Vector3(.47f,.58f,.32f));
            k.head=k.Shape("Cabeza",PrimitiveType.Sphere,skin,new Vector3(.21f,.25f,.21f));
            k.lUpper=k.Shape("Muslo L",PrimitiveType.Capsule,pants,Vector3.one);k.rUpper=k.Shape("Muslo R",PrimitiveType.Capsule,pants,Vector3.one);
            k.lLower=k.Shape("Pantorrilla L",PrimitiveType.Capsule,jersey,Vector3.one);k.rLower=k.Shape("Pantorrilla R",PrimitiveType.Capsule,jersey,Vector3.one);
            k.lArm=k.Shape("Brazo L",PrimitiveType.Capsule,jersey,Vector3.one);k.rArm=k.Shape("Brazo R",PrimitiveType.Capsule,jersey,Vector3.one);
            k.lFore=k.Shape("Antebrazo L",PrimitiveType.Capsule,jersey,Vector3.one);k.rFore=k.Shape("Antebrazo R",PrimitiveType.Capsule,jersey,Vector3.one);
            k.lBoot=k.Shape("Bota L",PrimitiveType.Cube,boot,new Vector3(.125f,.09f,.27f));k.rBoot=k.Shape("Bota R",PrimitiveType.Cube,boot,new Vector3(.125f,.09f,.27f));
            k.lHand=k.Shape("Guante L",PrimitiveType.Sphere,glove,new Vector3(.15f,.17f,.16f));k.rHand=k.Shape("Guante R",PrimitiveType.Sphere,glove,new Vector3(.15f,.17f,.16f));
            k.InstallSkin();
            return k;
        }
        void InstallSkin()
        {
            GameObject source=Resources.Load<GameObject>("QuaterniusZombie/Zombie");
            if(source==null)return;
            GameObject avatar=Instantiate(source,visual,false);
            avatar.name="Portero zombi (Quaternius)";
            skinRoot=avatar.transform;
            foreach(Animator animator in avatar.GetComponentsInChildren<Animator>(true))animator.enabled=false;
            foreach(Animation animation in avatar.GetComponentsInChildren<Animation>(true))animation.enabled=false;
            Transform[] bones=avatar.GetComponentsInChildren<Transform>(true);
            skinHead=FindBone(bones,"Head");
            skinLeftFoot=FindBone(bones,"LeftFoot");skinRightFoot=FindBone(bones,"RightFoot");
            skinLeftToe=FindBone(bones,"LeftToeBase");skinRightToe=FindBone(bones,"RightToeBase");
            skinLeftArm=FindBone(bones,"LeftArm");skinLeftForeArm=FindBone(bones,"LeftForeArm");skinLeftHand=FindBone(bones,"LeftHand");
            skinRightArm=FindBone(bones,"RightArm");skinRightForeArm=FindBone(bones,"RightForeArm");skinRightHand=FindBone(bones,"RightHand");
            skinLeftUpLeg=FindBone(bones,"LeftUpLeg");skinLeftLeg=FindBone(bones,"LeftLeg");
            skinRightUpLeg=FindBone(bones,"RightUpLeg");skinRightLeg=FindBone(bones,"RightLeg");
            if(skinHead==null||skinLeftFoot==null||skinRightFoot==null||skinLeftToe==null||skinRightToe==null||
               skinLeftArm==null||skinLeftForeArm==null||skinLeftHand==null||skinRightArm==null||skinRightForeArm==null||skinRightHand==null||
               skinLeftUpLeg==null||skinLeftLeg==null||skinRightUpLeg==null||skinRightLeg==null)
            {
                Debug.LogWarning("El FBX del portero no contiene todos los huesos esperados; se usa el personaje provisional.");
                Destroy(avatar);skinRoot=null;return;
            }
            SkinnedMeshRenderer[] meshes=avatar.GetComponentsInChildren<SkinnedMeshRenderer>(true);
            if(meshes.Length==0){Destroy(avatar);skinRoot=null;return;}
            Vector3 feet=(skinLeftFoot.position+skinRightFoot.position)*.5f;
            Vector3 up=skinHead.position-feet;
            if(up.sqrMagnitude>.001f)skinRoot.rotation=Quaternion.FromToRotation(up,visual.up)*skinRoot.rotation;
            Vector3 forward=(skinLeftToe.position-skinLeftFoot.position)+(skinRightToe.position-skinRightFoot.position);
            forward=Vector3.ProjectOnPlane(forward,visual.up);
            if(forward.sqrMagnitude>.001f)skinRoot.rotation=Quaternion.FromToRotation(forward,visual.forward)*skinRoot.rotation;
            headRest=Quaternion.Inverse(visual.rotation)*skinHead.rotation;
            float span=Vector3.Distance(skinHead.position,(skinLeftFoot.position+skinRightFoot.position)*.5f);
            if(span>.01f)skinRoot.localScale*=Mathf.Clamp(1.58f/span,.01f,100f);
            Texture2D palette=Resources.Load<Texture2D>("QuaterniusZombie/ZombieTexture");
            if(palette!=null)
            {
                palette.filterMode=FilterMode.Point;
                Material skinMaterial=new Material(Shader.Find("Standard"));
                skinMaterial.mainTexture=palette;
                foreach(SkinnedMeshRenderer mesh in meshes){mesh.sharedMaterial=skinMaterial;mesh.updateWhenOffscreen=true;}
            }
            foreach(Transform part in new[]{hips,chest,head,lUpper,lLower,rUpper,rLower,lArm,lFore,rArm,rFore})
                part.GetComponent<Renderer>().enabled=false;
        }
        static Transform FindBone(Transform[] bones,string name)
        {
            foreach(Transform bone in bones)if(bone.name==name)return bone;
            return null;
        }
        static void AimBone(Transform bone,Transform child,Vector3 target)
        {
            Vector3 current=child.position-bone.position,desired=target-bone.position;
            if(current.sqrMagnitude>.00001f&&desired.sqrMagnitude>.00001f)
                bone.rotation=Quaternion.FromToRotation(current,desired)*bone.rotation;
        }
        void LateUpdate()
        {
            if(skinRoot==null)return;
            // The invisible rig remains the authority for feet, hands and ball contact.
            skinHead.rotation=visual.rotation*Quaternion.Euler(lookPitch,lookYaw,0)*headRest;
            skinRoot.position+=head.position-skinHead.position;
            AimBone(skinLeftUpLeg,skinLeftLeg,lUpper.TransformPoint(Vector3.up));
            AimBone(skinLeftLeg,skinLeftFoot,lLower.TransformPoint(Vector3.up));
            AimBone(skinRightUpLeg,skinRightLeg,rUpper.TransformPoint(Vector3.up));
            AimBone(skinRightLeg,skinRightFoot,rLower.TransformPoint(Vector3.up));
            AimBone(skinLeftFoot,skinLeftToe,lBoot.position+lBoot.forward*.18f);
            AimBone(skinRightFoot,skinRightToe,rBoot.position+rBoot.forward*.18f);
            AimBone(skinLeftArm,skinLeftForeArm,lArm.TransformPoint(Vector3.up));
            AimBone(skinLeftForeArm,skinLeftHand,lHand.position);
            AimBone(skinRightArm,skinRightForeArm,rArm.TransformPoint(Vector3.up));
            AimBone(skinRightForeArm,skinRightHand,rHand.position);
        }
        Transform Shape(string name,PrimitiveType type,Material mat,Vector3 scale)
        {
            GameObject o=GameObject.CreatePrimitive(type);o.name=name;o.transform.SetParent(visual,false);o.transform.localScale=scale;
            o.GetComponent<Renderer>().sharedMaterial=mat;Collider c=o.GetComponent<Collider>();if(c!=null){c.enabled=false;if(Application.isPlaying)Destroy(c);}return o.transform;
        }
        public void ResetAt(Vector3 p,float facing)
        {
            transform.position=p;transform.rotation=Quaternion.Euler(0,facing,0);yaw=facing;
            velocity=Vector3.zero;held=stepAge=kickBlend=backpedalBlend=0;recoveryStyle=0;stepping=diving=false;stepLeft=true;
            ready=crossover=brake=hop=load=lookYaw=lookPitch=idleClock=0;
            leftFoot=p+transform.right*-.14f;rightFoot=p+transform.right*.14f;
            leftFoot.y=rightFoot.y=.065f;Pose(false,0,0,0);
        }
        public void FaceField(bool rival)
        {
            yaw=Mathf.MoveTowardsAngle(yaw,rival?180:0,18);
            transform.rotation=Quaternion.Euler(0,yaw,0);
        }
        // Match the hop to contact, without delaying movement or a save command.
        void Prepare(float seconds,float speed,float dt)
        {
            float weight=ready*(1-Mathf.InverseLerp(1.2f,4.2f,speed));
            float t=Mathf.InverseLerp(.24f,0,seconds);
            hop=.046f*weight*Mathf.Sin(Mathf.PI*Mathf.InverseLerp(.28f,1,t));
            float compression=weight*(.052f*Mathf.Sin(Mathf.PI*Mathf.Clamp01(t/.32f))+.045f*Phase(t,.8f,1));
            load=Mathf.Max(compression,load-dt*.85f);
        }

        // Keep one boot planted in world space. On a long traverse the trailing
        // foot passes in front, while the outside foot opens the next stride.
        float DefensiveSteps(float dt,float speed,float lateral,bool braking)
        {
            float width=Mathf.Lerp(.215f,.065f,crossover);
            float duration=Mathf.Lerp(.165f,.092f,Mathf.InverseLerp(0,4.6f,speed));
            if(backpedalBlend>.5f) duration=Mathf.Min(duration,.115f);
            Vector3 stance=Position+Vector3.up*.065f;
            Vector3 across=transform.right*width-transform.forward*(Mathf.Sign(lateral)*.115f*crossover);
            if(braking)
            {
                stepLeft=lateral<0;
                stepping=false;
            }
            if(!stepping)
            {
                float leftError=(leftFoot-(stance-across)).magnitude;
                float rightError=(rightFoot-(stance+across)).magnitude;
                if(speed<.12f && Mathf.Max(leftError,rightError)<.045f) return 0;
                if(speed<.12f) stepLeft=leftError>rightError;
                else if(held<.02f && Mathf.Abs(lateral)>.01f) stepLeft=lateral<0;
                stepAge=0;
                stepDuration=braking ? .065f : duration;
                leftStart=leftFoot;
                rightStart=rightFoot;
                stepping=true;
            }
            stepAge+=dt;
            float phase=Mathf.Clamp01(stepAge/stepDuration);
            float leg=stepLeft?-1:1;
            float lead=Mathf.Max(0,stepDuration-stepAge)+duration*.5f;
            Vector3 goal=stance+leg*across+Vector3.ClampMagnitude(velocity*lead,.54f);
            if(stepAge<=dt) stepTarget=goal;
            else stepTarget=Vector3.Lerp(stepTarget,goal,dt*36);
            Vector3 foot=Vector3.Lerp(stepLeft?leftStart:rightStart,stepTarget,Mathf.SmoothStep(0,1,phase));
            float swing=Mathf.Sin(Mathf.PI*phase);
            foot.y+=swing*(.038f+.035f*backpedalBlend+.12f*crossover);
            if(leg*lateral<0) foot+=transform.forward*(swing*.13f*crossover);
            if(stepLeft) leftFoot=foot; else rightFoot=foot;
            if(phase>=1){stepping=false;stepLeft=!stepLeft;}
            return phase;
        }

        public void Move(Vector3 input,float dt,bool holding,int side,Vector3? ball=null,float shotIn=10f)
        {
            Vector3 offset=ball.GetValueOrDefault()-Position;
            bool defending=!holding && ball.HasValue && -side*offset.z>-.35f;
            bool reversing=Vector3.Dot(velocity,input)<-.15f;
            bool braking=defending && brake<=0 && Mathf.Abs(velocity.x)>1.4f &&
                (reversing || Mathf.Abs(input.x)<.08f);
            if(braking) brake=1;
            else brake=Mathf.MoveTowards(brake,0,dt*6);
            float speed=velocity.magnitude;
            held=input.sqrMagnitude>.04f?held+dt:0;
            float targetSpeed=(holding?4.85f:5.8f)*Mathf.Lerp(.40f,1,Mathf.SmoothStep(0,1,Mathf.Clamp01(held/.52f)));
            bool backpedaling=(defending || holding) && input.z*side>.15f;
            if(backpedaling)targetSpeed*=.78f;
            Vector3 wish=input*targetSpeed;
            float accel=Vector3.Dot(velocity,wish)<0?26f:input.sqrMagnitude<.02f?22f:16f;
            velocity=Vector3.MoveTowards(velocity,wish,accel*dt);
            Vector3 prev=transform.position,p=prev+velocity*dt;
            p.x=Mathf.Clamp(p.x,-MotionKeeperGame.HalfWidth+.36f,MotionKeeperGame.HalfWidth-.36f);
            p.z=side<0?Mathf.Clamp(p.z,-MotionKeeperGame.HalfLength+.38f,-.55f):Mathf.Clamp(p.z,.55f,MotionKeeperGame.HalfLength-.38f);
            transform.position=p;velocity=(p-prev)/dt;speed=velocity.magnitude;
            float fieldYaw=side<0?0:180;
            float bearing=Mathf.Atan2(-side*offset.x,Mathf.Max(.15f,-side*offset.z))*Mathf.Rad2Deg;
            if(defending) yaw=Mathf.MoveTowardsAngle(yaw,fieldYaw+Mathf.Clamp(bearing,-38,38),480*dt);
            else if(backpedaling) yaw=Mathf.MoveTowardsAngle(yaw,fieldYaw,540*dt);
            else if(speed>.25f) yaw=Mathf.MoveTowardsAngle(yaw,Mathf.Atan2(velocity.x,velocity.z)*Mathf.Rad2Deg,540*dt);
            transform.rotation=Quaternion.Euler(0,yaw,0);
            lookYaw=Mathf.MoveTowards(lookYaw,defending?Mathf.Clamp(Mathf.DeltaAngle(yaw,fieldYaw+bearing),-48,48):0,dt*400);
            float pitch=Mathf.Atan2(1.55f-offset.y,Mathf.Max(.2f,new Vector2(offset.x,offset.z).magnitude))*Mathf.Rad2Deg;
            lookPitch=Mathf.MoveTowards(lookPitch,defending?Mathf.Clamp(pitch,-32,32)-6-speed*1.5f:0,dt*280);
            idleClock+=dt;
            ready=Mathf.MoveTowards(ready,defending?1:0,dt*8);
            backpedalBlend=Mathf.MoveTowards(backpedalBlend,backpedaling?1:0,dt*8);
            float lateral=Vector3.Dot(velocity,transform.right);
            float cross=defending && !backpedaling && Mathf.Abs(velocity.x)>Mathf.Abs(velocity.z)*1.4f ?
                Mathf.InverseLerp(2.6f,4.35f,Mathf.Abs(lateral)) : 0;
            crossover=Mathf.MoveTowards(crossover,cross,dt*7);
            Prepare(shotIn,speed,dt);
            kickBlend=Mathf.MoveTowards(kickBlend,0,dt*(recoveryStyle==3?2.1f:5f));
            if(defending)
            {
                float swing=DefensiveSteps(dt,speed,lateral,braking);
                Pose(false,speed,swing,stepLeft?-1:1);
                return;
            }
            float stride=Mathf.Lerp(Mathf.Lerp(.29f,.16f,Mathf.Clamp01(speed/5)),.14f,backpedalBlend);
            if(!stepping)
            {
                Vector3 f=stepLeft?leftFoot:rightFoot;
                Vector3 desired=p+transform.right*(stepLeft?-.13f:.13f)+velocity*stride*.75f;
                desired.y=.065f;
                if(Vector3.Distance(f,desired)>.075f)
                {
                    stepping=true;stepAge=0;stepDuration=stride;leftStart=leftFoot;rightStart=rightFoot;stepTarget=desired;
                }
            }
            float phase=0;
            if(stepping)
            {
                stepAge+=dt;phase=Mathf.Clamp01(stepAge/stepDuration);
                Vector3 desired=p+transform.right*(stepLeft?-.13f:.13f)+velocity*(stepDuration-stepAge+.075f);
                desired.y=.065f;stepTarget=Vector3.Lerp(stepTarget,desired,Mathf.Clamp01(dt*18));
                Vector3 f=Vector3.Lerp(stepLeft?leftStart:rightStart,stepTarget,Mathf.SmoothStep(0,1,phase));
                f.y+=Mathf.Sin(Mathf.PI*phase)*Mathf.Lerp(Mathf.Lerp(.055f,.20f,Mathf.Clamp01(speed/5)),.10f,backpedalBlend);
                if(stepLeft)leftFoot=f;else rightFoot=f;
                if(phase>=1){stepping=false;stepLeft=!stepLeft;}
            }

            Pose(holding,speed,phase,stepLeft?-1:1);
        }
        void Pose(bool holding,float speed,float phase,int sign)
        {
            float moving=Mathf.Clamp01(speed/4.8f),stride=stepping?Mathf.Sin(Mathf.PI*phase):0;
            float dip=(1-moving)*.035f+stride*.035f+backpedalBlend*.07f, hipY=.93f-dip;
            float idle=ready*(1-moving);
            float sway=idle*Mathf.Sin(idleClock*3.6f);
            float breath=idle*Mathf.Sin(idleClock*5.1f);
            hipY-=ready*(.095f+.05f*moving+.052f*brake)+load+.009f*breath;
            float lateralRecover=recoveryStyle==3?kickBlend:0;
            visual.localRotation=Quaternion.Euler(moving*8+ready*6-lateralRecover*9,-lateralRecover*20,-Vector3.Dot(velocity,transform.right)*.8f+lateralRecover*12);
            visual.localPosition=new Vector3(.022f*sway,hop,0);
            hips.localPosition=new Vector3(0,hipY,0);
            chest.localPosition=new Vector3(0,hipY+.34f,.045f*moving);
            chest.localRotation=Quaternion.Euler(0,-sign*stride*8*moving,sign*stride*3);
            head.localPosition=new Vector3(0,hipY+.72f,.04f*moving);
            head.localRotation=Quaternion.Euler(lookPitch,lookYaw,0);
            Vector3 lf=visual.InverseTransformPoint(leftFoot),rf=visual.InverseTransformPoint(rightFoot);
            lf.y+=hop; rf.y+=hop;
            Leg(-1,lf,hipY,lUpper,lLower,lBoot);
            Leg(1,Vector3.Lerp(rf,new Vector3(.50f,.54f,.56f),lateralRecover),hipY,rUpper,rLower,rBoot);
            if(lateralRecover>0)rBoot.localRotation=Quaternion.Slerp(rBoot.localRotation,Quaternion.Euler(12,-20,0),lateralRecover);
            float one=holding?Mathf.SmoothStep(0,1,Mathf.InverseLerp(3.0f,4.3f,speed)):0;
            Vector3 lh=new Vector3(-.27f,hipY+.17f,.20f+sign*stride*.20f*moving),rh=new Vector3(.27f,hipY+.17f,.20f-sign*stride*.20f*moving);
            if(holding)
            {
                lh=Vector3.Lerp(new Vector3(-.105f,hipY+.25f,.30f),new Vector3(-.33f,hipY+.15f,.02f+sign*stride*.22f),one);
                rh=Vector3.Lerp(new Vector3(.105f,hipY+.25f,.30f),new Vector3(.31f,hipY+.13f,.19f),one);
            }
            if(!holding)
            {
                float reach=.31f+.012f*breath;
                float lift=hipY+.35f+.018f*sway;
                float pump=sign*stride*(.045f+.085f*crossover);
                lh=Vector3.Lerp(lh,new Vector3(-.33f,lift,reach+pump),ready);
                rh=Vector3.Lerp(rh,new Vector3(.33f,lift,reach-pump),ready);
            }
            if(!holding) lh=Vector3.Lerp(lh,new Vector3(-.35f,hipY+.42f,.29f+sign*stride*.06f),backpedalBlend);
            if(!holding) rh=Vector3.Lerp(rh,new Vector3(.35f,hipY+.42f,.29f-sign*stride*.06f),backpedalBlend);
            lh=Vector3.Lerp(lh,new Vector3(-.44f,1.13f,.10f),lateralRecover);
            rh=Vector3.Lerp(rh,new Vector3(.30f,1.02f,.38f),lateralRecover);
            Arms(lh,rh,hipY);
            Vector3 gripLocal=Vector3.Lerp((lh+rh)*.5f+Vector3.forward*.025f,rh+new Vector3(-.07f,.085f,.025f),one*(1-backpedalBlend));
            grip=transform.InverseTransformPoint(visual.TransformPoint(gripLocal));
        }
        static void Segment(Transform t,Vector3 a,Vector3 b,float width)
        {
            Vector3 d=b-a;t.localPosition=(a+b)*.5f;t.localRotation=d.sqrMagnitude>.000001f?Quaternion.FromToRotation(Vector3.up,d.normalized):Quaternion.identity;
            t.localScale=new Vector3(width,Mathf.Max(.035f,d.magnitude*.5f),width);
        }
        static Vector3 Knee(Vector3 hip,Vector3 ankle,float a,float b,Vector3 pole)
        {
            Vector3 d=ankle-hip;float length=Mathf.Clamp(d.magnitude,.03f,a+b-.001f);
            Vector3 n=d.sqrMagnitude>.0001f?d.normalized:Vector3.down;
            Vector3 v=Vector3.ProjectOnPlane(pole,n).normalized;
            if(v.sqrMagnitude<.001f)v=Vector3.forward;
            float along=(a*a-b*b+length*length)/(2*length),bend=Mathf.Sqrt(Mathf.Max(0,a*a-along*along));
            return hip+n*along+v*bend;
        }
        void Leg(int side,Vector3 ankle,float hipY,Transform upper,Transform lower,Transform boot)
        {
            Vector3 hip=new Vector3(side*.125f,hipY,0),delta=ankle-hip;
            if(delta.magnitude>.86f)ankle=hip+delta.normalized*.86f;
            Vector3 knee=Knee(hip,ankle,.45f,.42f,Vector3.forward);
            Segment(upper,hip,knee,.205f);Segment(lower,knee,ankle,.135f);
            boot.localPosition=ankle+new Vector3(0,-.018f,.065f);boot.localRotation=Quaternion.Euler(stepping&&side==(stepLeft?-1:1)?-15*Mathf.Sin(Mathf.PI*stepAge/Mathf.Max(.01f,stepDuration)):0,0,0);
        }
        void Arms(Vector3 left,Vector3 right,float hipY)
        {
            for(int i=0;i<2;i++)
            {
                int side=i==0?-1:1;Vector3 shoulder=new Vector3(side*.24f,hipY+.53f,0),hand=i==0?left:right;
                Vector3 d=hand-shoulder;if(d.magnitude>.57f)hand=shoulder+d.normalized*.57f;
                Vector3 elbow=Knee(shoulder,hand,.31f,.29f,new Vector3(side*.4f,-1,-.6f));
                Segment(i==0?lArm:rArm,shoulder,elbow,.115f);Segment(i==0?lFore:rFore,elbow,hand,.09f);
                (i==0?lHand:rHand).localPosition=hand;
            }
        }
        public void KickPose(int style,float age,float contact)
        {
            float t=Mathf.Clamp01(age/contact),chamber=Mathf.Sin(Mathf.PI*t);
            float hipY=.91f-.04f*chamber;
            visual.localRotation=Quaternion.Euler(style==1?12*chamber:style==3?-10*chamber:-7*chamber,style==3?-20*t:style==0?24*t:0,style==3?12*chamber:0);
            visual.localPosition=style==3?Vector3.left*(.10f*chamber):Vector3.zero;
            Vector3 support=visual.InverseTransformPoint(leftFoot);
            if(style==3)support+=new Vector3(-.14f,0,.08f);
            Vector3 strike=Vector3.Lerp(new Vector3(.16f,.08f,-.35f),new Vector3(style==3?.50f:.18f,style==3?.54f:style==2?.40f:.13f,.58f),t);
            strike.y+=chamber*(style==3?.07f:.19f);Leg(-1,support,hipY,lUpper,lLower,lBoot);Leg(1,strike,hipY,rUpper,rLower,rBoot);
            if(style==3)
            {
                rBoot.localRotation=Quaternion.Euler(12,-20,0);
                chest.localRotation=Quaternion.Euler(0,-12*t,8*chamber);
                head.localRotation=Quaternion.Euler(8,18,0);
                float release=Mathf.SmoothStep(0,1,Mathf.InverseLerp(.50f,.72f,t));
                Vector3 left=Vector3.Lerp(new Vector3(.02f,1.17f,.34f),new Vector3(-.44f,1.13f,.08f),release);
                Vector3 right=Vector3.Lerp(new Vector3(.40f,1.15f,.36f),new Vector3(.48f,1.08f,.15f),release);
                Arms(left,right,hipY);
                grip=transform.InverseTransformPoint(visual.TransformPoint((lHand.localPosition+rHand.localPosition)*.5f));
            }
            else Arms(new Vector3(-.43f,1.14f,.14f),new Vector3(.23f,1.02f,.41f),hipY);
        }
        public Vector3 DropPoint(int style,float t)
        {
            Vector3 end=new Vector3(style==3?.50f:.18f,style==3?.64f:style==2?.42f:.13f,.62f);
            Vector3 start=style==3?new Vector3(.30f,1.15f,.36f):new Vector3(.12f,1.24f,.35f);
            Vector3 point=Vector3.Lerp(start,end,t);
            if(style==1)point.y=t<.80f?Mathf.Lerp(start.y,.11f,t/.8f):Mathf.Lerp(.11f,.17f,(t-.8f)/.2f);
            return style==3?visual.TransformPoint(point):transform.TransformPoint(point);
        }
        public void FinishKick(int style){kickBlend=1;recoveryStyle=style;}
        public enum SaveStyle { Collapse, Slide, Lateral, FullStretch, TopHand, Cross, Foot, Vertical }
        public SaveStyle Style { get; private set; }
        public float DiveDuration { get; private set; }
        public float LandingTime { get; private set; }
        public string DiveLabel { get; private set; }
        public const float ContactTime=.42f;
        Vector3 diveOrigin;
        float gap, targetY, travel, contactRoll, contactHip;
        bool grounded => Style==SaveStyle.Cross || Style==SaveStyle.Foot;

        // Offset is relative to the keeper's right. Both goals use the same technique.
        public void BeginDive(float offset,float height,float speed,float flightTime)
        {
            diving=true;
            diveOrigin=Position;
            diveSide=offset<0?-1:1;
            gap=Mathf.Abs(offset);
            targetY=Mathf.Clamp(height,.11f,2.85f);
            bool close=flightTime<.60f;
            if(gap<=.43f && targetY>1.4f) Style=SaveStyle.Vertical;
            else if(targetY<.52f && gap>.22f && gap<=1.15f && (speed>=18 || close)) Style=SaveStyle.Foot;
            else if(gap<=.43f || (close && gap<.8f && targetY<1.35f)) Style=SaveStyle.Cross;
            else if(targetY<.72f) Style=gap<1.38f?SaveStyle.Collapse:SaveStyle.Slide;
            else if(targetY>=1.78f && gap>=1.45f) Style=SaveStyle.TopHand;
            else if(gap>=2.05f || targetY>1.4f) Style=SaveStyle.FullStretch;
            else Style=SaveStyle.Lateral;

            void Profile(string label,float land,float recovery,float angle,float reach)
            {
                DiveLabel=label;
                LandingTime=land;
                DiveDuration=land+recovery;
                contactRoll=angle;
                travel=Mathf.Clamp(gap-reach,0,2.03f);
            }
            switch(Style)
            {
                case SaveStyle.Collapse: Profile("DERRUMBE",.47f,.45f,82,.78f); break;
                case SaveStyle.Slide: Profile("RASANTE",.53f,.65f,88,1.00f); break;
                case SaveStyle.Lateral: Profile("VUELO LATERAL",.65f,.85f,60,.78f); break;
                case SaveStyle.FullStretch: Profile("PALOMITA",.78f,1.15f,68,.99f); break;
                case SaveStyle.TopHand: Profile("MANO CAMBIADA",.81f,1.40f,56,.72f); break;
                case SaveStyle.Vertical: Profile("SALTO VERTICAL",.70f,.50f,0,.12f); break;
                case SaveStyle.Foot: Profile("PARADA CON EL PIE",.49f,.38f,0,.73f); break;
                default: Profile("BLOQUEO EN CRUZ",.48f,.25f,0,.27f); break;
            }
            // Rotate around the hips. Keep the outside glove above the turf.
            float rise=Style==SaveStyle.TopHand?.82f:Style==SaveStyle.FullStretch?.42f:.48f;
            contactHip=grounded?.49f:Style==SaveStyle.Vertical?Mathf.Clamp(targetY-.97f,.82f,1.48f):
                Mathf.Clamp(targetY-rise,.23f,1.58f);
            velocity=Vector3.zero;
            stepping=false;
            held=backpedalBlend=kickBlend=0;
            ready=crossover=brake=hop=load=lookYaw=lookPitch=0;
            diveLeftHand=lHand.localPosition;
            diveRightHand=rHand.localPosition;
        }

        static float Phase(float age,float start,float end)
        {
            return Mathf.SmoothStep(0,1,Mathf.InverseLerp(start,end,age));
        }

        public void Dive(float age,float dt,bool holding,float holdAge,bool rival=false)
        {
            bool low=Style==SaveStyle.Collapse || Style==SaveStyle.Slide;
            bool high=Style==SaveStyle.TopHand || Style==SaveStyle.FullStretch;
            bool upright=grounded || Style==SaveStyle.Vertical;
            float push=Phase(age,0,.09f);
            float extend=Phase(age,.055f,ContactTime);
            float land=Phase(age,ContactTime,LandingTime);
            float recovery=Mathf.InverseLerp(LandingTime,DiveDuration,age);
            float kneel=upright?0:Phase(recovery,high?.26f:.12f,.64f);
            float stand=Phase(recovery,upright?.08f:.55f,1f);
            float active=extend*(1-stand);
            float slide=upright?0:Style==SaveStyle.Collapse?.055f:low?.31f:.22f;
            float distance=travel*extend+slide*Phase(age,ContactTime,LandingTime+.18f);
            float facing=rival?-1:1;
            Vector3 p=diveOrigin+Vector3.right*(facing*diveSide*distance);
            p.x=Mathf.Clamp(p.x,-4.13f,4.13f);
            transform.position=p;
            yaw=Mathf.MoveTowardsAngle(yaw,rival?180:0,dt*720);
            transform.rotation=Quaternion.Euler(0,yaw,0);

            float roll=diveSide*extend*(Mathf.Lerp(contactRoll,upright?0:86,land)*(1-kneel)+14*kneel*(1-stand));
            float lean=12*push*(1-extend)+18*kneel*(1-stand);
            float hipY=.895f-.14f*push*(1-extend)-.34f*kneel*(1-stand);
            float hipHeight=Mathf.Lerp(hipY,contactHip,extend);
            if(upright)
            {
                if(!grounded) hipHeight=Mathf.Lerp(hipHeight,.73f,land);
                hipY=Mathf.Lerp(Mathf.Min(hipHeight,.895f),.895f,stand);
                hipHeight=Mathf.Lerp(hipHeight,.895f,stand);
            }
            else
            {
                hipHeight=Mathf.Lerp(hipHeight,.23f,land);
                hipHeight=Mathf.Lerp(hipHeight,hipY,kneel);
            }
            visual.localRotation=Quaternion.Euler(lean,0,-roll);
            visual.localPosition=Vector3.up*hipHeight-visual.localRotation*(Vector3.up*hipY);
            hips.localPosition=new Vector3(0,hipY,0);
            chest.localPosition=new Vector3(0,hipY+.34f,0);
            head.localPosition=new Vector3(0,hipY+.72f,0);

            Vector3 Ankle(int leg)
            {
                float tuck=leg==diveSide ? .24f : .09f;
                if(low) tuck=leg==diveSide ? .32f : .035f;
                if(high) tuck=leg==diveSide ? .08f : .37f;
                Vector3 planted=new Vector3(leg*.14f,.065f,0);
                Vector3 trailing=new Vector3(leg*.14f,.08f+tuck,-tuck);
                if(grounded)
                {
                    bool strike=Style==SaveStyle.Foot && leg==diveSide;
                    float spread=strike ? Mathf.Clamp(gap-travel,.32f,.78f) :
                        Style==SaveStyle.Cross ? (leg==diveSide?.66f:.38f) : .28f;
                    if(Style==SaveStyle.Cross && leg!=diveSide && targetY<.52f)
                        return Vector3.Lerp(planted,new Vector3(-leg*.09f,.08f,.18f),active);
                    return Vector3.Lerp(planted,new Vector3(leg*spread,strike?Mathf.Max(.085f,targetY):.07f,
                        strike?.19f:leg==diveSide?.12f:-.17f),active);
                }
                if(upright) return planted+new Vector3(leg*.08f,.12f,-.18f)*extend*(1-land);
                if(Style==SaveStyle.Collapse) trailing=new Vector3(leg*.12f,.38f,-.28f);
                Vector3 foot=Vector3.Lerp(planted,trailing,extend*(1-kneel));
                foot.z+=(leg==diveSide?-.31f:.19f)*kneel*(1-stand);
                return foot;
            }
            Vector3 AboveTurf(Vector3 point,float floor)
            {
                Vector3 world=visual.TransformPoint(point);
                if(world.y>=floor) return point;
                world.y=floor;
                return visual.InverseTransformPoint(world);
            }
            Leg(-1,AboveTurf(Ankle(-1),.065f),hipY,lUpper,lLower,lBoot);
            Leg(1,AboveTurf(Ankle(1),.065f),hipY,rUpper,rLower,rBoot);

            // Close both gloves around the ball, then draw it into the chest.
            float gather=holding ? Phase(holdAge,0,.28f) : 0;
            float reach=Phase(age,0,low?.15f:.21f);
            // Aim in the rotated torso frame. Arm length is constrained by Arms().
            Vector3 aim=Quaternion.Inverse(Quaternion.Euler(0,0,-diveSide*contactRoll))*
                new Vector3(diveSide*(gap-travel),targetY-contactHip,.25f);
            Vector3 Hand(int arm,Vector3 start)
            {
                Vector3 stretched=Vector3.up*hipY+aim+Vector3.right*(arm*.094f);
                bool near=arm==diveSide;
                if(Style==SaveStyle.TopHand)
                    stretched=near ? new Vector3(arm*.38f,hipY+.48f,.24f) : Vector3.up*hipY+aim;
                if(Style==SaveStyle.FullStretch && !near)
                    stretched=new Vector3(arm*.23f,hipY+.81f,.19f);
                if(Style==SaveStyle.Foot)
                    stretched=new Vector3(arm*.56f,hipY+(near?.32f:.68f),.18f);
                if(Style==SaveStyle.Cross)
                    stretched=new Vector3(arm*.63f,hipY+(near?.52f:.39f),.27f);
                Vector3 protect=new Vector3(arm*.105f,hipY+.35f,.29f);
                Vector3 rest=new Vector3(arm*.27f,hipY+.17f,.20f);
                Vector3 carry=new Vector3(arm*.105f,hipY+.25f,.30f);
                Vector3 hand=Vector3.Lerp(start,stretched,reach);
                hand=Vector3.Lerp(hand,rest,Phase(age,LandingTime-.07f,DiveDuration-.1f));
                if(!upright && arm==diveSide && !holding)
                {
                    float brace=Phase(recovery,.08f,.46f)*(1-Phase(recovery,.54f,.86f));
                    hand=Vector3.Lerp(hand,new Vector3(arm*.32f,hipY-.01f,.19f),brace);
                }
                return AboveTurf(Vector3.Lerp(hand,Vector3.Lerp(protect,carry,stand),gather),.08f);
            }
            Arms(Hand(-1,diveLeftHand),Hand(1,diveRightHand),hipY);
            Vector3 center=(lHand.localPosition+rHand.localPosition)*.5f+Vector3.forward*.025f;
            grip=transform.InverseTransformPoint(visual.TransformPoint(center));
        }

        public void EndDive()
        {
            if(!diving)return;
            diving=false;
            leftFoot=Position-transform.right*.14f;
            rightFoot=Position+transform.right*.14f;
            leftFoot.y=rightFoot.y=.065f;
            visual.localRotation=Quaternion.identity;
            visual.localPosition=Vector3.zero;
        }
        public bool TryReach(Vector3 p,float speed,bool grabCommand,bool inDive,out bool grab,bool assist=false)
        {
            grab=false;
            Vector3 local=transform.InverseTransformPoint(p);
            if(!inDive&&p.y<.50f&&speed<5.8f&&Mathf.Abs(local.z)<.66f&&Mathf.Abs(local.x)<.63f){grab=true;return true;}
            if(inDive && grounded)
            {
                // A shin or boot always parries. Never transfer a kick to the gloves.
                bool LegHit(Transform shin,Transform boot)
                {
                    Vector3 knee=shin.TransformPoint(Vector3.down);
                    Vector3 segment=boot.position-knee;
                    float t=Mathf.Clamp01(Vector3.Dot(p-knee,segment)/Mathf.Max(.001f,segment.sqrMagnitude));
                    return Vector3.Distance(p,knee+segment*t)<.21f;
                }
                if(LegHit(lLower,lBoot) || LegHit(rLower,rBoot)) return true;
                if(Style==SaveStyle.Cross && Vector3.Distance(p,hips.position)<.33f) return true;
            }
            float gloveDistance=Mathf.Min(Vector3.Distance(p,lHand.position),Vector3.Distance(p,rHand.position));
            if(gloveDistance<(assist ? .40f : .28f))
            {
                bool parry=inDive && (Style==SaveStyle.TopHand || grounded);
                grab=!parry && (grabCommand||inDive) && speed<22f;
                return true;
            }
            if(assist && inDive)
            {
                // A ball brushing the outstretched arms can still be parried.
                Vector3 arm=(lHand.position+rHand.position)*.5f-chest.position;
                float along=Mathf.Clamp01(Vector3.Dot(p-chest.position,arm)/Mathf.Max(.001f,arm.sqrMagnitude));
                if(Vector3.Distance(p,chest.position+arm*along)<.30f) return true;
            }
            if(Vector3.Distance(p,chest.position)<.34f){grab=grabCommand&&speed<19.5f;return true;}
            return false;
        }
    }
}
