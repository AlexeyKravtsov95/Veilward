using UnityEngine;
using UnityEngine.Events;
using UnityEngine.UI;

namespace Veilward.Presentation
{
    public sealed class CampaignMapNode : MonoBehaviour
    {
        [SerializeField] private Button button;
        [SerializeField] private Image medallion;
        [SerializeField] private GameObject selectedRing;
        [SerializeField] private GameObject lockIcon;
        [SerializeField] private Text number;
        [SerializeField] private Text missionName;
        [SerializeField] private Text stars;
        [SerializeField] private GameObject starBacking;

        internal Button Button => button;
        internal string Title => missionName.text;
        internal int BestStars { get; private set; }
        internal bool IsSelected => selectedRing.activeSelf;
        internal bool IsLocked => lockIcon.activeSelf;

        internal void Initialize(Vector2 position, int index, UnityAction select)
        {
            var rect = (RectTransform)transform;
            rect.anchorMin = rect.anchorMax = position;
            rect.anchoredPosition = Vector2.zero;
            number.text = index.ToString(System.Globalization.CultureInfo.InvariantCulture);
            button.onClick.AddListener(select);
            gameObject.SetActive(true);
        }

        internal void Show(string title, int best, int maximum, bool unlocked)
        {
            missionName.text = title;
            BestStars = best;
            button.interactable = unlocked;
            lockIcon.SetActive(!unlocked);
            number.gameObject.SetActive(unlocked);
            medallion.color = unlocked ? new Color32(246, 203, 124, 255) : new Color32(67, 83, 107, 255);
            starBacking.SetActive(unlocked && best > 0);
            stars.text = new string('★', best) + new string('☆', maximum - best);
        }

        internal void SetSelected(bool selected, bool hideSelectedName)
        {
            selectedRing.SetActive(selected && button.interactable);
            missionName.transform.parent.gameObject.SetActive(!selected || !hideSelectedName);
        }
    }
}
