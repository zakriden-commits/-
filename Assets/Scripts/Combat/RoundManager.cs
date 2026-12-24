using System;
using UnityEngine;
using UnityEngine.UI;

namespace Nurmadog
{
    /// <summary>
    /// Контроллер раундов: вступление, таймер 60/90 сек, конец раунда
    /// по нокауту (счёт 1..10 → НОКАУТ) или по тайм-ауту (по HP),
    /// финальная победа. Счётчик раундов сохраняется между раундами.
    /// </summary>
    public class RoundManager : MonoBehaviour
    {
        [Header("Fighters")]
        [SerializeField] private Fighter fighterA;   // игрок
        [SerializeField] private Fighter fighterB;   // бот

        [Header("Round settings")]
        [SerializeField] private int totalRounds = 3;
        [SerializeField] private int roundLength = 60;
        [SerializeField] private int intermissionSeconds = 2;
        [SerializeField] private int roundEndSeconds = 4;
        [SerializeField] private string playerName = "Player";
        [SerializeField] private string opponentName = "Opponent";

        [Header("UI")]
        [SerializeField] private Text overlayText;  // центральный текст (счёт 1..10)
        [SerializeField] private Text roundText;    // маленький текст сверху

        public enum Phase { Intermission, Fighting, RoundEnd, Final }

        private Phase _phase = Phase.Intermission;
        private int _currentRound = 1;
        private int _winsA = 0;
        private int _winsB = 0;
        private float _phaseTimer;
        private float _timer;
        private string _roundResult; // "A" | "B" | "draw" — результат только что завершённого раунда

        public event Action<string> OnRoundEnd;   // 1 раз в конце раунда, аргумент — результат
        public event Action<string> OnGameEnd;    // 1 раз в конце финала, аргумент — победитель

        // ---------- bindings (editor) ----------

        public void Bind(Fighter player, Fighter opponent, Text overlay, Text roundInfo)
        {
            fighterA = player;
            fighterB = opponent;
            overlayText = overlay;
            roundText = roundInfo;
        }

        public void SetNames(string player, string opponent)
        {
            playerName = player;
            opponentName = opponent;
        }

        public void SetRoundLength(int seconds)
        {
            roundLength = Mathf.Max(30, seconds);
        }

        public void SetTotalRounds(int count)
        {
            totalRounds = Mathf.Max(1, count);
        }

        private int RoundsToWin => totalRounds / 2 + 1;

        // ---------- lifecycle ----------

        private void Awake()
        {
            // применяем настройки боя из меню (выбранный формат и имена)
            totalRounds = FightSetup.TotalRounds;
            roundLength = FightSetup.RoundLengthSeconds;
            playerName = FightSetup.PlayerName;
            opponentName = FightSetup.OpponentName;

            if (fighterA != null)
            {
                fighterA.OnKnockedOut += HandleKnockedOut;
                fighterA.OnCountTick += HandleCountTick;
                fighterA.OnGetUp += HandleGetUp;
            }
            if (fighterB != null)
            {
                fighterB.OnKnockedOut += HandleKnockedOut;
                fighterB.OnCountTick += HandleCountTick;
                fighterB.OnGetUp += HandleGetUp;
            }
        }

        private void OnDestroy()
        {
            if (fighterA != null)
            {
                fighterA.OnKnockedOut -= HandleKnockedOut;
                fighterA.OnCountTick -= HandleCountTick;
                fighterA.OnGetUp -= HandleGetUp;
            }
            if (fighterB != null)
            {
                fighterB.OnKnockedOut -= HandleKnockedOut;
                fighterB.OnCountTick -= HandleCountTick;
                fighterB.OnGetUp -= HandleGetUp;
            }
        }

        private void Start()
        {
            _currentRound = 1;
            _winsA = 0;
            _winsB = 0;
            BeginRound();
        }

        private void Update()
        {
            if (fighterA == null || fighterB == null) return;

            switch (_phase)
            {
                case Phase.Intermission:
                    _phaseTimer += Time.deltaTime;
                    SetCenterText($"РАУНД {_currentRound}", 130);
                    if (_phaseTimer >= intermissionSeconds)
                    {
                        _phase = Phase.Fighting;
                        _phaseTimer = 0f;
                        _timer = roundLength;
                        ClearCenterText();
                    }
                    break;

                case Phase.Fighting:
                    bool fighterDown = fighterA.IsInKnockdown || fighterB.IsInKnockdown;
                    if (!fighterDown)
                    {
                        _timer -= Time.deltaTime;
                        if (_timer <= 0f)
                        {
                            _timer = 0f;
                            FinishRoundByTimeout();
                        }
                    }
                    UpdateRoundInfoText();
                    break;

                case Phase.RoundEnd:
                    _phaseTimer += Time.deltaTime;
                    if (_phaseTimer >= roundEndSeconds)
                    {
                        FinishRoundAndAdvance();
                    }
                    break;

                case Phase.Final:
                    UpdateFinalText();
                    break;
            }
        }

