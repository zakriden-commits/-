using UnityEngine;

namespace Nurmadog
{
    /// <summary>Порядок ударов (1..6).</summary>
    public enum AttackType
    {
        LeftStraight,
        LeftSide,
        LeftUppercut,
        RightStraight,
        RightSide,
        RightUppercut
    }

    /// <summary>
    /// Описание одного удара: длительность фаз, дальность, урон, визуальный отход.
    /// </summary>
    public struct AttackData
    {
        public AttackType Type;
        public string ClipName; // имя Humanoid-клипа (для Этапа 6; сейчас не загружается)
        public int Damage;      // урон при попадании
        public float WindupDuration;
        public float ActiveDuration;
        public float RecoveryDuration;
        public float Reach;       // дальность поражения
        public float LeanBack;    // отход назад на взмахе (метры, визуально)
        public float LungeAmount; // бросок вперёд на активной фазе (метры)
        public int Order;         // 1..6
    }

    /// <summary>
    /// Таблица ударов: 1 прямой L, 2 боковой L, 3 апперкот L,
    /// 4 прямой R, 5 боковой R, 6 апперкот R.
    /// Числовые значения — дефолты, легко подкрутить.
    /// </summary>
    public static class AttackTable
    {
        private static readonly AttackData[] _attacks = new AttackData[]
        {
            new AttackData
            {
                Type = AttackType.LeftStraight,
                ClipName = "attack_left_straight",
                WindupDuration = 0.09f,
                ActiveDuration = 0.12f,
                RecoveryDuration = 0.24f,
                Reach = 1.05f,
                LeanBack = 0.25f,
                LungeAmount = 0.95f,
                Damage = 7,
                Order = 1
            },
            new AttackData
            {
                Type = AttackType.LeftSide,
                ClipName = "attack_left_side",
                WindupDuration = 0.12f,
                ActiveDuration = 0.11f,
                RecoveryDuration = 0.26f,
                Reach = 1.10f,
                LeanBack = 0.28f,
                LungeAmount = 1.00f,
                Damage = 9,
                Order = 2
            },
            new AttackData
            {
                Type = AttackType.LeftUppercut,
                ClipName = "attack_left_uppercut",
                WindupDuration = 0.16f,
                ActiveDuration = 0.12f,
                RecoveryDuration = 0.30f,
                Reach = 1.15f,
                LeanBack = 0.30f,
                LungeAmount = 0.90f,
                Damage = 13,
                Order = 3
            },
            new AttackData
            {
                Type = AttackType.RightStraight,
                ClipName = "attack_right_straight",
                WindupDuration = 0.09f,
                ActiveDuration = 0.12f,
                RecoveryDuration = 0.24f,
                Reach = 1.05f,
                LeanBack = 0.25f,
                LungeAmount = 0.95f,
                Damage = 7,
                Order = 4
            },
            new AttackData
            {
                Type = AttackType.RightSide,
                ClipName = "attack_right_side",
                WindupDuration = 0.12f,
                ActiveDuration = 0.11f,
                RecoveryDuration = 0.26f,
                Reach = 1.10f,
                LeanBack = 0.28f,
                LungeAmount = 1.00f,
                Damage = 9,
                Order = 5
            },
            new AttackData
            {
                Type = AttackType.RightUppercut,
                ClipName = "attack_right_uppercut",
                WindupDuration = 0.16f,
                ActiveDuration = 0.12f,
                RecoveryDuration = 0.30f,
                Reach = 1.15f,
                LeanBack = 0.30f,
                LungeAmount = 0.90f,
                Damage = 13,
                Order = 6
            }
        };

        public static int Count => _attacks.Length;

        /// <summary>Возвращает удар по порядковому номеру 1..6.</summary>
        public static AttackData Get(int order)
        {
            var idx = Mathf.Clamp(order - 1, 0, _attacks.Length - 1);
            return _attacks[idx];
        }

        /// <summary>Все удары по порядку (0..5).</summary>
        public static AttackData[] All()
        {
            return (AttackData[])_attacks.Clone();
        }
    }
}
