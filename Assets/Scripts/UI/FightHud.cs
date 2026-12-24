using UnityEngine;
using UnityEngine.UI;

namespace Nurmadog
{
    /// <summary>
    /// HP + стамина для обоих бойцов. Без надписей:
    /// Player в левом верхнем углу (зелёная HP, жёлтая стамина),
    /// Opponent в правом верхнем углу.
    /// </summary>
    public class FightHud : MonoBehaviour
    {
        [Header("Targets")]
        [SerializeField] private Fighter playerA;
        [SerializeField] private Fighter playerB;

        [Header("Player")]
        [SerializeField] private Image playerHpFill;
        [SerializeField] private Image playerStaminaFill;

        [Header("Opponent")]
        [SerializeField] private Image opponentHpFill;
        [SerializeField] private Image opponentStaminaFill;

        [Header("Motion")]
        [SerializeField] private float ease = 10f;

        public void SetTargets(Fighter a, Fighter b,
                               Image hpA, Image staminaA,
                               Image hpB, Image staminaB)
        {
            playerA = a;
            playerB = b;
            playerHpFill = hpA;
            playerStaminaFill = staminaA;
            opponentHpFill = hpB;
            opponentStaminaFill = staminaB;
        }

        private void LateUpdate()
        {
            if (playerA != null)
            {
                UpdateBar(playerHpFill, playerA.HPFraction);
                UpdateBar(playerStaminaFill, playerA.StaminaFraction);
            }
            if (playerB != null)
            {
                UpdateBar(opponentHpFill, playerB.HPFraction);
                UpdateBar(opponentStaminaFill, playerB.StaminaFraction);
            }
        }

        private void UpdateBar(Image img, float fraction)
        {
            if (img == null) return;
            img.fillAmount = Mathf.Lerp(img.fillAmount, Mathf.Clamp01(fraction), Mathf.Clamp01(Time.deltaTime * ease));
        }
    }
}
