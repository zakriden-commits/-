using System;
using UnityEngine;

namespace Nurmadog
{
    /// <summary>
    /// Боец на ринге (greybox / Humanoid — зависит от Этапа 6).
    /// Этап 4: HP, стамина, 6 ударов, knockdown (держим Space),
    /// count-to-10, нокаут (обязательное умение подниматься).
    /// </summary>
    public class Fighter : MonoBehaviour
    {
        [Header("Control")]
        [SerializeField] private bool isPlayerControlled = true;
        [SerializeField] private bool canAttack = true;
        [SerializeField] private float moveSpeed = 3.2f;

        [Header("Fight bounds")]
        [SerializeField] private float ringMinX = -2.4f;
        [SerializeField] private float ringMaxX = 2.4f;

        [Header("Facing")]
        [SerializeField] private float facingTurnSpeed = 16f;

        [Header("Flinch")]
        [SerializeField] private float flinchPush = 0.34f;
        [SerializeField] private float flinchDuration = 0.30f;
        [SerializeField] private float hitLeanDeg = 9f;

        [Header("Stats")]
        [SerializeField] private float maxHP = 100f;
        [SerializeField] private float maxStamina = 100f;
        [SerializeField] private float attackCost = 22f;
        [SerializeField] private float staminaRegen = 21f;
        [SerializeField] private float fatigueMoveMultiplier = 0.6f;

        [Header("Knockdown")]
        [SerializeField] private float knockdownFallDuration = 0.38f;
        [SerializeField] private float knockdownHoldMin = 0.40f;
        [SerializeField] private float knockdownHoldPerDamage = 0.045f;
        [SerializeField] private float knockdownHoldMax = 1.30f;
        [SerializeField] private float knockdownInterval = 0.23f; // секунда каунта; считаем 1/2/.../10
        [SerializeField] private float countStartDelay = 0.45f;
        [SerializeField] private int countLimit = 10;

        public enum KnockdownState { Standing, KnockedDown, KnockedOut }

        [SerializeField] private Fighter _opponent;

        // runtime (stats)
        private float _currentHP;
        private float _currentStamina;

        public float CurrentHP => _currentHP;
        public float CurrentStamina => _currentStamina;
        public float MaxHP => maxHP;
        public float MaxStamina => maxStamina;
        public float HPFraction => maxHP > 0f ? Mathf.Clamp01(_currentHP / maxHP) : 0f;
        public float StaminaFraction => maxStamina > 0f ? Mathf.Clamp01(_currentStamina / maxStamina) : 0f;
        public bool IsFatigued => _currentStamina < maxStamina * 0.25f;
        public bool IsKilled => _currentHP <= 0f;

        // ---------- public API ----------

        public Fighter Opponent => _opponent;
        public void SetOpponent(Fighter next) => _opponent = next;

        public bool IsPlayerControlled { get => isPlayerControlled; set => isPlayerControlled = value; }
        public bool CanAttack { get => canAttack && _state == KnockdownState.Standing; set => canAttack = value; }
        public float MoveSpeed { get => moveSpeed; set => moveSpeed = value; }
        public bool IsAttacking => _attackIndex >= 0 && _state == KnockdownState.Standing;
        public bool IsFlinched => _flinchTimer > 0f && _state == KnockdownState.Standing;
        public bool IsKnockedDown => _state == KnockdownState.KnockedDown;
        public bool IsKnockedOut => _state == KnockdownState.KnockedOut;
        public bool IsInKnockdown => _state != KnockdownState.Standing;
        public float FacingDirection => _facing;
        public int KnockdownCount => _knockdownCount;

        public event Action OnAttackStarted;
        public event Action<AttackType> OnHitReceived;
        public event Action OnKnockedDown;
        public event Action<int> OnCountTick;
        public event Action OnKnockedOut;
        public event Action OnGetUp;

        // ---------- runtime ----------

        private KnockdownState _state = KnockdownState.Standing;
        private float _baseX;
        private float _facing = 1f;
        private float _moveOverride = 0f;
        private int _attackIndex = -1;
        private AttackPhase _phase = AttackPhase.None;
        private float _phaseTimer;
        private bool _hitRegistered;

