using UnityEngine;
using ArcaneArchive.Visuals;

namespace ArcaneArchive.Soulbinder
{
    // This detached visual never occupies a gameplay slot and carries no damage target.
    internal sealed class SoulRemnant : MonoBehaviour
    {
        SoulbinderLevel level;
        SoulVeil veil;
        int kind;
        float began, duration;
        Transform chest, head, arm;
        Quaternion chestPose, headPose, armPose;
        Vector3 origin, push;

        public void Begin(SoulbinderLevel owner,int index,Vector3 source)
        {
            level=owner;
            kind=index;
            began=owner.BattleTime;
            duration=index switch { 1=>.67f, 2=>.52f, 3=>.78f, 4=>.72f, _=>.56f };
            origin=transform.position;
            push=Vector3.ProjectOnPlane(origin-source,Vector3.up).normalized;
            chest=transform.Find("Pelvis/Chest");
            head=chest.Find("Head");
            arm=chest.Find(index==1?"UpperArmL":"UpperArmR");
            chestPose=chest.localRotation;
            headPose=head.localRotation;
            armPose=arm.localRotation;
            veil=new SoulVeil(transform);
            veil.Sample(0);
        }

        void LateUpdate()
        {
            if(!level || level.Model.Phase!=EncounterPhase.Combat || level.BattleTime<began)
            { Destroy(gameObject);return; }
            float t=Mathf.Clamp01((level.BattleTime-began)/duration);
            float bow=Mathf.SmoothStep(0,1,Mathf.InverseLerp(.13f,.88f,t));
            float hit=Mathf.Sin(Mathf.PI*Mathf.Clamp01(t*2.8f));
            float twist=kind switch { 0=>32,1=>-16,2=>-39,3=>10,_=>65 };
            float sag=kind switch { 0=>.32f,1=>.5f,2=>.23f,3=>.68f,_=>-.42f };
            transform.position=origin+push*(.07f*hit+.12f*bow)-Vector3.up*(sag*bow);
            chest.localRotation=chestPose*Quaternion.Euler((kind==4?-21:29)*bow-16*hit,twist*bow,kind==0?18*bow:0);
            arm.localRotation=armPose*Quaternion.Euler(kind==2?-44*hit:18*bow,0,(kind==1?-34:22)*bow);
            head.localRotation=headPose*Quaternion.Euler(18*bow-10*hit,-twist*.35f*bow,0);
            veil.Sample(Mathf.SmoothStep(0,1,Mathf.InverseLerp(.12f,.99f,t)));
            if(t>=1)Destroy(gameObject);
        }

        void OnDestroy()=>veil?.Release();
    }
}
