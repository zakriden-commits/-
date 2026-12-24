using System.Collections;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.SceneManagement;

namespace Nurmadog
{
    /// <summary>
    /// Сюжет Nurmadog: 8 beat'ов, корусельки вместо Timeline.
    /// Beats: walk-in → Серый корпус → Шрам два джеба в голову (Серый падает)
    /// → Судья появляется → count 1..8 slow-mo → Серый встаёт и бьёт в затылок →
    /// госпиталь сцена → финал ("Мы ещё не закончили") → переход к выбору бойцов.
    /// </summary>
    public class StoryManager : MonoBehaviour
    {
        [Header("Characters")]
        [SerializeField] private Transform seriyRoot;
        [SerializeField] private Transform shramRoot;
        [SerializeField] private Transform judgeRoot;

        [Header("Camera / UI")]
        [SerializeField] private Camera cinematicCam;
        [SerializeField] private Text nameText;
        [SerializeField] private Text messageText;
        [SerializeField] private Text countText;
        [SerializeField] private Image fadeImage;
        [SerializeField] private Button skipButton;

        private bool _skipRequested;

        public void Bind(Transform seriy, Transform shram, Transform judge, Camera cam,
                         Text nameT, Text msgT, Text countT, Image fade, Button skip)
        {
            seriyRoot = seriy;
            shramRoot = shram;
            judgeRoot = judge;
            cinematicCam = cam;
            nameText = nameT;
            messageText = msgT;
            countText = countT;
            fadeImage = fade;
            skipButton = skip;
        }

        private void Start()
        {
            if (skipButton != null) skipButton.onClick.AddListener(OnSkip);

            if (judgeRoot != null) judgeRoot.gameObject.SetActive(false);

            // скрываем текст/счёт/фейд
            if (nameText != null) nameText.text = "";
            if (messageText != null) messageText.text = "";
            if (countText != null) countText.text = "";
            SetFadeAlpha(0f);

            Time.timeScale = 1f;
            StartCoroutine(RunStory());
        }

        private void OnSkip()
        {
            if (_skipRequested) return;
            _skipRequested = true;
            FinishToSelect();
        }

        // ---------- story structure ----------

        private IEnumerator RunStory()
        {
            // 1. Выход на ринг
            yield StartCoroutine(BeatWalkIn());

            // 2. Серый бьёт по корпусу
            yield StartCoroutine(BeatAttack(seriyRoot, shramRoot));

            // 3. Два джеба в голову — Серый падает
            yield StartCoroutine(BeatDoubleJab());

            // 4. Судья появляется
            yield StartCoroutine(BeatJudgeAppears());

            // 5. Зрители в шоке — Серый не встаёт — счёт 1..10 (slow-mo с 8)
            yield StartCoroutine(BeatCountAndSlowMo());

            // 6. Шрам радуется, Серый встаёт и бьёт в затылок
            yield StartCoroutine(BeatGetUpAndPunch());

            // 7. Госпиталь — продукты + сидя
            yield StartCoroutine(BeatHospital());

            // 8. Шрам лёжа отвечает — тихое затухание
            yield StartCoroutine(BeatEndHospital());

            FinishToSelect();
        }

        private IEnumerator BeatWalkIn()
        {
            // Серый вступает слева, Шрам справа; оба на ринге
            if (seriyRoot != null)
            {
                seriyRoot.position = new Vector3(-3.2f, seriyRoot.position.y, 0f);
                yield StartCoroutine(MoveToX(seriyRoot, -0.55f, 1.5f));
            }
            if (shramRoot != null)
            {
                shramRoot.position = new Vector3(3.2f, shramRoot.position.y, 0f);
                yield StartCoroutine(MoveToX(shramRoot, 0.55f, 1.5f));
            }
            // поза спокойных упругих — ровный кадр
            yield StartCoroutine(SetCamera(new Vector3(0f, 1.55f, -5.0f), new Vector3(0f, 1.25f, 0f), 1.6f));
            yield return new WaitForSecondsRealtime(0.6f);
        }