        // ---------- round flow ----------

        private void BeginRound()
        {
            fighterA.ResetForRound();
            fighterB.ResetForRound();
            AudioManager.PlayGongStart();
            _phase = Phase.Intermission;
            _phaseTimer = 0f;
            _timer = roundLength;
            _roundResult = null;
            SetCenterText($"РАУНД {_currentRound}", 130);
            UpdateRoundInfoText();
        }

        private void FinishRoundByTimeout()
        {
            float hpA = fighterA.HPFraction;
            float hpB = fighterB.HPFraction;

            if (hpA > hpB) _roundResult = "A";
            else if (hpB > hpA) _roundResult = "B";
            else _roundResult = "draw";

            if (_roundResult == "A") _winsA++;
            else if (_roundResult == "B") _winsB++;

            OnRoundEnd?.Invoke(_roundResult);

            string winnerName = _roundResult == "A" ? playerName
                             : _roundResult == "B" ? opponentName
                             : null;
            SetCenterText(winnerName == null ? "НИЧЬЯ" : $"ПОБЕДА — {winnerName}", 110);
            _phase = Phase.RoundEnd;
            _phaseTimer = 0f;
            UpdateRoundInfoText();
        }

        private void HandleKnockedOut(Fighter knockedOutFighter)
        {
            // _currentRoundResult — тот, кто был нокаутирован
            _roundResult = knockedOutFighter == fighterB ? "A" : "B";
            if (_roundResult == "A") _winsA++;
            else _winsB++;

            OnRoundEnd?.Invoke(_roundResult);

            string winnerName = _roundResult == "A" ? playerName : opponentName;
            SetCenterText("НОКАУТ!", 180);
            _phase = Phase.RoundEnd;
            _phaseTimer = 0f;
        }

        private void HandleCountTick(int count)
        {
            if (_phase != Phase.Fighting) return;
            SetCenterText(count.ToString(), 200, new Color(1f, 0.95f, 0.3f));
        }

        private void HandleGetUp()
        {
            // после восстановления — скрываем счётчик
            if (_phase == Phase.Fighting) ClearCenterText();
        }

        private void FinishRoundAndAdvance()
        {
            if (_winsA >= RoundsToWin || _winsB >= RoundsToWin)
            {
                ShowFinal();
                return;
            }

            _currentRound++;
            BeginRound();
        }

        private void ShowFinal()
        {
            AudioManager.PlayGongEnd();
            _phase = Phase.Final;
            bool aWins = _winsA > _winsB;
            string winnerName = aWins ? playerName : opponentName;
            SetCenterText("ФИНАЛ", 150, new Color(1f, 0.9f, 0.3f));
            if (roundText != null)
                roundText.text = $"{aWins ? "ПОБЕДИТЕЛЬ: " + playerName : "ПОБЕДИТЕЛЬ: " + opponentName}   ({_winsA}:{_winsB})";
            OnGameEnd?.Invoke(winnerName);
        }

        private void UpdateFinalText()
        {
            if (roundText == null) return;
            bool aWins = _winsA > _winsB;
            string winnerName = aWins ? playerName : opponentName;
            roundText.text = $"{winnerName} — ПОБЕДИТЕЛЬ ({_winsA}:{_winsB})";
        }

        // ---------- helpers ----------

        private void UpdateRoundInfoText()
        {
            if (roundText == null) return;
            roundText.text = $"Раунд {_currentRound}/{totalRounds}   {FormatTime(_timer)}   {_winsA}:{_winsB}";
        }

        private void SetCenterText(string text, int fontSize, Color? color = null)
        {
            if (overlayText == null) return;
            overlayText.text = text;
            overlayText.fontSize = fontSize;
            overlayText.color = color ?? new Color(1f, 1f, 1f);
        }

        private void ClearCenterText()
        {
            if (overlayText == null) return;
            overlayText.text = string.Empty;
        }

        private static string FormatTime(float t)
        {
            int s = Mathf.Max(0, Mathf.CeilToInt(t));
            return $"{s / 60:00}:{s % 60:00}";
        }
    }
}
