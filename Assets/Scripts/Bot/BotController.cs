using UnityEngine;

namespace Nurmadog
{
    /// <summary>
    /// Бот среднего уровня: подоходит к игроку, когда слишком далеко,
    /// ходит прямо, останавливается в диапазоне удара и наносит атаку
    /// с реакционным задержкой (reactionTime) и небольшой вероятностью ошибиться
    /// (mistakeChance — удар по воздуху или слишком рано).
    /// </summary>
    public class BotController : MonoBehaviour
    {
        [Header("Target")]
        [SerializeField] private Fighter fighter;

        [Header("Дисбаланс")]
        [SerializeField] private float reactionTime = 0.26f;
        [SerializeField] private float minAttackCooldown = 0.55f;
        [SerializeField] private float maxAttackCooldown = 0.95f;
        [SerializeField] private float minRange = 0.7f;   // слишком близко — отступает
        [SerializeField] private float maxRange = 1.55f;  // выгодное расстояние
        [SerializeField] private float mistakeChance = 0.12f;
        [SerializeField] private float retreatChance = 0.30f;
        [SerializeField] private float retreatDuration = 0.45f;
        [SerializeField] private float reapproachInterval = 0.18f;

        private float _cooldownRemaining;
        private float _anticipationTimer;
        private float _retreatTimer;

        private void Awake()
        {
            if (fighter == null) fighter = GetComponent<Fighter>();

            if (fighter == null)
            {
                Debug.LogError("[Bot] Нет Fighter на объекте — добавь компоненту Fighter.");
                enabled = false;
                return;
            }

            // Бот не управляет input-клавиатурой
            fighter.IsPlayerControlled = false;
            _cooldownRemaining = Random.Range(0.3f, 0.6f);
        }

        private void Update()
        {
            if (fighter == null || fighter.Opponent == null) return;
            if (fighter.IsAttacking || fighter.IsFlinched || fighter.IsKilled || fighter.IsInKnockdown)
            {
                fighter.SetMoveInput(0f);
                _anticipationTimer = 0f;
                return;
            }

            var opponent = fighter.Opponent;
            float dist = Mathf.Abs(opponent.transform.position.x - fighter.transform.position.x);
            float dir = Mathf.Sign(opponent.transform.position.x - fighter.transform.position.x);

            // фаза ожидания с намерением (реакционное задержка)
            if (_anticipationTimer > 0f)
            {
                _anticipationTimer -= Time.deltaTime;
                fighter.SetMoveInput(0f);
                if (_anticipationTimer <= 0f) FireAttack();
                return;
            }

            // отступление
            if (_retreatTimer > 0f)
            {
                _retreatTimer -= Time.deltaTime;
                fighter.SetMoveInput(-dir);
                return;
            }

            // подоходим, если слишком далеко
            if (dist > maxRange)
            {
                fighter.SetMoveInput(dir);
                if (Random.value < mistakeChance)
                {
                    // ошибочно атакует даже из-за предела — из-за этого удар обычно промах
                    _anticipationTimer = reactionTime;
                }
                else
                {
                    _cooldownRemaining = Mathf.Min(_cooldownRemaining, reapproachInterval);
                }
                return;
            }

            // слишком близко — вероятно отступает
            if (dist < minRange && Random.value < retreatChance * Time.deltaTime * 4f)
            {
                _retreatTimer = retreatDuration;
                fighter.SetMoveInput(-dir);
                return;
            }

            // cooldown ticks down
            _cooldownRemaining -= Time.deltaTime;
            if (_cooldownRemaining > 0f)
            {
                fighter.SetMoveInput(0f);
                return;
            }

            // решаем — атакуем
            _anticipationTimer = reactionTime;
            fighter.SetMoveInput(0f);
            _cooldownRemaining = Random.Range(minAttackCooldown, maxAttackCooldown);
        }

        private void FireAttack()
        {
            int order = Random.Range(1, AttackTable.Count + 1);
            fighter.StartAttack(order);
        }
    }
}