        private IEnumerator BeatAttack(Transform attacker, Transform victim)
        {
            // Серый (attacker) — lunge вперёд, flinch у victim
            yield StartCoroutine(AttackLunge(attacker, victim, 0.55f, 0.22f));
            yield return new WaitForSecondsRealtime(0.85f);
        }

        private IEnumerator BeatDoubleJab()
        {
            // Шрам наносит два джеба в голову Серому
            for (int i = 0; i < 2; i++)
            {
                yield StartCoroutine(AttackLunge(shramRoot, seriyRoot, 0.55f, 0.20f));
                yield return new WaitForSecondsRealtime(0.32f);
            }
            // Серый падает в нокдаун
            yield StartCoroutine(FallToKnockdown(seriyRoot));
            yield return new WaitForSecondsRealtime(0.8f);
        }

        private IEnumerator BeatJudgeAppears()
        {
            if (judgeRoot != null)
            {
                judgeRoot.gameObject.SetActive(true);
                SetCameraDirect(new Vector3(0.9f, 2.2f, -3.4f), new Vector3(0.45f, 1.4f, 0f));
            }
            yield return new WaitForSecondsRealtime(1.3f);
        }

        private IEnumerator BeatCountAndSlowMo()
        {
            if (countText != null) countText.gameObject.SetActive(true);

            // Серый лежит, Судья в кадре; Серый не встаёт (НЕ делает rise)
            SetCameraDirect(new Vector3(0.6f, 1.9f, -3.8f), new Vector3(0f, 1.2f, 0f));

            for (int i = 1; i <= 10; i++)
            {
                if (_skipRequested) yield break;
                if (countText != null)
                {
                    countText.text = i.ToString();
                    countText.color = new Color(1f, 0.95f, 0.35f);
                }

                if (i >= 8)
                {
                    Time.timeScale = 0.35f;
                    yield return new WaitForSecondsRealtime(1.5f);
                }
                else
                {
                    Time.timeScale = 1.0f;
                    yield return new WaitForSecondsRealtime(0.85f);
                }
            }

            Time.timeScale = 1.0f;
            if (countText != null) { countText.text = ""; }
            yield return new WaitForSecondsRealtime(0.4f);
        }

        private IEnumerator BeatGetUpAndPunch()
        {
            // Шрам подпрыгивает (пассив радости)
            if (shramRoot != null)
            {
                Vector3 basePos = shramRoot.position;
                for (int j = 0; j < 2; j++)
                {
                    yield StartCoroutine(JumpToY(j == 0 ? basePos + Vector3.up * 0.55f : basePos + Vector3.up * 0.45f, 0.42f));
                    yield return new WaitForSecondsRealtime(0.22f);
                }
                shramRoot.position = basePos;
            }

            // Серый встаёт
            yield StartCoroutine(RiseFromKnockdown(seriyRoot));
            yield return new WaitForSecondsRealtime(0.35f);

            // Серый бьёт Шрама в затылок — lunge + камера closer
            yield StartCoroutine(AttackLunge(seriyRoot, shramRoot, 0.85f, 0.30f));
            yield StartCoroutine(SetCamera(new Vector3(0.4f, 1.8f, -3.6f), new Vector3(0f, 1.2f, 0f), 0.9f));
            yield return new WaitForSecondsRealtime(1.1f);
        }

        private IEnumerator BeatHospital()
        {
            // госпиталь поменялся — фонарь+больниц-в реплики; смена фона,
            // Серый приходит с продуктами (показан 1 раз)
            if (cinematicCam != null) cinematicCam.backgroundColor = new Color(0.68f, 0.74f, 0.80f);
            SetCameraDirect(new Vector3(0f, 1.45f, -4.3f), new Vector3(0f, 1.0f, 0f));

            // Серый в госпитале — маэстро
            yield StartCoroutine(Say("Серый", "Через день Серый приходит с продуктами...", 2.2f));

            // шрам лежит/левой части (Визуально: Серый садится рядом)
            if (shramRoot != null)
            {
                shramRoot.position = new Vector3(1.4f, 0.22f, 0f);
                shramRoot.rotation = Quaternion.Euler(0f, -90f, 80f);
            }
            if (seriyRoot != null)
            {
                seriyRoot.position = new Vector3(0.55f, 0.0f, 0f);
                seriyRoot.rotation = Quaternion.Euler(0f, 0f, 0f);
            }

            // реплика
            yield StartCoroutine(Say("Серый", "Брат, прости меня за это. Я знаю, это спорт, так нельзя было", 3.6f));
        }

