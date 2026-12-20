using ArcaneArchive.Core;
using ArcaneArchive.Interaction;
using ArcaneArchive.Player;
using ArcaneArchive.UI;
using ArcaneArchive.Visuals;
using TMPro;
using UnityEngine;

namespace ArcaneArchive.Soulbinder
{
    public sealed partial class SoulbinderLevel : IPlayerCombatEncounter
    {
        [SerializeField] private BossDefinition combatDefinition;
        [SerializeField] private TMP_FontAsset combatFont;
        private PlayerMelee meleeCombat;
        private BossCombatHUD combatHud;
        private RecoveryMenu equipment;
        private SoulbinderActor parryAttacker;
        private CombatImpactFeedback impact;
        private float bossStaggerUntil, bossPoise;
        private LineRenderer sweepWarning;

        public PlayerCombat Combat { get; private set; }
        public BossDefinition Definition => combatDefinition;
        public Camera View => view;
        public bool IsActive => Started && !Completed;
        public bool IsPaused => Paused || ConsoleOpen || (equipment && equipment.IsOpen);
        public bool IsFinished => Model.Phase == EncounterPhase.Won || Model.Phase == EncounterPhase.Lost;
        public bool CanFight => IsActive && !IsPaused && Model.Phase == EncounterPhase.Combat;
        public float BossHealth => Model.BossHealth;
        public float MaxBossHealth => EncounterModel.BossMaxHealth;
        public string DisplayName => "缚魂者";
        private int lastCrystalCount = -1;
        private bool crystalHintEnglish;
        private string crystalHint;
        public string CombatNarrative
        {
            get
            {
                if (!BossPresentationSettings.ShowHints ||
                    (Model.Phase != EncounterPhase.Intro && Model.Phase != EncounterPhase.Combat)) return "";
                int remaining = 0;
                foreach (bool active in Model.Anchors) if (active) remaining++;
                if (remaining == 0) return "";
                if (remaining != lastCrystalCount || crystalHintEnglish != LibraryLanguage.IsEnglish)
                {
                    lastCrystalCount = remaining;
                    crystalHintEnglish = LibraryLanguage.IsEnglish;
                    crystalHint = string.Format(LibraryLanguage.L(
                        "靠近并击碎紫色水晶  ·  剩余 {0}/{1}\n每击碎一颗，切断一路增援并恢复 10 点生命",
                        "Break purple crystals up close  ·  {0}/{1} left\nEach cuts off reinforcements and restores 10 HP."),
                        remaining, Model.Anchors.Length);
                }
                return crystalHint;
            }
        }
        public Transform EffectRoot => transform;
        internal float LightDamage => meleeCombat.loadout.lightDamage;

        private void PrepareSwordShield()
        {
            impact=gameObject.AddComponent<CombatImpactFeedback>();
            Combat = player.GetComponent<PlayerCombat>();
            meleeCombat = player.GetComponent<PlayerMelee>();
            equipment = player.GetComponent<RecoveryMenu>();
        }

        private void ResetSwordShield()
        {
            impact.ResetFeedback();
            bossStaggerUntil = bossPoise = 0;
            parryAttacker = null;
            Combat.ResetCombat(this);
            if (!combatHud)
            {
                combatHud = player.gameObject.AddComponent<BossCombatHUD>();
                combatHud.Initialize(this, Combat, combatFont);
            }
            Combat.SuppressUntilReleased();
            combatHud.Refresh();
        }

        public void Feedback(string message, float duration) => Message = message;
        public void PlaySound(AudioClip clip, float volume) => Play(clip, volume);
        public void PlayerGuarded()=>impact.Guarded();

        void IPlayerCombatEncounter.OnPlayerDamaged(float damage, bool defeated, Vector3? source)
        {
            pendingPlayer += damage;
            impact.Hurt(view,source,damage/Definition.playerHealth);
            shakeUntil = elapsed + .18f;
            if (combatHud) combatHud.Hurt();
            if (player.Dash) player.Dash.Cancel(false);
            Play(hitSound, .3f);
        }