        private float _lungeOffset;
        private float _flinchOffsetX;
        private float _flinchTimer;
        private float _flinchDurationRemaining;
        private float _flinchDirX = 1f;
        private float _flinchLean;
        private float _joltTimer;

        private float _knockdownElapsed;
        private int _knockdownCount;
        private float _knockdownHoldProgress;
        private float _knockdownRequiredHold = 0.6f;
        private bool _riseInput;
        private bool _wasFatigued;

        private enum AttackPhase { None, Windup, Active, Recovery }

        // ---------- lifecycle ----------

        private void OnEnable()
        {
            OnAttackStarted += HandleAttackStarted;
            OnHitReceived += HandleHitReceived;
            OnKnockedDown += HandleKnockedDown;
        }

        private void OnDisable()
        {
            OnAttackStarted -= HandleAttackStarted;
            OnHitReceived -= HandleHitReceived;
            OnKnockedDown -= HandleKnockedDown;
            if (_wasFatigued)
            {
                AudioManager.SetBreathing(gameObject.GetInstanceID(), false);
                _wasFatigued = false;
            }
        }

        private void Awake()
        {
            _baseX = transform.position.x;
            _facing = 1f;
            _currentHP = maxHP;
            _currentStamina = maxStamina;
        }

        private void Start()
        {
            if (_opponent == null)
            {
                Debug.LogWarning($"[Fighter] {name}: нет opponent — контролируется без соперника.");
            }
        }

        private void Update()
        {
            if (Time.timeScale <= 0f) return;

            if (_state == KnockdownState.KnockedOut)
            {
                ApplyMotion(); // замороженный вид
                return;
            }

            ReadInput();
            UpdateFacing();
            UpdateMovement();
            UpdateAttack();
            UpdateStamina();
            HandleKnockdown(Time.deltaTime);
            UpdateBreathing();
            ApplyMotion();
        }

        // ---------- audio glue ----------

        private void HandleAttackStarted()
        {
            AudioManager.PlayWhoosh();
        }

        private void HandleHitReceived(AttackType type)
        {
            if (IsUppercut(type))
                AudioManager.PlayHitHeavy();
            else
                AudioManager.PlayHitLight();
        }

        private void HandleKnockedDown()
        {
            AudioManager.PlayKnockdownThud();
        }

        private static bool IsUppercut(AttackType type)
            => type == AttackType.LeftUppercut || type == AttackType.RightUppercut;

        private void UpdateBreathing()
        {
            bool fatigued = IsFatigued;
            if (fatigued != _wasFatigued)
            {
                _wasFatigued = fatigued;
                AudioManager.SetBreathing(gameObject.GetInstanceID(), fatigued);
            }
        }

        // ---------- input ----------

        private void ReadInput()
        {
            // Space для нокдауна
            if (_state == KnockdownState.KnockedDown)
            {
                if (isPlayerControlled)
                {
                    _riseInput = Input.GetKey(KeyCode.Space);
                }
                return;
            }
            if (_state != KnockdownState.Standing) return;

            if (!isPlayerControlled) return;
            if (_attackIndex >= 0 || _flinchTimer > 0f) return;

            for (int key = 1; key <= AttackTable.Count; key++)
            {
                var keyCode = KeyCode.Alpha0 + key;
                if (Input.GetKeyDown(keyCode))
                {
                    StartAttack(key);
                    break;
                }
            }
        }

        /// <summary>Внешний ввод (бот). Временно переопределяет A/D.</summary>
        public void SetMoveInput(float inputX)
        {
            _moveOverride = Mathf.Clamp(inputX, -1f, 1f);
        }

        public void ClearMoveInput()
        {
            _moveOverride = 0f;
        }

        // ---------- movement & facing ----------