        private IEnumerator BeatEndHospital()
        {
            yield StartCoroutine(Say("Шрам", "Мы ещё не закончили", 2.6f));
            // Тихое затухание → фон в чёрный
            yield StartCoroutine(FadeTo(1f, 2.0f));
            yield return new WaitForSecondsRealtime(0.4f);
        }

        // ---------- helpers ----------

        private void FinishToSelect()
        {
            FightSetup.MarkSelectNext();
            SceneManager.LoadScene("MainMenu");
        }

        public void Skip()
        {
            if (_skipRequested) return;
            _skipRequested = true;
            FinishToSelect();
        }

        private IEnumerator WaitFor(float seconds)
        {
            yield return new WaitForSecondsRealtime(seconds);
        }

        private IEnumerator MoveToX(Transform t, float targetX, float duration)
        {
            if (t == null) yield break;
            Vector3 start = t.position;
            float elapsed = 0f;
            while (elapsed < duration)
            {
                elapsed += Time.deltaTime;
                float k = EaseInOut(Mathf.Clamp01(elapsed / duration));
                t.position = new Vector3(Mathf.Lerp(start.x, targetX, k), t.position.y, t.position.z);
                yield return null;
            }
            t.position = new Vector3(targetX, t.position.y, t.position.z);
        }

        private IEnumerator AttackLunge(Transform attacker, Transform victim, float distance, float duration)
        {
            if (attacker == null) yield break;
            float startX = attacker.position.x;
            float lungeX = startX + distance * Mathf.Sign((victim != null ? victim.position.x : startX + 1f) - startX);
            float elapsed = 0f;
            while (elapsed < duration)
            {
                elapsed += Time.deltaTime;
                float k = EaseInOut(Mathf.Clamp01(elapsed / duration));
                attacker.position = new Vector3(Mathf.Lerp(startX, lungeX, k), attacker.position.y, attacker.position.z);
                yield return null;
            }
            // flinch victim
            if (victim != null) yield StartCoroutine(Flinch(victim, 0.22f, 0.32f));
            // вернуться
            float elapsed2 = 0f;
            while (elapsed2 < 0.5f)
            {
                elapsed2 += Time.deltaTime;
                float k = EaseInOut(elapsed2 / 0.5f);
                attacker.position = new Vector3(Mathf.Lerp(lungeX, startX, k), attacker.position.y, attacker.position.z);
                yield return null;
            }
            attacker.position = new Vector3(startX, attacker.position.y, attacker.position.z);
        }

        private IEnumerator Flinch(Transform victim, float amount, float duration)
        {
            if (victim == null) yield break;
            Vector3 start = victim.position;
            float elapsed = 0f;
            while (elapsed < duration)
            {
                elapsed += Time.deltaTime;
                float k = 1f - EaseInOut(Mathf.Clamp01(elapsed / duration));
                victim.position = new Vector3(Mathf.Lerp(start.x + amount * Mathf.Sign(victim.position.x - 0f), start.x, k), victim.position.y, victim.position.z);
                yield return null;
            }
            victim.position = start;
        }

        private IEnumerator FallToKnockdown(Transform f)
        {
            if (f == null) yield break;
            Vector3 startPos = f.position;
            Quaternion startRot = f.rotation;
            float elapsed = 0f;
            float dur = 0.45f;
            while (elapsed < dur)
            {
                elapsed += Time.deltaTime;
                float k = EaseInOut(Mathf.Clamp01(elapsed / dur));
                f.position = new Vector3(Mathf.Lerp(startPos.x, startPos.x - 0.45f, k),
                                         Mathf.Lerp(startPos.y, 0.18f, k), f.position.z);
                f.rotation = Quaternion.Slerp(startRot, Quaternion.Euler(0f, startRot.eulerAngles.y, 85f), k);
                yield return null;
            }
        }

