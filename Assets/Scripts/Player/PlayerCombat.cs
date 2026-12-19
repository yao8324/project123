using ArcaneArchive.Core;
using UnityEngine;

namespace ArcaneArchive.Player
{
    [RequireComponent(typeof(FirstPersonController))]
    public sealed class PlayerCombat : MonoBehaviour
    {
        FirstPersonController player;
        PlayerMelee melee;
        internal IPlayerCombatEncounter Encounter { get; private set; }
        IPlayerCombatEncounter encounter => Encounter;
        float parryRemaining,parryCooldown,shotCooldown,absorbCooldown,absorbRemaining,invulnerability,guardBreakRemaining;
        bool waitForRelease,guardReleaseRequired;
        private bool archiveWardReady;
        private string assistFolder;
        public bool ParryReady => parryRemaining>0;
        public float Health { get; private set; }
        public float Power { get; private set; }
        public float AbsorbCooldown => absorbCooldown;
        public bool Absorbing => absorbRemaining>0;
        // Compatibility accessor only: there is one resource, owned by PlayerMelee.
        public float Guard => melee?melee.Stamina:0;
        public bool Guarding { get; private set; }
        public bool GuardBroken => guardBreakRemaining>0;
        public float GuardBreakRemaining => guardBreakRemaining;
        public bool GuardNeedsRelease => guardReleaseRequired;

