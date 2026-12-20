using UnityEngine;
namespace ArcaneArchive.Core
{
    public sealed partial class BossEncounter
    {
        float knightDashBudget;
        bool knightDashContact;
        int knightMobilityChain;
        readonly Vector3[] knightSpearTargets=new Vector3[3];
        readonly bool[] knightSpearLocked=new bool[3];
        const float SpearCueLead = .4f;
        bool spearCuePlayed;

        // Both the HUD cue and the visible lances follow the actual release times.
        public bool KnightSpearVisible(int index)
        {
            if(knightMove!=KnightMove.SealBolts || (CurrentState!=State.Telegraph && CurrentState!=State.Attack) ||
               index<0 || index>=knightSpec.impacts.Length)return false;
            float until=knightSpec.impacts[index]+(CurrentState==State.Telegraph?knightSpec.warning:0)-stateTime;
            return until>0 && (!KnightExtended || until<=SpearCueLead);
        }
        public float KnightDashBudget=>knightDashBudget;
        public Vector3 KnightSpearTarget(int i)=>knightSpearTargets[Mathf.Clamp(i,0,2)];
        public Vector3 KnightSpearOrigin(int i)=>arena.boss.position+Vector3.up*(i==1?2.8f:2.25f)+arena.boss.right*(i-1)*.85f;
        static bool IsPursuit(KnightMove move)=>move==KnightMove.SealThrust||move==KnightMove.LeapCleave||move==KnightMove.BlinkChase;
        void ResetKnightUpgrade()
        {
            if(!KnightExtended)return;
            spearCuePlayed=false;
            knightDashContact=false;knightDashBudget=Mathf.Clamp(HorizontalDistance(knightOrigin,transform.position)-2.5f,0,knightDefinition.thrustTravel);
            knightMobilityChain=IsPursuit(knightMove)?knightMobilityChain+1:0;
            for(int i=0;i<3;i++){knightSpearTargets[i]=transform.position+Vector3.up*1.2f;knightSpearLocked[i]=false;}
        }
        void TickKnightUpgradeWarning()
        {
            if(!KnightExtended)return;
            if(knightMove==KnightMove.SealThrust && stateTime<knightSpec.warning-knightSpec.lockTime)
                knightDashBudget=Mathf.Clamp(HorizontalDistance(knightOrigin,knightTarget)-2.5f,0,knightDefinition.thrustTravel);
            TickKnightSpearAim();
        }
        void TickKnightSpearAim()
        {
            if(!KnightExtended || knightMove!=KnightMove.SealBolts)return;
            if(!spearCuePlayed && KnightSpearVisible(0))
            {
                spearCuePlayed=true;
                float span=knightSpec.impacts[knightSpec.impacts.Length-1]-knightSpec.impacts[0];
                Feedback(knightSpec.hint,SpearCueLead+span+.35f);
                PlaySound(definition.warningSound,.3f);
            }
            float elapsed=CurrentState==State.Telegraph?stateTime:knightSpec.warning+stateTime;
            for(int i=0;i<3;i++)if(!knightSpearLocked[i])
            {
                knightSpearTargets[i]=transform.position+Vector3.up*1.2f;
                if(elapsed>=knightSpec.warning+knightSpec.impacts[i]-.2f)knightSpearLocked[i]=true;
            }
        }
        void TickUpgradedThrust(float dt)
        {
            Vector3 before=arena.boss.position;
            float wanted=Mathf.Min(knightDashBudget,knightDefinition.thrustSpeed*stateTime);
            float requested=Mathf.Max(0,wanted-knightTravel);
            float moved=SweepBoss(knightForward,requested,false);knightTravel+=moved;
            bool stopped=knightTravel>=knightDashBudget-.001f || moved+.001f<requested;
            if(knightDashContact)return;
            Vector3 delta=transform.position-before;delta.y=0;
            bool inPath=InKnightStrip(delta,knightForward,moved+2.8f,knightSpec.width);
            if(inPath && Mathf.Abs(transform.position.y-before.y)<2 && HasClearShot(before+Vector3.up*1.3f,View.transform.position))
            {ReleaseUpgradedThrust();knightDashContact=true;combat.ReceiveHit(knightSpec.damage,arena.boss.position+Vector3.up*1.5f,true,-1,true);}
            else
            {
                if(stopped)ReleaseUpgradedThrust();
                if(CheckingDodge){Vector3 start=ActiveDodge.StartPosition-before;start.y=0;CheckDodge(InKnightStrip(start,knightForward,moved+2.8f,knightSpec.width),false);}
            }
        }
        void ReleaseUpgradedThrust()
        {
            if(knightImpact>0)return;
            knightImpact=1;KnightImpactCount++;
            if(knightVisual)knightVisual.Release(this,0);
            PlaySound(definition.shotSound,.25f);
        }
        bool TryChooseUpgradedKnightMove(out KnightMove selected)
        {
            selected=KnightMove.OathCombo;
            // Beginning another move clears attacks. Let every released spear finish its flight first.
            if(shots.Exists(shot=>shot.enemy))return false;
            float d=HorizontalDistance(arena.boss.position,transform.position);
            float[] weights=new float[11];
            weights[(int)KnightMove.OathCombo]=d<6?5:0;
            weights[(int)KnightMove.OrbitSweep]=d<8?3:0;
            weights[(int)KnightMove.SealThrust]=d>6?d>24?6:4:0;
            weights[(int)KnightMove.SealBolts]=d>10&&d<=41?d>24?7:4:0;
            weights[(int)KnightMove.LeapCleave]=d>7&&d<=26?3:0;
            weights[(int)KnightMove.BlinkChase]=d>5&&d<=16?2:0;
            weights[(int)KnightMove.BlinkBarrage]=d>7&&d<=38?3:0;
            weights[(int)KnightMove.Heavenfall]=Phase==2&&d<=38?2:0;
            // A second-stage follow-up still uses its complete telegraph and recovery.
            if(Phase==2)
            {
                if(knightLast==(int)KnightMove.SealBolts && d>6)weights[(int)KnightMove.SealThrust]*=2;
                if(knightLast==(int)KnightMove.BlinkBarrage)weights[(int)KnightMove.LeapCleave]*=2;
                if(knightLast==(int)KnightMove.OathCombo)weights[(int)KnightMove.Heavenfall]*=2;
            }
            float sum=0;
            for(int i=0;i<weights.Length;i++)
            {
                var move=(KnightMove)i;float cooldown=move==KnightMove.Heavenfall?12:IsPursuit(move)?7:move==KnightMove.SealBolts?5:move==KnightMove.BlinkBarrage?9:3;
                if(!knightDefinition.IsMoveEnabled(move)||i==knightLast||combatTime-knightUsedAt[i]<cooldown || knightMobilityChain>=2&&IsPursuit(move))weights[i]=0;
                sum+=weights[i];
            }
            selected=KnightMove.OathCombo;if(sum<=0)return false;
            float pick=Random.value*sum;
            for(int i=0;i<weights.Length;i++){pick-=weights[i];if(weights[i]>0&&pick<=0){selected=(KnightMove)i;knightLast=i;knightPattern++;return true;}}
            return false;
        }
    }
}