        private void UpdateMovement()
        {
            if (_state != KnockdownState.Standing) return;
            if (_attackIndex >= 0 || _flinchTimer > 0f)
            {
                _moveOverride = 0f;
                return;
            }

            float input;
            if (isPlayerControlled)
            {
                input = (Input.GetKey(KeyCode.D) || Input.GetKey(KeyCode.RightArrow) ? 1f : 0f)
                      - (Input.GetKey(KeyCode.A) || Input.GetKey(KeyCode.LeftArrow) ? 1f : 0f);
            }
            else
            {
                input = _moveOverride;
            }

            float effectiveSpeed = moveSpeed;
            if (IsFatigued) effectiveSpeed *= fatigueMoveMultiplier;
            _baseX += input * effectiveSpeed * Time.deltaTime;
            _baseX = Mathf.Clamp(_baseX, ringMinX, ringMaxX);
        }

        private void UpdateFacing()
        {
            if (_state != KnockdownState.Standing) return;
            if (_opponent == null || _opponent.Equals(this)) return;
            if (_attackIndex >= 0) return;
            float dir = Mathf.Sign(_opponent.transform.position.x - transform.position.x);
            if (dir != 0f) _facing = dir;
        }

        // ---------- attack state machine ----------

        public bool StartAttack(int order)
        {
            if (_state != KnockdownState.Standing) return false;
            if (!canAttack) return false;
            if (_attackIndex >= 0 || _flinchTimer > 0f) return false;
            if (IsKilled) return false;
            if (_currentStamina < attackCost) return false;

            _currentStamina -= attackCost;
            int idx = Mathf.Clamp(order - 1, 0, AttackTable.Count - 1);
            _attackIndex = idx;
            _phase = AttackPhase.Windup;
            _phaseTimer = 0f;
            _hitRegistered = false;
            OnAttackStarted?.Invoke();
            return true;
        }

        private void UpdateAttack()
        {
            if (_state != KnockdownState.Standing) return;
            if (_attackIndex < 0) return;

            var data = AttackTable.Get(_attackIndex + 1);
            _phaseTimer += Time.deltaTime;

            switch (_phase)
            {
                case AttackPhase.Windup:
                    if (_phaseTimer >= data.WindupDuration)
                    {
                        _phase = AttackPhase.Active;
                        _phaseTimer = 0f;
                    }
                    break;
                case AttackPhase.Active:
                    TryHit();
                    if (_phaseTimer >= data.ActiveDuration)
                    {
                        _phase = AttackPhase.Recovery;
                        _phaseTimer = 0f;
                    }
                    break;
                case AttackPhase.Recovery:
                    if (_phaseTimer >= data.RecoveryDuration)
                    {
                        _attackIndex = -1;
                        _phase = AttackPhase.None;
                    }
                    break;
            }
        }

        private void TryHit()
        {
            if (_hitRegistered || _opponent == null) return;
            if (_opponent.IsKnockedOut) return; // KO не поддається удару

            var data = AttackTable.Get(_attackIndex + 1);
            float dist = Mathf.Abs(_opponent.transform.position.x - transform.position.x);
            float toward = Mathf.Sign(_opponent.transform.position.x - transform.position.x);

            if (dist <= data.Reach && Mathf.Sign(toward) == _facing)
            {
                _hitRegistered = true;
                _opponent.TakeHit(this, data.Type, data.Damage);
                _joltTimer = 0.06f;
            }
        }

        // ---------- damage ----------

        public void TakeHit(Fighter attacker, AttackType attackType, int damage)
        {
            if (IsKilled) return;

            TakeDamage(damage);

            // хит-звуки (heavy for uppercuts) — в любом случае при попадании
            OnHitReceived?.Invoke(attackType);

            // knockdown: при HP 0 или при уроне >= 10 (сильный удар)
            bool knockout = _currentHP <= 0f;
            bool heavy = damage >= 10;
            if (knockout || heavy)
            {
                TriggerKnockdown(damage);
                return; // тяжёлый удар → нокдаун сразу, ни сдвига не делаем
            }

            // direction of flinch: away from attacker
            float dir = Mathf.Sign(transform.position.x - attacker.transform.position.x);
            if (dir == 0f) dir = attacker.FacingDirection > 0f ? 1f : -1f;
            _flinchDirX = dir;
            _flinchTimer = _flinchDuration;
            _flinchDurationRemaining = _flinchDuration;
            _flinchLean = -dir * hitLeanDeg;
        }

