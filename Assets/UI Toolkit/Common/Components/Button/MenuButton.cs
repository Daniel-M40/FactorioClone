using System;
using AudioSystem;
using UnityEngine;
using UnityEngine.UIElements;

namespace UI_Toolkit.Common.Components.Button
{
    namespace UI.Common.Components
    {
        public class MenuButton
        {
            private readonly AudioManager _audioManager;
            private readonly UnityEngine.UIElements.Button _button;

            public MenuButton(UnityEngine.UIElements.Button button)
            {
                _button = button;

                _audioManager = GameObject
                    .FindGameObjectWithTag("AudioManager")
                    .GetComponent<AudioManager>();

                if (_audioManager == null) Debug.LogError("Audio Manager is null.");

                if (_button == null)
                {
                    Debug.LogError("MenuButton: Button is null!");
                    return;
                }

                RegisterCallbacks();
            }

            public event Action OnClicked;
            public event Action OnHoverEnter;
            public event Action OnHoverExit;

            public void RegisterCallbacks()
            {
                _button.clicked += HandleClick;
                _button.RegisterCallback<MouseEnterEvent>(HandleMouseEnter);
                _button.RegisterCallback<MouseLeaveEvent>(HandleMouseLeave);
            }

            public void UnregisterCallbacks()
            {
                _button.clicked -= HandleClick;
                _button.UnregisterCallback<MouseEnterEvent>(HandleMouseEnter);
                _button.UnregisterCallback<MouseLeaveEvent>(HandleMouseLeave);
            }

            private void HandleClick()
            {
                _audioManager.PlayButtonClick();

                OnClicked?.Invoke();
            }

            private void HandleMouseEnter(MouseEnterEvent evt)
            {
                _audioManager.PlayButtonHover();
                OnHoverEnter?.Invoke();
            }

            private void HandleMouseLeave(MouseLeaveEvent evt)
            {
                OnHoverExit?.Invoke();
            }

            public void Enable()
            {
                _button.SetEnabled(true);
            }

            public void Disable()
            {
                _button.SetEnabled(false);
            }

            public void Show()
            {
                _button.style.display = DisplayStyle.Flex;
            }

            public void Hide()
            {
                _button.style.display = DisplayStyle.None;
            }

            public void RemoveFromClassList(string btnActive)
            {
                _button.RemoveFromClassList(btnActive);
            }

            public void AddToClassList(string btnActive)
            {
                _button.AddToClassList(btnActive);
            }

            public void ChangeLabel(string label)
            {
                _button.text = label;
            }
        }
    }
}