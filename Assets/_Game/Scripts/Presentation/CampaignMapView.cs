using System;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.UI;
using Veilward.Infrastructure;

namespace Veilward.Presentation
{
    public sealed class CampaignMapView : MonoBehaviour
    {
        private static readonly Color32 UnlockedIllustrationText = new Color32(245, 233, 209, 255);
        private static readonly Color32 LockedIllustrationText = new Color32(194, 186, 174, 215);
        private static readonly Color32 RecordHighlightColor = new Color32(236, 198, 122, 255);
        private static readonly Color32 RecordMutedColor = new Color32(189, 182, 172, 235);

        [SerializeField] private GameObject menu;
        [SerializeField] private GameObject map;
        [SerializeField] private Button campaignButton;
        [SerializeField] private Button backButton;
        [SerializeField] private Button startButton;
        [SerializeField] private CampaignMapNode nodeTemplate;
        [SerializeField] private CampaignRoute route;
        [SerializeField] private Text menuStars;
        [SerializeField] private Text mapStars;
        [SerializeField] private Text missionTitle;
        [SerializeField] private Text missionNumber;
        [SerializeField] private Text missionRecord;
        [SerializeField] private Text startError;
        [SerializeField] private GameObject startErrorPanel;
        [SerializeField] private GameObject mapContent;
        [SerializeField] private Button illustrationButton;
        [SerializeField] private Text illustrationButtonLabel;
        [SerializeField] private Font illustrationDisplayFont;
        [SerializeField] private Font illustrationProgressFont;
        [SerializeField] private GameObject illustrationPanel;
        [SerializeField] private Button closeIllustrationButton;

        private CampaignMission[] _missions;
        private CampaignMapNode[] _nodes;
        private Vector2[] _positions;
        private bool[] _unlocked;
        private Func<int, bool> _start;
        private int _selected;

        internal bool IsOpen => map.activeSelf;
        internal Button CampaignButton => campaignButton;
        internal Button BackButton => backButton;
        internal Button StartButton => startButton;
        internal Button IllustrationButton => illustrationButton;
        internal Text IllustrationButtonLabel => illustrationButtonLabel;
        internal Button CloseIllustrationButton => closeIllustrationButton;
        internal bool IsIllustrationOpen => illustrationPanel.activeSelf;
        internal Text MenuStars => menuStars;
        internal Text MapStars => mapStars;
        internal Text MissionTitle => missionTitle;
        internal Text MissionNumber => missionNumber;
        internal Text MissionRecord => missionRecord;
        internal CampaignRoute Route => route;
        internal int MissionCount => _nodes?.Length ?? 0;
        internal int SelectedIndex => _selected;
        internal CampaignMapNode Node(int index) => _nodes[index];

        internal void Initialize(CampaignMission[] missions, Func<int, bool> start)
        {
            _missions = missions;
            _start = start;
            _nodes = new CampaignMapNode[missions.Length];
            _positions = new Vector2[missions.Length];
            _unlocked = new bool[missions.Length];
            _selected = 0;

            for (var index = 0; index < missions.Length; index++)
            {
                var capturedIndex = index;
                var node = Instantiate(nodeTemplate, nodeTemplate.transform.parent);
                node.gameObject.name = $"Mission Node {index + 1}";
                node.Initialize(missions[index].MapPosition, index + 1, () => SelectMission(capturedIndex));
                _nodes[index] = node;
                _positions[index] = missions[index].MapPosition;
            }

            route.SetRoute(_positions, _unlocked);
            campaignButton.onClick.AddListener(OpenMap);
            backButton.onClick.AddListener(CloseMap);
            startButton.onClick.AddListener(StartMission);
            illustrationButton.onClick.AddListener(OpenIllustration);
            closeIllustrationButton.onClick.AddListener(CloseIllustration);
        }

        private void Update()
        {
            if (!IsOpen || Keyboard.current?.escapeKey.wasPressedThisFrame != true) return;
            if (IsIllustrationOpen) CloseIllustration();
            else CloseMap();
        }