        public void ResetCombat(IPlayerCombatEncounter owner)
        {
            player=GetComponent<FirstPersonController>();Encounter=owner;melee=GetComponent<PlayerMelee>();
            var campaign = (owner as BossEncounter)?.GetComponent<BookCampaign>();
            assistFolder=null;
            if(campaign && campaign.MainLineRun && campaign.ChapterIndex>=1 && StorySlots.Running!=null &&
                Soulbinder.SoulbinderCheckpoint.ForStory(StorySlots.RunRoot)?.assistTokens==1)
                assistFolder=StorySlots.RunRoot;
            archiveWardReady = campaign && campaign.AwardWardInCurrentChapter;
            Guarding=false;guardReleaseRequired=false;guardBreakRemaining=0;
            if(melee)melee.ResetCombat();
            Health=owner.Definition.playerHealth;Power=0;
            parryRemaining=parryCooldown=shotCooldown=absorbCooldown=absorbRemaining=invulnerability=0;
            waitForRelease=true;
        }
        public void SuppressUntilReleased()
        {waitForRelease=true;Guarding=false;absorbRemaining=parryRemaining=0;if(melee)melee.SuppressUntilReleased();}
        public void Tick(float dt, bool readInput = true)
        {
            if(encounter==null || encounter.IsPaused)return;
            if(melee)melee.Advance(dt);
            parryRemaining=Mathf.Max(0,parryRemaining-dt);parryCooldown=Mathf.Max(0,parryCooldown-dt);
            shotCooldown=Mathf.Max(0,shotCooldown-dt);absorbCooldown=Mathf.Max(0,absorbCooldown-dt);
            absorbRemaining=Mathf.Max(0,absorbRemaining-dt);invulnerability=Mathf.Max(0,invulnerability-dt);
            guardBreakRemaining=Mathf.Max(0,guardBreakRemaining-dt);
            if(!readInput)return;
            Guarding=false;
            var bindings=player.Bindings;
            if(!bindings || !player.GameplayInputEnabled || !player.CursorIsLocked || bindings.SuppressInputThisFrame)return;
            bool attacking=bindings.AttackAction.IsPressed() || TrackedView.AttackHeld;
            bool blocking=bindings.AbsorbAction.IsPressed() || TrackedView.GuardHeld;
            if(!blocking)guardReleaseRequired=false;
            if(waitForRelease){if(!attacking && !blocking)waitForRelease=false;return;}
            if(melee && blocking && melee.CanGuard)melee.CancelRecoveryForGuard();
            if((bindings.AbsorbAction.WasPressedThisFrame() || TrackedView.GuardStarted) && (!melee || melee.CanGuard))
            {
                TryAbsorb();
                if(melee && encounter.CanFight && !GuardBroken && !guardReleaseRequired && Guard>0 && parryCooldown<=0)
                {parryRemaining=melee.loadout.parryWindow;parryCooldown=.65f;}
            }
            if(blocking && !GuardBroken && !guardReleaseRequired && Guard<=0)BreakGuard();
            Guarding=encounter.CanFight && melee && melee.CanGuard && blocking && !GuardBroken && !guardReleaseRequired && Guard>0;
            if(Guarding)
            {
                melee.DrainStamina(encounter.Definition.guardHoldDrain*dt);
                if(Guard<=0)BreakGuard();
            }
            if(melee)melee.ReadInput();else if(attacking && !Guarding)TryFire();
        }
        public bool TryFire()
        {
            if(encounter==null || !encounter.CanFight || shotCooldown>0 || Guarding)return false;
            if(melee)return melee.TryLightAttack();
            bool empowered=Power>=100;
            encounter.FirePlayerBolt(empowered?encounter.Definition.empoweredDamage:encounter.Definition.boltDamage,empowered);
            if(empowered)Power=0;shotCooldown=encounter.Definition.shotInterval;return true;
        }
        public bool TryAbsorb()
        {
            if(encounter==null || !encounter.CanFight || !melee || absorbCooldown>0 || GuardBroken || guardReleaseRequired)return false;
            if(!melee.TrySpendStamina(encounter.Definition.absorbGuardCost))return false;
            absorbRemaining=encounter.Definition.absorbWindow;absorbCooldown=encounter.Definition.absorbCooldown;
            encounter.PlaySound(encounter.Definition.absorbSound,.4f);return true;
        }
        public bool CanAbsorb(Vector3 projectile)
        {
            if(!Absorbing)return false;
            var delta=projectile-encounter.View.transform.position;
            return delta.sqrMagnitude<=4 && Vector3.Dot(encounter.View.transform.forward,delta.normalized)>.70f;
        }
        public void AbsorbHit(){Power=Mathf.Min(100,Power+25);encounter.Feedback("吞印成功  +25",.7f);}
        public bool TakeDamage(float damage)=>ReceiveHit(damage,Vector3.zero,false,showDirection:false);
        public bool ReceiveHit(float damage,Vector3 source,bool blockable,float hitProtection=-1,bool parryable=false,bool ignoreDodgeProtection=false,bool showDirection=true)
        {
            if(encounter==null || !encounter.CanFight || damage<=0)return false;
            // Reward protection is real-time and begins only after a verified successful dodge.
            if(!ignoreDodgeProtection && player.Dash && player.Dash.RewardProtected)return false;
            if(!ignoreDodgeProtection && player.Dash)player.Dash.RegisterContact();
            if(invulnerability>0)return false;
            if(blockable && Guarding && Vector3.Dot(encounter.View.transform.forward,(source-encounter.View.transform.position).normalized)>=.5f)
            {
                if(parryable && parryRemaining>0 && melee)
                {
                    parryRemaining=0;invulnerability=.18f;Power=Mathf.Min(100,Power+20);
                    // A perfect parry refunds once into the shared pool.
                    melee.Parried();encounter.PlayerGuarded();encounter.StaggerBoss(true);encounter.Feedback("完美弹反 · 恢复体力",1.1f);return false;
                }
                if(melee && melee.view)melee.view.Impact(false);
                float cost=damage*encounter.Definition.guardDamageCost;
                if(Guard>=cost)
                {
                    melee.DrainStamina(cost);invulnerability=.10f;
                    if(Guard<=0)BreakGuard();else encounter.Feedback("格挡成功 · 消耗体力",.45f);
                    encounter.PlayerGuarded();encounter.PlaySound(encounter.Definition.absorbSound,.15f);return false;
                }
                float fraction=Guard/Mathf.Max(.01f,cost);
                damage*=1-fraction;BreakGuard();
            }
            if (archiveWardReady && damage > 0)
            {
                archiveWardReady = false;
                invulnerability = hitProtection >= 0 ? hitProtection : encounter.Definition.hurtProtection;
                encounter.Feedback("封藏护印 · 抵消首次伤害", 1.2f);
                return false;
            }
            if(assistFolder!=null && damage>0 && Health-damage<=encounter.Definition.playerHealth*.2f)
            {
                var folder=assistFolder;
                assistFolder=null;
                if(Soulbinder.SoulbinderCheckpoint.TryAssist(folder,out var error))
                {
                    Health=encounter.Definition.playerHealth*.5f;
                    invulnerability=2;
                    encounter.Feedback(LibraryLanguage.L("契约回应 · 恢复至半血，守护 2 秒","Soul pact · Half health restored, protected for 2s"),2.4f);
                    var clip=Resources.Load<AudioClip>("WorldMerge/Audio/lullaby_fourth");
                    if(clip)AudioSource.PlayClipAtPoint(clip,transform.position,.72f);
                    var glow=new GameObject("Soul pact");
                    glow.transform.SetParent(transform,false);
                    glow.transform.localPosition=new Vector3(.38f,1.52f,.93f);
                    var light=glow.AddComponent<Light>();
                    light.color=new Color(.61f,.43f,1);
                    light.range=4;light.intensity=4;
                    glow.AddComponent<ArcaneArchive.Visuals.LibraryAtmosphere>().Motes(glow.transform.position,
                        Quaternion.identity,Vector3.one*.25f,new Color(.57f,.34f,1),.12f,16);
                    Destroy(glow,2);
                    return false;
                }
                if(!string.IsNullOrEmpty(error))encounter.Feedback(StorySlots.SaveFailureMessage,2);
            }
            Health=Mathf.Max(0,Health-damage);invulnerability=hitProtection>=0?hitProtection:encounter.Definition.hurtProtection;
            if(melee)melee.Interrupt();encounter.OnPlayerDamaged(damage, Health<=0,showDirection?source:(Vector3?)null);return true;
        }
        public void EndCombat()
        {
            Guarding=false;absorbRemaining=parryRemaining=guardBreakRemaining=0;guardReleaseRequired=false;
            if(melee)melee.ResetCombat();
        }
        internal void RestoreHealth(float amount) => Health=Mathf.Min(encounter.Definition.playerHealth,Health+amount);
        public void ConsumePower(){Power=0;}
        public void RestoreGuard(float amount){if(melee)melee.RestoreStamina(amount);}
        void BreakGuard()
        {
            if(melee)melee.DrainStamina(melee.Stamina);
            Guarding=false;absorbRemaining=parryRemaining=0;guardReleaseRequired=true;
            guardBreakRemaining=melee?melee.ExhaustionRemaining:encounter.Definition.guardBreakTime;
            encounter.Feedback("体力耗尽 · 松开防御键，移动躲避",1.8f);
        }
    }
}
