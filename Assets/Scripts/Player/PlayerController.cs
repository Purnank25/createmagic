using System.Collections;
using UnityEngine;
using UnityEngine.InputSystem;
using Swordigo.Core;
using Swordigo.Enemies;
using Swordigo.World;

namespace Swordigo.Player
{
    [RequireComponent(typeof(CharacterController))]
    public class PlayerController : MonoBehaviour
    {
        public static PlayerController Instance { get; private set; }

        [Header("Movement")]
        public float WalkSpeed = 7.4f;
        public float SprintSpeed = 11.4f;
        public float JumpForce = 13.8f;
        public float DoubleJumpForce = 12.5f;
        public float Gravity = 32f;

        [Header("Combat")]
        public float AttackCooldown = 0.28f;
        public float AttackRange = 2.35f;
        public float FallLimitY = -28f;

        // Virtual Mobile Button Input State
        public float VirtualMoveX = 0f;
        public bool IsPausedByUI = false;

        private CharacterController cc;
        private HeroVisuals visuals;
        private SpellCaster spellCaster;

        private Vector3 velocity;
        private bool isGrounded;
        private int jumpsRemaining = 2;
        private float coyoteTimer = 0f;
        private float jumpBufferTimer = 0f;

        // Double-tap Sprint
        private float lastTapLeftTime = -1f;
        private float lastTapRightTime = -1f;
        private bool isSprinting = false;
        private int lastMoveDir = 0;

        // Combat & Hurt state
        private float attackTimer = 0f;
        private float invulnTimer = 0f;
        private float knockbackTimer = 0f;
        private bool isGrappling = false;
        private Vector3 grappleTarget;

        // Held Carry Object (pots/bombs)
        public GameObject CarriedObject;

        private void Awake()
        {
            Instance = this;
            cc = GetComponent<CharacterController>();
            cc.height = 1.65f;
            cc.radius = 0.36f;
            cc.center = new Vector3(0f, 0.85f, 0f);
            cc.stepOffset = 0.35f;
            cc.slopeLimit = 55f;

            visuals = gameObject.AddComponent<HeroVisuals>();
            spellCaster = gameObject.AddComponent<SpellCaster>();
        }

        private void Start()
        {
            if (CameraController.Instance != null)
            {
                CameraController.Instance.Target = transform;
            }
            if (GameState.Instance != null)
            {
                GameState.Instance.OnPlayerDied += HandleDeath;
            }
        }

        private void OnDestroy()
        {
            if (GameState.Instance != null)
            {
                GameState.Instance.OnPlayerDied -= HandleDeath;
            }
        }

        public float FacingSign => transform.localScale.x >= 0f ? 1f : -1f;

        private void Update()
        {
            if (IsPausedByUI)
            {
                visuals.UpdateAnimation(0f, isGrounded, false, 0f);
                return;
            }

            if (attackTimer > 0f) attackTimer -= Time.deltaTime;
            if (invulnTimer > 0f) invulnTimer -= Time.deltaTime;
            if (jumpBufferTimer > 0f) jumpBufferTimer -= Time.deltaTime;

            ReadKeyboardInputs();

            if (isGrappling)
            {
                UpdateGrapple();
                return;
            }

            isGrounded = cc.isGrounded;
            if (isGrounded)
            {
                coyoteTimer = 0.14f;
                jumpsRemaining = 2;
                if (velocity.y < 0f) velocity.y = -2.5f;
            }
            else
            {
                coyoteTimer -= Time.deltaTime;
            }

            float moveInput = GetHorizontalInput();

            // Detect double-tap sprint from discrete input edges
            int dir = moveInput > 0.2f ? 1 : (moveInput < -0.2f ? -1 : 0);
            if (dir != lastMoveDir)
            {
                if (dir == -1)
                {
                    if (Time.time - lastTapLeftTime < 0.28f) isSprinting = true;
                    lastTapLeftTime = Time.time;
                }
                else if (dir == 1)
                {
                    if (Time.time - lastTapRightTime < 0.28f) isSprinting = true;
                    lastTapRightTime = Time.time;
                }
                else
                {
                    isSprinting = false;
                }
                lastMoveDir = dir;
            }

            // Flip facing direction
            if (moveInput > 0.05f) transform.localScale = new Vector3(1f, 1f, 1f);
            else if (moveInput < -0.05f) transform.localScale = new Vector3(-1f, 1f, 1f);

            if (knockbackTimer > 0f)
            {
                knockbackTimer -= Time.deltaTime;
                velocity.x = Mathf.Lerp(velocity.x, 0f, Time.deltaTime * 4f);
            }
            else
            {
                float targetSpeed = moveInput * (isSprinting ? SprintSpeed : WalkSpeed);
                float accel = isGrounded ? 18f : 11f;
                velocity.x = Mathf.Lerp(velocity.x, targetSpeed, Time.deltaTime * accel);
            }

            // Jump & Double Jump
            if (jumpBufferTimer > 0f)
            {
                if (coyoteTimer > 0f)
                {
                    velocity.y = JumpForce;
                    coyoteTimer = 0f;
                    jumpsRemaining = 1;
                    jumpBufferTimer = 0f;
                    AudioSynthesizer.Play(SfxType.Jump);
                }
                else if (jumpsRemaining > 0)
                {
                    velocity.y = DoubleJumpForce;
                    jumpsRemaining--;
                    jumpBufferTimer = 0f;
                    AudioSynthesizer.Play(SfxType.DoubleJump);
                }
            }

            velocity.y -= Gravity * Time.deltaTime;
            cc.Move(velocity * Time.deltaTime);

            // Strictly lock Z = 0 (2.5D plane!)
            if (Mathf.Abs(transform.position.z) > 0.01f)
            {
                Vector3 p = transform.position;
                p.z = 0f;
                transform.position = p;
            }

            // Fall out-of-world safety respawn
            if (transform.position.y < FallLimitY)
            {
                GameState.Instance.TakeDamage(2);
                TeleportTo(GameState.Instance.CheckpointPos);
            }

            visuals.UpdateAnimation(moveInput, isGrounded, isSprinting, velocity.y);
        }

