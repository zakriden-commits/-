using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace Nurmadog
{
    /// <summary>
    /// Меню Nurmadog: Title → Select → Fight.
    /// Сюжет (Story.unity) проигрывается один раз за сессию при первом нажатии «Играть».
    /// После сюжета меню возвращается сразу в Select.
    /// </summary>
    public class MenuManager : MonoBehaviour
    {
        [Header("Panels")]
        [SerializeField] private GameObject titlePanel;
        [SerializeField] private GameObject selectPanel;

        [Header("Buttons")]
        [SerializeField] private Button playButton;
        [SerializeField] private Button confirmButton;
        [SerializeField] private Button backButton;

        [Header("Fighter selection")]
        [SerializeField] private Button[] playerButtons; // 3: Беля/Шрам/Серый
        [SerializeField] private Button[] opponentButtons; // 3
        [SerializeField] private PortraitRig[] portraits;

        [Header("Format selection")]
        [SerializeField] private Button[] formatButtons; // 0 = 3x60, 1 = 5x90

        public enum GameState { Title, Select }
        private GameState _state = GameState.Title;

        private int _selectedPlayer = -1;
        private int _selectedOpponent = -1;
        private int _selectedFormat = 0;

        public void Bind(GameObject titlePanel_, GameObject selectPanel_,
                         Button playBtn, Button confirmBtn, Button backBtn,
                         Button[] playerBtns, Button[] opponentBtns, Button[] formatBtns,
                         PortraitRig[] portraits_)
        {
            titlePanel = titlePanel_;
            selectPanel = selectPanel_;
            playButton = playBtn;
            confirmButton = confirmBtn;
            backButton = backBtn;
            playerButtons = playerBtns;
            opponentButtons = opponentBtns;
            formatButtons = formatBtns;
            portraits = portraits_;

            if (playButton != null) playButton.onClick.AddListener(OnPlayClicked);
            if (confirmButton != null) confirmButton.onClick.AddListener(OnConfirmClicked);
            if (backButton != null) backButton.onClick.AddListener(OnBackClicked);

            if (playerButtons != null)
            {
                for (int i = 0; i < playerButtons.Length; i++)
                {
                    int index = i;
                    if (playerButtons[i] != null) playerButtons[i].onClick.AddListener(() => OnPlayerSelected(index));
                }
            }
            if (opponentButtons != null)
            {
                for (int i = 0; i < opponentButtons.Length; i++)
                {
                    int index = i;
                    if (opponentButtons[i] != null) opponentButtons[i].onClick.AddListener(() => OnOpponentSelected(index));
                }
            }
            if (formatButtons != null)
            {
                for (int i = 0; i < formatButtons.Length; i++)
                {
                    int index = i;
                    if (formatButtons[i] != null) formatButtons[i].onClick.AddListener(() => OnFormatSelected(index));
                }
            }

            // после сюжета (сцена возвращена) — сразу открываем выбор бойцов
            if (FightSetup.GoToSelectNext)
            {
                FightSetup.GoToSelectNext = false;
                ShowState(GameState.Select);
                return;
            }
            ShowState(GameState.Title);
        }

        private void ShowState(GameState state)
        {
            _state = state;
            if (titlePanel != null) titlePanel.SetActive(state == GameState.Title);
            if (selectPanel != null) selectPanel.SetActive(state == GameState.Select);
            if (state == GameState.Select) RefreshSelectionUI();
        }

        private void OnPlayClicked()
        {
            if (!FightSetup.StoryShownOnce)
            {
                FightSetup.StoryShownOnce = true;
                // запускаем отдельную сцену сюжета
                SceneManager.LoadScene("Story");
                return;
            }
            ShowState(GameState.Select);
        }

        private void OnBackClicked()
        {
            ShowState(GameState.Title);
        }

        private void OnPlayerSelected(int index)
        {
            _selectedPlayer = index;
            // если выбран тот же игрок как противник — сбросить противника
            if (_selectedOpponent == index) _selectedOpponent = -1;
            RefreshSelectionUI();
        }

        private void OnOpponentSelected(int index)
        {
            if (index == _selectedPlayer) return; // нельзя выбрать игрока как противника
            _selectedOpponent = index;
            RefreshSelectionUI();
        }

        private void OnFormatSelected(int index)
        {
            _selectedFormat = index;
            RefreshSelectionUI();
        }

        private void RefreshSelectionUI()
        {
            // подсветка кнопок
            for (int i = 0; i < playerButtons.Length; i++)
            {
                if (playerButtons[i] != null)
                {
                    var img = playerButtons[i].GetComponent<Image>();
                    img.color = i == _selectedPlayer ? new Color(0.95f, 0.82f, 0.35f) : new Color(0.18f, 0.18f, 0.22f);
                }
            }
            for (int i = 0; i < opponentButtons.Length; i++)
            {
                if (opponentButtons[i] == null) continue;
                bool isSelectable = _selectedPlayer < 0 || i != _selectedPlayer;
                opponentButtons[i].interactable = isSelectable;
                var img = opponentButtons[i].GetComponent<Image>();
                img.color = i == _selectedOpponent ? new Color(0.95f, 0.55f, 0.35f)
                           : (isSelectable ? new Color(0.18f, 0.18f, 0.22f) : new Color(0.08f, 0.08f, 0.10f));
            }
            for (int i = 0; i < formatButtons.Length; i++)
            {
                if (formatButtons[i] == null) continue;
                var img = formatButtons[i].GetComponent<Image>();
                img.color = i == _selectedFormat ? new Color(0.35f, 0.65f, 0.95f) : new Color(0.18f, 0.18f, 0.22f);
            }
            if (confirmButton != null)
            {
                confirmButton.interactable = _selectedPlayer >= 0 && _selectedOpponent >= 0;
            }
            if (portraits != null)
            {
                for (int i = 0; i < portraits.Length; i++)
                {
                    if (portraits[i] != null) portraits[i].SetSelected(i == _selectedPlayer);
                }
            }
        }

        private void OnConfirmClicked()
        {
            if (_selectedPlayer < 0 || _selectedOpponent < 0) return;

            int totalRounds = _selectedFormat == 0 ? 3 : 5;
            int roundLength = _selectedFormat == 0 ? 60 : 90;

            FightSetup.Save(_selectedPlayer, _selectedOpponent, totalRounds, roundLength);
            SceneManager.LoadScene("Fight");
        }
    }
}
