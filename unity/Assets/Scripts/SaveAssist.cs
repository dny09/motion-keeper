using UnityEngine;

namespace MotionKeeper3D
{
    public sealed partial class MotionKeeperGame
    {
        int reactionMode;
        readonly string[] reactionLabels={"MÁS TIEMPO","NORMAL","SIN PAUSA"};
        float reboundWindow, pursuit;
        bool quickRise, reboundTap;
        const float RiseRate=1.85f;

        public static float ReactionScale(int setting,float eta,bool reacting)
        {
            if(!reacting || setting==2) return 1;
            if(setting==0) return eta<=1.25f ? .45f : 1;
            return eta<=1.1f ? .60f : 1;
        }

        // A horizontal swipe selects a side. A diagonal also locks the height.
        public static int ResolveSave(int chosen,int hint,bool assisted,float eta)
        {
            if(chosen<0 || (hint>=0 && eta>DiveLead)) return -1;
            if(hint>=0 && (assisted || (chosen/3==1 && chosen%3==hint%3))) return hint;
            return chosen;
        }

        bool NeedsCorrection => bufferedSave>=0 && !followSaveHint && saveZone>=0 &&
            (bufferedSave%3!=saveZone%3 || (bufferedSave/3!=1 && bufferedSave/3!=saveZone/3));

        bool CanRecover => reboundWindow>0 && mode==Mode.Duel && owner==Possession.Free &&
            ball.position.z<0 && saveZone<0 && !quickRise && pursuit<=0 &&
            (ball.position-player.Position).sqrMagnitude<=25;

        void ClearRebound()
        {
            reboundWindow=pursuit=0;
            quickRise=reboundTap=false;
        }

        public static float RecoveryStep(float age,float landingTime,bool requested,float step)
        {
            return requested && age>=landingTime ? step*RiseRate : step;
        }

        void RequestRecovery()
        {
            reboundWindow=0;
            quickRise=diveAge>0;
            pursuit=1.1f;
        }

        public static Vector3 ChaseRebound(Vector3 keeper,Vector3 position,Vector3 velocity)
        {
            Vector3 delta=position-keeper;
            delta.y=0;
            if(position.z>=0 || delta.sqrMagnitude>25) return Vector3.zero;
            Vector3 lead=Vector3.ClampMagnitude(new Vector3(velocity.x,0,velocity.z)*.12f,.65f);
            return Vector3.ClampMagnitude((delta+lead)*2,1);
        }
    }
}