        /// <summary>Применяет урон. Возвращает true, если HP упёрся в 0.</summary>
        public bool TakeDamage(int damage)
        {
            if (IsKilled) return false;
            _currentHP = Mathf.Max(0f, _currentHP - damage);
            if (_currentHP <= 0f)
            {
                canAttack = false;
                isPlayerControlled = false;
                Debug.Log($"[Fighter] {name}: HP = 0 — нокаут (этап 4).");
                return true;
            }
            return false;
        }

        // ---------- knockdown ----------

        private void TriggerKnockdown(int damage)
        {
            if (_state == KnockdownState.KnockedDown || _state == KnockdownState.KnockedOut)
            {
                return; // уже лежит
            }

            _attackIndex = -1;
            _phase = AttackPhase.None;
            _knockdownHoldProgress = 0f;
            _knockdownCount = 0;
            _knockdownElapsed = 0f;

            // hold-time зависит от урона: сильный удар → дольше подниматься
            _knockdownRequiredHold = Mathf.Clamp(knockdownHoldMin + damage * knockdownHoldPerDamage, knockdownHoldMin, knockdownHoldMax);

            _state = KnockdownState.KnockedDown;
            // боту (не PlayerControlled) надо ровно столько времени
            // — он автоматически поднимается, но всё равно может проиграть count
            OnKnockedDown?.Invoke();
        }

        private void HandleKnockdown(float dt)
        {
            if (_state != KnockdownState.KnockedDown) return;

            _knockdownElapsed += dt;

            // rise input — только если бойцы ещё живы (HP > 0):
            // мёртвые лежат до счёта до 10 (настоящий нокаут)
            if (IsKilled)
            {
                _riseInput = false;
            }
            else if (isPlayerControlled)
            {
                _riseInput = Input.GetKey(KeyCode.Space);
            }
            else
            {
                // бот автоматически поднимается — задержка = requiredHold * ~0.8
                _riseInput = _knockdownElapsed > _knockdownRequiredHold * 0.8f;
            }

            if (_riseInput)
            {
                _knockdownHoldProgress += dt;
            }
            else
            {
                _knockdownHoldProgress = Mathf.Max(0f, _knockdownHoldProgress - dt * 0.7f);
            }

            // count 1..10 после небольшой задержки
            if (_knockdownElapsed >= countStartDelay)
            {
                float countTime = _knockdownElapsed - countStartDelay;
                int newCount = Mathf.FloorToInt(countTime / knockdownInterval) + 1;
                if (newCount > _knockdownCount)
                {
                    _knockdownCount = newCount;
                    OnCountTick?.Invoke(_knockdownCount);

                    if (_knockdownCount >= countLimit)
                    {
                        KnockOut();
                        return;
                    }
                }
            }

            // поднялся
            if (_knockdownHoldProgress >= _knockdownRequiredHold)
            {
                StandUp();
            }
        }

        private void StandUp()
        {
            _state = KnockdownState.Standing;
            _knockdownHoldProgress = 0f;
            _knockdownElapsed = 0f;
            _knockdownCount = 0;
            _attackIndex = -1;
            _phase = AttackPhase.None;
            OnGetUp?.Invoke();
        }

        private void KnockOut()
        {
            _state = KnockdownState.KnockedOut;
            canAttack = false;
            isPlayerControlled = false; // включается заново в ResetForRound
            OnKnockedOut?.Invoke();
        }

        /// <summary>Reset для нового раунда: HP/стамина полные, состояние Standing.</summary>
        public void ResetForRound()
        {
            _state = KnockdownState.Standing;
            _attackIndex = -1;
            _phase = AttackPhase.None;
            _flinchTimer = 0f;
            _lungeOffset = 0f;
            _knockdownHoldProgress = 0f;
            _knockdownElapsed = 0f;
            _knockdownCount = 0;
            _currentHP = maxHP;
            _currentStamina = maxStamina;
            canAttack = true;
            isPlayerControlled = !IsBot(); // PlayerControlled — только для Player'а, бот всегда uncontrolled
            transform.rotation = Quaternion.Euler(0f, _facing * 90f, 0f);
            transform.position = new Vector3(_baseX, transform.position.y, transform.position.z);
        }