        private float GetHorizontalInput()
        {
            float x = VirtualMoveX;
            var kb = Keyboard.current;
            if (kb != null)
            {
                if (kb.leftArrowKey.isPressed || kb.aKey.isPressed) x -= 1f;
                if (kb.rightArrowKey.isPressed || kb.dKey.isPressed) x += 1f;
            }
            return Mathf.Clamp(x, -1f, 1f);
        }

        private void ReadKeyboardInputs()
        {
            var kb = Keyboard.current;
            if (kb == null) return;

            if (kb.spaceKey.wasPressedThisFrame || kb.wKey.wasPressedThisFrame || kb.upArrowKey.wasPressedThisFrame)
                TriggerJump();

            if (kb.jKey.wasPressedThisFrame || kb.zKey.wasPressedThisFrame)
                TriggerAttack();

            if (kb.kKey.wasPressedThisFrame || kb.xKey.wasPressedThisFrame)
                TriggerSpell();

            if (kb.eKey.wasPressedThisFrame || kb.fKey.wasPressedThisFrame)
                TriggerInteract();

            if (kb.qKey.wasPressedThisFrame || kb.tabKey.wasPressedThisFrame)
                GameState.Instance?.CycleSpell();

            if (kb.digit1Key.wasPressedThisFrame) GameState.Instance?.SelectSpell(SpellType.MagicBolt);
            if (kb.digit2Key.wasPressedThisFrame) GameState.Instance?.SelectSpell(SpellType.MagicBomb);
            if (kb.digit3Key.wasPressedThisFrame) GameState.Instance?.SelectSpell(SpellType.DragonsGrasp);
            if (kb.digit4Key.wasPressedThisFrame) GameState.Instance?.SelectSpell(SpellType.DimensionRift);
            if (kb.hKey.wasPressedThisFrame) GameState.Instance?.UseHealthPotion();
        }

        public void TriggerJump()
        {
            if (IsPausedByUI) return;
            jumpBufferTimer = 0.14f;
        }

        public void TriggerAttack()
        {
            if (IsPausedByUI) return;
            if (CarriedObject != null)
            {
                ThrowCarriedObject();
                return;
            }
            if (attackTimer > 0f) return;
            attackTimer = AttackCooldown;
            visuals.TriggerSlash();
            AudioSynthesizer.Play(SfxType.Slash);

            Vector3 hitCenter = transform.position + new Vector3(FacingSign * 1.15f, 0.9f, 0f);
            Collider[] hits = Physics.OverlapSphere(hitCenter, AttackRange * 0.65f);

            int dmg = GameState.Instance != null ? GameState.Instance.GetSwordDamage() : 7;
            bool hitAnything = false;

            foreach (var col in hits)
            {
                // 1. Deflect Projectiles! (Swordigo signature mechanic!)
                var proj = col.GetComponent<Projectile>();
                if (proj != null && !proj.IsPlayerOwned)
                {
                    proj.Deflect(new Vector3(FacingSign, 0.12f, 0f));
                    AudioSynthesizer.Play(SfxType.Deflect);
                    CameraController.Instance?.Shake(0.14f, 0.1f);
                    hitAnything = true;
                    continue;
                }

                // 2. Hit Enemies
                var enemy = col.GetComponentInParent<EnemyBase>();
                if (enemy != null)
                {
                    bool freeze = GameState.Instance != null && GameState.Instance.SwordTrinket == TrinketType.Ice;
                    enemy.TakeDamage(dmg, FacingSign, freeze, true);
                    if (GameState.Instance != null && GameState.Instance.SwordTrinket == TrinketType.Shadow)
                    {
                        GameState.Instance.AddEnergy(10f);
                    }
                    hitAnything = true;
                    continue;
                }

                // 3. Break Pots / Grass
                var pot = col.GetComponent<BreakableProp>();
                if (pot != null)
                {
                    pot.Break();
                    hitAnything = true;
                    continue;
                }

                // 4. Hit Switches
                var sw = col.GetComponent<WallSwitch>();
                if (sw != null)
                {
                    sw.Activate();
                    hitAnything = true;
                    continue;
                }

                // 5. Open Chest by slashing or interacting
                var chest = col.GetComponent<TreasureChest>();
                if (chest != null)
                {
                    chest.Open();
                    hitAnything = true;
                }
            }

            if (hitAnything)
            {
                CameraController.Instance?.Shake(0.08f, 0.06f);
            }
        }

