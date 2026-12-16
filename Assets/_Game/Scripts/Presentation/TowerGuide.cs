using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.UI;
using Veilward.Domain;

namespace Veilward.Presentation
{
    public sealed class TowerGuide : MonoBehaviour
    {
        [Serializable]
        private struct Portrait
        {
            public string school;
            public GameObject[] levels;
        }

        [SerializeField] private GameObject overlay;
        [SerializeField] private RectTransform safe;
        [SerializeField] private CanvasGroup menu;
        [SerializeField] private Button openButton, backButton;
        [SerializeField] private Font displayFont;
        [SerializeField] private Portrait[] portraits;

        private readonly Dictionary<(TowerDefinitionId, int), SpriteRenderer[]> _art = new();
        private TowerGuideCard _card;
        private int _closedFrame = -1;
        internal bool IsOpen => overlay.activeSelf;
        internal bool BlocksMenu => IsOpen || _closedFrame >= 0;
        internal Button OpenButton => openButton;
        internal Button BackButton => backButton;

        internal void Open(BattleScenarioConfig scenario)
        {
            if (BlocksMenu || !openButton.isActiveAndEnabled || !openButton.IsInteractable()) return;
            if (_card == null)
            {
                foreach (var portrait in portraits)
                for (int i = 0; i < portrait.levels.Length; i++)
                {
                    var layers = portrait.levels[i].GetComponentsInChildren<SpriteRenderer>(true);
                    Array.Sort(layers, (a, b) => b.transform.position.z.CompareTo(a.transform.position.z));
                    _art.Add((new TowerDefinitionId(portrait.school), i + 1), layers);
                }
                _card = new TowerGuideCard(safe, displayFont, new TowerGuideCatalog(scenario), _art);
            }

            menu.alpha = 0;
            menu.interactable = menu.blocksRaycasts = false;
            overlay.SetActive(true);
            EventSystem.current?.SetSelectedGameObject(null);
            _card.Show();
        }

        private void Awake() => backButton.onClick.AddListener(Close);

        private void OnDestroy()
        {
            if (backButton != null) backButton.onClick.RemoveListener(Close);
        }

        internal bool HandleBackAction()
        {
            if (!IsOpen) return false;
            Close();
            return true;
        }

        private void Close()
        {
            if (!IsOpen) return;
            overlay.SetActive(false);
            menu.alpha = 1;
            _closedFrame = Time.frameCount;
            EventSystem.current?.SetSelectedGameObject(null);
        }

        private void Update()
        {
            if (IsOpen && Keyboard.current?.escapeKey.wasPressedThisFrame == true) HandleBackAction();
        }

        // Возвращаем ввод после EventSystem, чтобы отпускание второго пальца не стало нажатием в меню.
        private void LateUpdate()
        {
            if (IsOpen) _card.RefreshIfNeeded();
            if (_closedFrame < 0 || _closedFrame == Time.frameCount || PointerHeld()) return;
            _closedFrame = -1;
            menu.interactable = menu.blocksRaycasts = true;
        }

        private static bool PointerHeld()
        {
            if (Mouse.current?.leftButton.isPressed == true) return true;
            if (Touchscreen.current != null)
                foreach (var touch in Touchscreen.current.touches)
                    if (touch.press.isPressed) return true;
            return false;
        }
    }
}