        internal void Refresh(CampaignProgressStore progress)
        {
            if (_nodes == null) return;
            for (var index = 0; index < _missions.Length; index++)
            {
                var mission = _missions[index];
                var best = mission.BestStars(progress);
                var unlocked = mission.IsUnlocked(progress, index == 0 ? null : _missions[index - 1]);
                _unlocked[index] = unlocked;
                _nodes[index].Show(UiStrings.Get(mission.DisplayKey), best, mission.MaximumStars, unlocked);
            }
            route.SetRoute(_positions, _unlocked);

            var (stars, illustrationUnlocked) = progress.GetRewardProgress();
            menuStars.text = UiStrings.Format(
                progress.IsCampaignCompleted ? "campaign.completed.stars" : "campaign.stars", stars, CampaignCatalog.MaximumStars);
            mapStars.text = UiStrings.Format("campaign.map_stars", stars, CampaignCatalog.MaximumStars);

            illustrationButton.interactable = illustrationUnlocked;
            illustrationButtonLabel.text = illustrationUnlocked
                ? UiStrings.Get("campaign.illustration.view")
                : UiStrings.Format("campaign.illustration.progress", stars, CampaignProgressStore.IllustrationStarThreshold);
            if (illustrationDisplayFont != null && illustrationProgressFont != null)
                illustrationButtonLabel.font = illustrationUnlocked ? illustrationDisplayFont : illustrationProgressFont;
            illustrationButtonLabel.fontSize = illustrationUnlocked ? 19 : 13;
            illustrationButtonLabel.fontStyle = illustrationUnlocked ? FontStyle.Normal : FontStyle.Bold;
            illustrationButtonLabel.color = illustrationUnlocked ? UnlockedIllustrationText : LockedIllustrationText;

            if (_selected < 0 || _selected >= _nodes.Length || !_nodes[_selected].Button.interactable)
                _selected = 0;
            ShowSelection();
        }

        internal void OpenAtMission(int index)
        {
            OpenMap();
            if (!IsOpen || index < 0 || index >= _nodes.Length || !_nodes[index].Button.IsInteractable()) return;
            SelectMission(index);
        }

        private void OpenMap()
        {
            if (IsOpen || !campaignButton.IsInteractable()) return;
            menu.SetActive(false);
            map.SetActive(true);
            startErrorPanel.SetActive(false);
            EventSystem.current?.SetSelectedGameObject(null);
        }

        private void CloseMap()
        {
            if (!IsOpen || IsIllustrationOpen) return;
            map.SetActive(false);
            menu.SetActive(true);
            EventSystem.current?.SetSelectedGameObject(null);
        }

        private void OpenIllustration()
        {
            if (!IsOpen || IsIllustrationOpen || !illustrationButton.IsInteractable()) return;
            mapContent.SetActive(false);
            illustrationPanel.SetActive(true);
            EventSystem.current?.SetSelectedGameObject(null);
        }

        private void CloseIllustration()
        {
            if (!IsIllustrationOpen) return;
            illustrationPanel.SetActive(false);
            mapContent.SetActive(true);
            EventSystem.current?.SetSelectedGameObject(null);
        }

        private void SelectMission(int index)
        {
            if (!IsOpen || IsIllustrationOpen || !_nodes[index].Button.isActiveAndEnabled || !_nodes[index].Button.IsInteractable()) return;
            _selected = index;
            startErrorPanel.SetActive(false);
            ShowSelection();
        }

        private void ShowSelection()
        {
            for (var index = 0; index < _nodes.Length; index++)
                _nodes[index].SetSelected(index == _selected);
            var node = _nodes[_selected];
            missionTitle.text = node.Title;
            missionNumber.text = UiStrings.Format("campaign.mission_number", _selected + 1);
            var hasRecord = node.BestStars > 0;
            missionRecord.text = hasRecord
                ? UiStrings.Format("campaign.best", node.BestStars, _missions[_selected].MaximumStars)
                : UiStrings.Get("campaign.no_record");
            missionRecord.color = hasRecord ? RecordHighlightColor : RecordMutedColor;
            startButton.interactable = node.Button.interactable;
        }

        private void StartMission()
        {
            if (!IsOpen || IsIllustrationOpen || !startButton.IsInteractable()) return;
            if (_start(_selected))
            {
                startButton.interactable = false;
                return;
            }

            if (!startButton.IsInteractable()) return;
            startError.text = UiStrings.Get("campaign.save.reset_failed");
            startErrorPanel.SetActive(true);
        }
    }
}