        public void StaggerBoss(bool parry)
        {
            if (parryAttacker)
            {
                parryAttacker.Interrupt();
                return;
            }
            if (Model.Cast != Invocation.Idle || elapsed < bossStaggerUntil) return;
            bossStaggerUntil = elapsed + .5f;
            bossPoise = 0;
            CancelMagic();
            sweepClock = 0;
            if (sweepWarning) Retire(sweepWarning.gameObject);
            sweepAt = Mathf.Max(sweepAt, elapsed + 1f);
            magicAt = Mathf.Max(magicAt, elapsed + 1f);
            Release(5);
            Release(6);
        }

        public bool TryMeleeHit(float reach, float arc, float damage, float poiseDamage, bool interrupt)
        {
            if (!CanFight) return false;
            var eye = view.transform;
            if (meleeCombat.Action != 2 && CutArrow(eye, reach, arc)) return true;

            SoulbinderTarget target = null;
            Vector3 contact = Vector3.zero;
            float closest = reach * reach;
            foreach (var collider in Physics.OverlapSphere(eye.position, reach, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Collide))
            {
                var candidate = collider.GetComponent<SoulbinderTarget>();
                if (!candidate) continue;
                if (candidate.kind >= 0 && candidate.kind < 5 && Model.Slots[candidate.kind] != SoulSlot.Alive) continue;
                Vector3 point = collider.ClosestPoint(eye.position);
                Vector3 offset = point - eye.position;
                if (offset.sqrMagnitude > closest || Mathf.Abs(offset.y) > 1.65f ||
                    Vector3.Angle(eye.forward, offset) > arc * .5f || !InteractionSight.IsClear(player.transform, eye.position, point, candidate.transform))
                    continue;
                closest = offset.sqrMagnitude;
                target = candidate;
                contact = point;
            }
            if (!target) return false;

            bool shieldBash = meleeCombat.Action == 2;
            HitTarget(target.kind, damage, Combat.Power >= 100 || shieldBash, player.transform.position);
            if (target.kind == -1 && Model.Cast == Invocation.Idle)
            {
                bossPoise += poiseDamage;
                if (interrupt || bossPoise >= Definition.poiseCapacity) StaggerBoss(false);
            }
            else if (interrupt && target.kind >= 0 && target.kind < 5 && Actors[target.kind])
                Actors[target.kind].Interrupt();
            MeleeEffects.Burst(EffectRoot, contact, eye.forward, meleeCombat.loadout.goldEffect, this, false);
            return true;
        }

        private bool CutArrow(Transform eye, float reach, float arc)
        {
            for (int i = arrows.Count - 1; i >= 0; i--)
            {
                var arrow = arrows[i];
                Vector3 offset = arrow.pos - eye.position;
                if (arrow.gravity <= 0 || arrow.blastRadius > 0 || offset.sqrMagnitude > reach * reach ||
                    Vector3.Angle(eye.forward, offset) > arc * .5f ||
                    !InteractionSight.IsClear(player.transform, eye.position, arrow.pos, arrow.visual.transform))
                    continue;
                MeleeEffects.Burst(EffectRoot, arrow.pos, -arrow.velocity, meleeCombat.loadout.goldEffect, this, false);
                RemoveArrow(i, arrow);
                Feedback("挥剑击落魂箭", .65f);
                return true;
            }
            return false;
        }

        private void CheckProjectileDodge(SoulArrow arrow, Vector3 movement, float step)
        {
            var dash = player.Dash;
            if (!dash || !dash.CanCheckPerfect) return;
            Vector3 startBody = dash.StartPosition + Vector3.up * 1.05f;
            float along = Mathf.Clamp01(Vector3.Dot(startBody - arrow.pos, movement) / Mathf.Max(.0001f, movement.sqrMagnitude));
            bool threatened = Vector3.Distance(startBody, arrow.pos + movement * along) < .65f ||
                (arrow.blastRadius > 0 && arrow.life <= step &&
                 Vector3.Distance(dash.StartPosition, arrow.pos + movement) < arrow.blastRadius);
            dash.ConsiderNearMiss(threatened, false);
        }

        private void RemoveArrow(int index, SoulArrow arrow)
        {
            if (arrow.landingWarning) Retire(arrow.landingWarning.gameObject);
            Retire(arrow.visual);
            arrows.RemoveAt(index);
        }
    }
}