        public void TriggerSpell()
        {
            if (IsPausedByUI || spellCaster == null) return;
            spellCaster.CastEquippedSpell();
        }

        public void TriggerInteract()
        {
            if (IsPausedByUI) return;
            if (CarriedObject != null)
            {
                ThrowCarriedObject();
                return;
            }

            Collider[] hits = Physics.OverlapSphere(transform.position + Vector3.up * 0.9f, 2.2f);
            foreach (var col in hits)
            {
                var npc = col.GetComponent<NPCInteractable>();
                if (npc != null) { npc.Interact(); return; }

                var chest = col.GetComponent<TreasureChest>();
                if (chest != null && !chest.IsOpened) { chest.Open(); return; }

                var door = col.GetComponent<ZoneDoor>();
                if (door != null) { door.EnterDoor(); return; }

                var sign = col.GetComponent<Signpost>();
                if (sign != null) { sign.Read(); return; }

                var portal = col.GetComponent<FastTravelPortal>();
                if (portal != null) { portal.UsePortal(); return; }
            }
        }

        private void ThrowCarriedObject()
        {
            if (CarriedObject == null) return;
            var obj = CarriedObject;
            CarriedObject = null;
            obj.transform.SetParent(null);
            var bomb = obj.GetComponent<MagicBombEntity>();
            if (bomb != null)
            {
                bomb.Launch(new Vector3(FacingSign * 10.5f, 6.2f, 0f));
            }
        }

        public void StartGrapple(Vector3 targetPos)
        {
            isGrappling = true;
            grappleTarget = targetPos;
            velocity = Vector3.zero;
            jumpsRemaining = 2;
        }

        private void UpdateGrapple()
        {
            Vector3 diff = grappleTarget - transform.position;
            float dist = diff.magnitude;
            if (dist < 1.2f)
            {
                isGrappling = false;
                velocity = new Vector3(FacingSign * 5f, 8.5f, 0f);
                return;
            }
            cc.Move(diff.normalized * 20f * Time.deltaTime);
        }

        public void ReceiveEnemyHit(int rawDamage, float attackerX, EnemyBase meleeAttacker = null)
        {
            if (invulnTimer > 0f || GameState.Instance == null || GameState.Instance.CurrentHP <= 0) return;

            GameState.Instance.TakeDamage(rawDamage);
            invulnTimer = 0.85f;
            knockbackTimer = 0.22f;
            float dir = transform.position.x >= attackerX ? 1f : -1f;
            velocity = new Vector3(dir * 7.2f, 7.5f, 0f);

            visuals.TriggerHurtFlash();
            CameraController.Instance?.Shake(0.18f, 0.14f);

            // Armor Trinket thorns/freeze!
            if (meleeAttacker != null)
            {
                if (GameState.Instance.ArmorTrinket == TrinketType.Fire)
                {
                    meleeAttacker.TakeDamage(8, -dir, false, false);
                }
                else if (GameState.Instance.ArmorTrinket == TrinketType.Ice)
                {
                    meleeAttacker.ApplyFreeze(2.2f);
                }
            }
        }

        public void TeleportTo(Vector3 pos)
        {
            cc.enabled = false;
            transform.position = new Vector3(pos.x, pos.y, 0f);
            velocity = Vector3.zero;
            isGrappling = false;
            cc.enabled = true;
        }

        private void HandleDeath()
        {
            StartCoroutine(RespawnRoutine());
        }

        private IEnumerator RespawnRoutine()
        {
            GameState.Instance.Toast("Defeated! Returning to checkpoint...");
            yield return new WaitForSeconds(1.1f);
            GameState.Instance.RespawnAfterDeath();
            if (WorldBuilder.Instance != null)
            {
                WorldBuilder.Instance.LoadNode(GameState.Instance.CheckpointNodeId, GameState.Instance.CheckpointPos, 0);
            }
            else
            {
                TeleportTo(GameState.Instance.CheckpointPos);
            }
        }
    }
}