        private bool IsBot()
        {
            // бот всегда uncontrolled — проверяем по BoтController-ссылке
            return GetComponent<BotController>() != null;
        }

        // ---------- stamina ----------

        private void UpdateStamina()
        {
            if (_currentStamina < maxStamina)
            {
                _currentStamina = Mathf.Min(maxStamina, _currentStamina + staminaRegen * Time.deltaTime);
            }
        }

        // ---------- motion ----------

        private void ApplyMotion()
        {
            if (_state == KnockdownState.KnockedOut || _state == KnockdownState.KnockedDown)
            {
                ApplyKnockdownMotion();
                return;
            }

            // lunge offset per phase
            float targetLunge = 0f;
            float lungeSpeed = 10f;

            if (_attackIndex >= 0)
            {
                var data = AttackTable.Get(_attackIndex + 1);
                switch (_phase)
                {
                    case AttackPhase.Windup:
                        targetLunge = -data.LeanBack;
                        lungeSpeed = 22f;
                        break;
                    case AttackPhase.Active:
                        targetLunge = data.LungeAmount;
                        lungeSpeed = 80f;
                        break;
                    case AttackPhase.Recovery:
                        targetLunge = 0f;
                        lungeSpeed = 6f;
                        break;
                }
            }

            _lungeOffset = Mathf.Lerp(_lungeOffset, targetLunge, Mathf.Clamp01(Time.deltaTime * lungeSpeed));

            // flinch
            float flinchLeanDeg = 0f;
            _flinchOffsetX = 0f;
            if (_flinchTimer > 0f)
            {
                _flinchTimer -= Time.deltaTime;
                float t = Mathf.Clamp01(_flinchTimer / Mathf.Max(0.001f, _flinchDurationRemaining));
                _flinchOffsetX = _flinchPush * Mathf.SmoothStep(0f, 1f, t) * _flinchDirX;
                flinchLeanDeg = _flinchLean * Mathf.SmoothStep(0f, 1f, t);
            }

            // jolt after hitting
            float joltLeanDeg = 0f;
            if (_joltTimer > 0f)
            {
                _joltTimer -= Time.deltaTime;
                joltLeanDeg = _facing * 4f * Mathf.Clamp01(_joltTimer / 0.06f);
            }

            // smooth yaw toward facing (standing pose)
            float targetYaw = _facing >= 0f ? 90f : -90f;
            var target = Quaternion.Euler(0f, targetYaw, flinchLeanDeg + joltLeanDeg);
            transform.rotation = Quaternion.Slerp(transform.rotation, target, Mathf.Clamp01(Time.deltaTime * facingTurnSpeed));

            transform.position = new Vector3(
                _baseX + _lungeOffset * _facing + _flinchOffsetX,
                transform.position.y,
                transform.position.z);
        }

        /// <summary>Ракетный эффект падения: тело наклоняется к стороне,
        /// root немного приподнимается и опускается на пол.</summary>
        private void ApplyKnockdownMotion()
        {
            // fall mimics: body tips sideways and root moves toward ground
            float duration = knockdownFallDuration;
            float t = Mathf.Clamp01(_knockdownElapsed / Mathf.Max(0.001f, duration));
            float ease = Mathf.SmoothStep(0f, 1f, t);

            // drop: root y из 0 к 0.32 (погружение в пол + облегчение видимости)
            float restY = 0.34f;
            float currentY = Mathf.Lerp(transform.position.y, restY, Mathf.Clamp01(Time.deltaTime * 12f));

            // rotation: yaw (facing) остаётся, Z — типы 90°
            float targetYaw = _facing >= 0f ? 90f : -90f;
            float lieAngle = _facing * 88f;
            var target = Quaternion.Euler(0f, targetYaw, lieAngle * ease);
            transform.rotation = Quaternion.Slerp(transform.rotation, target, Mathf.Clamp01(Time.deltaTime * 14f));

            transform.position = new Vector3(
                _baseX + _flinchOffsetX,
                currentY,
                transform.position.z);
        }
    }
}
