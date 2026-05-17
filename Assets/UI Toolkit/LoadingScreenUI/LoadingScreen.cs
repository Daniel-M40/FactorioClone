using System;
using UI;
using UI.Enums;
using UnityEngine;
using UnityEngine.UIElements;

namespace UI_Toolkit.LoadingScreenUI
{
    public class LoadingScreenUI : MonoBehaviour, IUnityUI
    {
        [SerializeField] private UIDocument uiDocument;
        private VisualElement _progressFill;
        private Label _progressLabel;
        private VisualElement _rootVisualElement;
        private Label _seedLabel;
        private Label _statusLabel;

        private Label _titleLabel;

        private void Awake()
        {
            uiDocument = GetComponent<UIDocument>();
            _rootVisualElement = uiDocument.rootVisualElement;

            _titleLabel = _rootVisualElement.Q<Label>("TitleLabel");
            _seedLabel = _rootVisualElement.Q<Label>("SeedLabel");
            _progressLabel = _rootVisualElement.Q<Label>("ProgressLabel");
            _statusLabel = _rootVisualElement.Q<Label>("StatusLabel");
            _progressFill = _rootVisualElement.Q<VisualElement>("ProgressBarFill");
        }

        public event Action<EGameUIState> OnContinue;
        public event Action<EGameUIState> OnExit;

        public void Show()
        {
            _rootVisualElement.style.display = DisplayStyle.Flex;
        }

        public void Hide()
        {
            _rootVisualElement.style.display = DisplayStyle.None;
        }

        public void ExitBtnClicked()
        {
            OnExit?.Invoke(EGameUIState.HUD);
        }

        public void SetSeed(int seed)
        {
            _seedLabel.text = $"Seed: {seed}";
        }

        public void UpdateProgress(float progress, string status)
        {
            // Clamp progress between 0 and 1
            progress = Mathf.Clamp01(progress);

            // Update progress bar
            _progressFill.style.width = Length.Percent(progress * 100f);

            // Update progress label
            _progressLabel.text = $"{Mathf.RoundToInt(progress * 100f)}%";

            // Update status text
            _statusLabel.text = status;
        }

        public void LoadingComplete()
        {
            OnContinue?.Invoke(EGameUIState.HUD);
        }
    }
}