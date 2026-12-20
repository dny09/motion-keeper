using UnityEngine;

namespace MotionKeeper3D
{
    public sealed partial class MotionKeeperGame
    {
#if UNITY_WEBGL && !UNITY_EDITOR
        [System.Runtime.InteropServices.DllImport("__Internal")]
        static extern float MKInput(int index);
#else
        static float MKInput(int index) => 0;
#endif
        bool padConnected, padShoot, padMenu, padStyle, stickReady=true;
        bool padPressed, padReleased;
        Vector3 extraMove;
        int inputZone=-1;
        int tracking;
        float deadZone=.18f;

        void PollControls()
        {
            padConnected=MKInput(0)>0;
            tracking=(int)MKInput(32);
            bool menu=MKInput(14)>.5f;
            if(menu && !padMenu)
            {
                if(sessionOpen) CloseSession(); else OpenSession();
            }
            padMenu=menu;
            bool shoot=MKInput(6)>.5f;
            padPressed=shoot && !padShoot;
            padReleased=!shoot && padShoot;
            padShoot=shoot;
            extraMove=Vector3.zero;
            inputZone=-1;
            if(sessionOpen) return;
            if(padConnected)
            {
                Vector2 axis=new Vector2(MKInput(1),-MKInput(2));
                if(axis.magnitude<deadZone) axis=Vector2.zero;
                axis+=new Vector2(MKInput(20)-MKInput(19),MKInput(17)-MKInput(18));
                extraMove=new Vector3(axis.x,0,axis.y);
                bool style=MKInput(8)>.5f;
                if(style && !padStyle) technique=(technique+1)%4;
                padStyle=style;
                Vector2 right=new Vector2(MKInput(3),MKInput(4));
                if(right.magnitude<deadZone) stickReady=true;
                if(right.magnitude>.5f)
                {
                    int zone=GestureZone(right);
                    if(owner==Possession.Player){aimCol=zone%3;aimRow=zone/3;}
                    else if(stickReady && saveZone>=0){inputZone=zone;stickReady=false;}
                }
                if(saveZone>=0 && (MKInput(12)>.5f || padPressed)) inputZone=saveZone;
                if(saveZone>=0 && MKInput(5)>.5f) inputZone=1;
                if(saveZone>=0 && MKInput(11)>.5f) inputZone=4;
            }
            if(Training && tracking==3)
            {
                extraMove.x=MKInput(33);
                if(saveZone>=0) inputZone=(int)MKInput(34);
            }
        }

        void DrawWeather(float w,float h)
        {
            if(weather==Weather.Rain)
            {
                for(int i=0;i<82;i++)
                {
                    float y=(i*113+Time.time*(370+i%5*48))%h;
                    Panel(new Rect((i*197+y*.12f)%w,y,1.4f,12),new Color(.63f,.86f,1,.38f));
                }
            }
            if(weather==Weather.Wind || tracking!=0)
            {
                string message=tracking==1?"CARGANDO CÁMARA":tracking==2?"MUESTRA TORSO Y MANOS":
                    tracking==3?"CUERPO ACTIVO":tracking<0?"CÁMARA NO DISPONIBLE":
                    wind<0?"VIENTO  <<":"VIENTO  >>";
                GUI.Label(new Rect(w*.5f-148,h-122,296,26),message,selectedStyle);
            }
        }
    }
}
