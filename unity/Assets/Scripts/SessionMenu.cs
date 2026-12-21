using UnityEngine;

namespace MotionKeeper3D
{
    public sealed partial class MotionKeeperGame
    {
        bool sessionOpen, sound;
        float pauseStart;
        int nextMode, nextLevel, nextWeather;
        GUIStyle menuFont;
        AudioSource speaker;
        readonly AudioClip[] cues=new AudioClip[4];

        void InitSession()
        {
            reactionMode=Mathf.Clamp(PlayerPrefs.GetInt("mk3d.reaction",0),0,2);
            sound=PlayerPrefs.GetInt("mk3d.sound",1)!=0;
            deadZone=PlayerPrefs.GetFloat("mk3d.deadZone",.18f);
            matchCamera.gameObject.AddComponent<AudioListener>();
            speaker=gameObject.AddComponent<AudioSource>();
            int[] frequencies={98,440,168,330};
            for(int i=0;i<cues.Length;i++)
            {
                float[] samples=new float[i==1 || i==2 ? 5400 : 2100];
                float phase=0;
                for(int j=0;j<samples.Length;j++)
                {
                    float t=(float)j/samples.Length;
                    phase+=Mathf.PI*2*frequencies[i]*Mathf.Lerp(1,i==1?1.6f:.36f,t)/24000;
                    samples[j]=.16f*Mathf.Sin(phase)*(1-t)*(1-t);
                }
                cues[i]=AudioClip.Create("Cue "+i,samples.Length,1,24000,false);
                cues[i].SetData(samples,0);
            }
        }

        void PlayCue(int index)
        {
            if(sound && speaker && cues[index]) speaker.PlayOneShot(cues[index]);
        }

        void OpenSession()
        {
            nextMode=(int)mode;
            nextLevel=level;
            nextWeather=(int)weather;
            pauseStart=Time.unscaledTime;
            sessionOpen=true;
            charging=false;
            touchShootFinger=cameraFinger=-1;
            touchMoveInput=moveInput=Vector3.zero;
            Time.timeScale=0;
        }

        void CloseSession(bool starting=false)
        {
            if(!starting && !Training) MKInput(31);
            if(Training && owner==Possession.Free) shotTime+=Time.unscaledTime-pauseStart;
            sessionOpen=false;
            Time.timeScale=1;
        }

        void DrawSession(float w,float h,Color ink,Color lime)
        {
            if(menuFont==null) menuFont=new GUIStyle(selectedStyle){fontSize=18};
            Panel(new Rect(0,0,w,h),new Color(.01f,.04f,.08f,.76f));
            float x=w*.5f-372,y=h*.5f-264;
            Vector2 tap=new Vector2(-1,-1);
            if(Event.current.type==EventType.Repaint && Input.touchCount>0)
            {
                Touch finger=Input.GetTouch(0);
                if(finger.phase==TouchPhase.Began)
                    tap=new Vector2(finger.position.x*w/Screen.width,(Screen.height-finger.position.y)*h/Screen.height);
            }
            Color tile=new Color(.10f,.22f,.25f);
            TouchLayout.Round(new Rect(x-24,y-16,792,560),ink,26);
            void Heading(string label,float top)
            {
                GUI.color=lime;
                GUI.Label(new Rect(x,y+top,620,25),label,labelStyle);
                GUI.color=Color.white;
            }
            bool Button(float left,float top,float width,string label,bool selected=false)
            {
                Rect r=new Rect(x+left,y+top,width,54);
                TouchLayout.Round(r,selected?lime:tile,12);
                GUI.color=selected?ink:Color.white;
                bool clicked;
                if(touchMode){GUI.Label(r,label,menuFont);clicked=r.Contains(tap);}
                else clicked=GUI.Button(r,label,menuFont);
                GUI.color=Color.white;
                return clicked;
            }
            GUI.Label(new Rect(x,y+3,392,40),"MOTION KEEPER   /   SESIÓN",titleStyle);
            if(Button(406,-4,338,"REACCIÓN   ·   "+reactionLabels[reactionMode]))
            {
                reactionMode=(reactionMode+1)%reactionLabels.Length;
                Debug.Log("Reaction preset "+reactionMode);
                PlayerPrefs.SetInt("mk3d.reaction",reactionMode);
                PlayerPrefs.Save();
            }
            Heading("ENTRENAMIENTO",53);
            for(int i=0;i<4;i++)
                if(Button(188*i,82,180,modes[i],nextMode==i))
                {
                    nextMode=i;
                    if(i!=1) nextLevel=Mathf.Min(nextLevel,2);
                }
            string[] descriptions={"Despejes sin límite. Apunta, carga y suelta.","Duelo contra la CPU. Gana quien marque tres goles.",
                "18 tiros con efecto y una barrera de cuatro defensas.","18 disparos rasos con obstáculos y desvíos."};
            GUI.Label(new Rect(x,y+141,744,27),descriptions[nextMode],selectedStyle);
            Heading("DIFICULTAD",173);
            if(nextMode==0) GUI.Label(new Rect(x,y+203,744,54),"Práctica libre",selectedStyle);
            else for(int i=0;i<(nextMode==1?4:3);i++)
                if(Button(188*i,203,180,levels[i],nextLevel==i)) nextLevel=i;
            Heading("CLIMA Y SONIDO",272);
            for(int i=0;i<3;i++)
                if(Button(188*i,301,180,climates[i],nextWeather==i)) nextWeather=i;
            if(Button(564,301,180,sound?"CON SONIDO":"SIN SONIDO"))
            {
                sound=!sound;
                PlayerPrefs.SetInt("mk3d.sound",sound?1:0);
                PlayCue(1);
            }
            if(nextMode>=2 || tracking!=0)
            {
                string camera=tracking>0 ? "APAGAR CÁMARA" : "CUERPO · ACTIVAR CÁMARA";
                if(Button(0,378,321,camera,tracking>0)) MKInput(tracking>0?31:30);
            }
            else GUI.Label(new Rect(x,y+376,328,54),"ATAJA con un toque o Espacio",selectedStyle);
            if(padConnected)
            {
                if(Button(346,378,398,"MANDO  ·  ZONA MUERTA "+Mathf.RoundToInt(deadZone*100)+"%"))
                {
                    deadZone=deadZone>=.34f?.05f:Mathf.Min(.35f,deadZone+.05f);
                    PlayerPrefs.SetFloat("mk3d.deadZone",deadZone);
                }
            }
            else GUI.Label(new Rect(x+335,y+376,410,54),tracking==1?"Cargando detector…":tracking==2?"Centra el torso y las manos":tracking==3?"Cuerpo detectado":tracking<0?"No se pudo activar la cámara":"Teclado y táctil  ·  Pulsa un botón del mando",selectedStyle);
            if(Button(0,451,232,"VOLVER")) CloseSession();
            if(Button(244,451,500,"INICIAR SESIÓN",true))
            {
                if(nextMode<2 && tracking!=0) MKInput(31);
                level=nextLevel;
                weather=(Weather)nextWeather;
                CloseSession(true);
                ResetMatch((Mode)nextMode);
            }
        }
    }
}
