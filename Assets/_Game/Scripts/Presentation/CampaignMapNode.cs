using System.Globalization;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.UI;

namespace Veilward.Presentation
{
    public sealed class CampaignMapNode : MonoBehaviour
    {
        private static readonly Color32 UnlockedBorder = new Color32(232, 195, 121, 255);
        private static readonly Color32 SelectedBorder = new Color32(255, 244, 198, 255);
        private static readonly Color32 LockedBorder = new Color32(168, 152, 128, 215);
        private static readonly Color32 UnlockedFill = new Color32(255, 255, 255, 255);
        private static readonly Color32 LockedFill = new Color32(198, 206, 224, 232);
        private static readonly Color32 UnlockedNumber = new Color32(248, 240, 222, 255);
        private static readonly Color32 LockedNumber = new Color32(204, 198, 188, 225);

        [SerializeField] private Button button;
        [SerializeField] private Image medallion;
        [SerializeField] private Image borderRing;
        [SerializeField] private GameObject selectedRing;
        [SerializeField] private GameObject lockIcon;
        [SerializeField] private Text number;
        [SerializeField] private GameObject starsRoot;
        [SerializeField] private Image[] starIcons;
        [SerializeField] private Sprite filledStarSprite;
        [SerializeField] private Sprite emptyStarSprite;

        private bool _unlocked;

        internal Button Button => button;
        internal string Title { get; private set; } = string.Empty;
        internal int BestStars { get; private set; }
        internal bool IsSelected => selectedRing.activeSelf;
        internal bool IsLocked => lockIcon.activeSelf;
        internal bool IsNumberVisible => number.gameObject.activeInHierarchy && !string.IsNullOrEmpty(number.text);
        internal bool ShowsStars => starsRoot.activeSelf;
        internal RectTransform MedallionTransform => medallion.rectTransform;
        internal RectTransform StarsTransform => (RectTransform)starsRoot.transform;
        internal RectTransform LockTransform => (RectTransform)lockIcon.transform;
        internal Text NumberLabel => number;
        internal OpticalTextCentering NumberCentering => number.GetComponent<OpticalTextCentering>();

        internal void Initialize(Vector2 position, int index, UnityAction select)
        {
            var rect = (RectTransform)transform;
            rect.anchorMin = rect.anchorMax = position;
            rect.anchoredPosition = Vector2.zero;
            number.text = index.ToString(CultureInfo.InvariantCulture);
            button.onClick.AddListener(select);
            gameObject.SetActive(true);
        }

        internal void Show(string title, int best, int maximum, bool unlocked)
        {
            Title = title;
            BestStars = best;
            _unlocked = unlocked;
            button.interactable = unlocked;
            lockIcon.SetActive(!unlocked);
            number.gameObject.SetActive(true);
            number.color = unlocked ? UnlockedNumber : LockedNumber;
            medallion.color = unlocked ? UnlockedFill : LockedFill;
            borderRing.color = unlocked ? UnlockedBorder : LockedBorder;

            starsRoot.SetActive(unlocked);
            if (starIcons != null)
            {
                for (var i = 0; i < starIcons.Length; i++)
                {
                    var visible = unlocked && i < maximum;
                    starIcons[i].gameObject.SetActive(visible);
                    if (visible) starIcons[i].sprite = i < best ? filledStarSprite : emptyStarSprite;
                }
            }
        }

        internal void SetSelected(bool selected)
        {
            var active = selected && button.interactable;
            selectedRing.SetActive(active);
            borderRing.color = active ? SelectedBorder : _unlocked ? UnlockedBorder : LockedBorder;
        }
    }
}
