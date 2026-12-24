using System.Collections.Generic;

namespace Nurmadog
{
    /// <summary>
    /// Настройки текущего боя, выбранные в меню.
    /// Синглтон-static для передачи между сценами внутри сессии игры.
    /// </summary>
    public static class FightSetup
    {
        public static readonly string[] FighterNames = { "Беля", "Шрам", "Серый" };

        public static int SelectedFighterIndex = 0;    // 0 = Беля, 1 = Шрам, 2 = Серый
        public static int OpponentIndex = 1;
        public static string PlayerName => FighterNames[SelectedFighterIndex];
        public static string OpponentName => FighterNames[OpponentIndex];

        public static int TotalRounds = 3;             // 3 или 5
        public static int RoundLengthSeconds = 60;     // 60 или 90

        // сюжет появляется при первом нажатии «Играть»
        public static bool StoryShownOnce = false;

        // если выставлено — меню переходит сразу к выбору бойца (после сюжета)
        public static bool GoToSelectNext = false;

        // маленький трюк: помечает, что история проиграна в этой сессии
        public static void MarkStoryShown() => StoryShownOnce = true;
        public static void MarkSelectNext() => GoToSelectNext = true;

        public static void Save(int playerIndex, int opponentIndex, int totalRounds, int roundLengthSeconds)
        {
            SelectedFighterIndex = System.Math.Clamp(playerIndex, 0, FighterNames.Length - 1);
            OpponentIndex = System.Math.Clamp(opponentIndex, 0, FighterNames.Length - 1);
            TotalRounds = totalRounds;
            RoundLengthSeconds = roundLengthSeconds;
        }
    }
}