        private IEnumerator RiseFromKnockdown(Transform f)
        {
            if (f == null) yield break;
            Vector3 startPos = f.position;
            Quaternion startRot = f.rotation;
            float elapsed = 0f;
            float dur = 0.55f;
            while (elapsed < dur)
            {
                elapsed += Time.deltaTime;
                float k = EaseInOut(Mathf.Clamp01(elapsed / dur));
                f.position = new Vector3(Mathf.Lerp(startPos.x, startPos.x + 0.35f, k),
                                         Mathf.Lerp(startPos.y, 0f, k), f.position.z);
                f.rotation = Quaternion.Slerp(startRot, Quaternion.Euler(0f, startRot.eulerAngles.y, 0f), k);
                yield return null;
            }
        }

        private IEnumerator JumpToY(Vector3 targetPos, float duration)
        {
            Transform t = shramRoot;
            if (t == null) yield break;
            Vector3 start = t.position;
            float elapsed = 0f;
            while (elapsed < duration)
            {
                elapsed += Time.deltaTime;
                float k = EaseInOut(Mathf.Clamp01(elapsed / duration));
                t.position = new Vector3(Mathf.Lerp(start.x, targetPos.x, k), Mathf.Lerp(start.y, targetPos.y, k), t.position.z);
                yield return null;
            }
            // back down
            elapsed = 0f;
            while (elapsed < duration)
            {
                elapsed += Time.deltaTime;
                float k = EaseInOut(Mathf.Clamp01(elapsed / duration));
                t.position = new Vector3(Mathf.Lerp(targetPos.x, start.x, k), Mathf.Lerp(targetPos.y, start.y, k), t.position.z);
                yield return null;
            }
            t.position = start;
        }

        private IEnumerator SetCamera(Vector3 targetPos, Vector3 targetLookAt, float duration)
        {
            if (cinematicCam == null) yield break;
            Vector3 startPos = cinematicCam.transform.position;
            Quaternion startRot = cinematicCam.transform.rotation;
            Vector3 startLook = startPos + startRot * Vector3.forward * 5f;
            float elapsed = 0f;
            while (elapsed < duration)
            {
                elapsed += Time.deltaTime;
                float k = EaseInOut(Mathf.Clamp01(elapsed / duration));
                cinematicCam.transform.position = Vector3.Lerp(startPos, targetPos, k);
                var look = Vector3.Lerp(startLook, targetLookAt, k);
                cinematicCam.transform.rotation = Quaternion.Slerp(startRot, Quaternion.LookRotation(look - cinematicCam.transform.position), k);
                yield return null;
            }
        }

        private IEnumerator FadeTo(float alpha, float duration)
        {
            if (fadeImage == null) yield break;
            float start = fadeImage.color.a;
            float elapsed = 0f;
            while (elapsed < duration)
            {
                elapsed += Time.deltaTime;
                float k = Mathf.Clamp01(elapsed / duration);
                fadeImage.color = new Color(0f, 0f, 0f, Mathf.Lerp(start, alpha, k));
                yield return null;
            }
        }

        private void SetCameraDirect(Vector3 pos, Vector3 look)
        {
            if (cinematicCam == null) return;
            cinematicCam.transform.position = pos;
            cinematicCam.transform.rotation = Quaternion.LookRotation(look - pos);
        }

        private void SetFadeAlpha(float alpha)
        {
            if (fadeImage == null) return;
            fadeImage.color = new Color(0f, 0f, 0f, alpha);
        }

        private IEnumerator Say(string speaker, string message, float duration = 2.5f)
        {
            if (nameText != null) nameText.text = speaker ?? "";
            if (messageText != null) messageText.text = message ?? "";
            yield return new WaitForSecondsRealtime(duration);
            if (nameText != null) nameText.text = "";
            if (messageText != null) messageText.text = "";
        }

        private static float EaseInOut(float t)
        {
            t = Mathf.Clamp01(t);
            return t < 0.5f ? 2f * t * t : 1f - Mathf.Pow(-2f * t + 2f, 2f) / 2f;
        }
    }
}
