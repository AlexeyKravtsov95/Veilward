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
        private const int FirstPageSize = 6;
        private const int FollowingPageSize = 4;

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
        [SerializeField] private Text missionRecord;
        [SerializeField] private Text startError;
        [SerializeField] private GameObject startErrorPanel;
        [SerializeField] private GameObject mapContent;
        [SerializeField] private Button illustrationButton;
        [SerializeField] private Text illustrationButtonLabel;
        [SerializeField] private GameObject illustrationPanel;
        [SerializeField] private Button closeIllustrationButton;

        [SerializeField] private Button previousPage;
        [SerializeField] private Button nextPage;
        [SerializeField] private Text pageCounter;
        [SerializeField] private GameObject sanctuaryCrystal;

        private CampaignMission[] _missions;
        private CampaignMapNode[] _nodes;
        private Func<int, bool> _start;
        private int _page;
        private int[] _selectionByPage;
        private int Selected => _selectionByPage[_page];

        internal static bool IsPageStart(int index) =>
            index == 0 || (index >= FirstPageSize && (index - FirstPageSize) % FollowingPageSize == 0);

        private static int PageStart(int page) => page == 0 ? 0 : FirstPageSize + (page - 1) * FollowingPageSize;

        internal bool IsOpen => map.activeSelf;
        internal Button CampaignButton => campaignButton;
        internal Button BackButton => backButton;
        internal Button PreviousPageButton => previousPage;
        internal Button NextPageButton => nextPage;
        internal Button StartButton => startButton;
        internal Button IllustrationButton => illustrationButton;
        internal Text IllustrationButtonLabel => illustrationButtonLabel;
        internal Button CloseIllustrationButton => closeIllustrationButton;
        internal bool IsIllustrationOpen => illustrationPanel.activeSelf;
        internal Text MenuStars => menuStars;
        internal Text MissionTitle => missionTitle;
        internal Text MissionRecord => missionRecord;
        internal CampaignMapNode Node(int index) => _nodes[index];

        internal void Initialize(CampaignMission[] missions, Func<int, bool> start)
        {
            _missions = missions;
            _start = start;
            _nodes = new CampaignMapNode[missions.Length];
            var pageCount = 1 + Mathf.CeilToInt(Mathf.Max(0, missions.Length - FirstPageSize) / (float)FollowingPageSize);
            _selectionByPage = new int[pageCount];
            for (var page = 0; page < pageCount; page++) _selectionByPage[page] = PageStart(page);
            for (var index = 0; index < missions.Length; index++)
            {
                var capturedIndex = index;
                var node = Instantiate(nodeTemplate, nodeTemplate.transform.parent);
                node.gameObject.name = $"Mission Node {index + 1}";
                node.Initialize(missions[index].MapPosition, index + 1, () => SelectMission(capturedIndex));
                _nodes[index] = node;
            }
            previousPage.onClick.AddListener(() => ChangePage(-1));
            nextPage.onClick.AddListener(() => ChangePage(1));
            pageCounter.transform.parent.gameObject.SetActive(pageCount > 1);
            ShowPage();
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
                _nodes[index].Show(UiStrings.Get(mission.DisplayKey), best, mission.MaximumStars, unlocked);
            }
            var (stars, illustrationUnlocked) = progress.GetRewardProgress();
            menuStars.text = mapStars.text = UiStrings.Format(
                progress.IsCampaignCompleted ? "campaign.completed.stars" : "campaign.stars", stars, CampaignCatalog.MaximumStars);
            illustrationButton.interactable = illustrationUnlocked;
            illustrationButtonLabel.text = illustrationUnlocked
                ? UiStrings.Get("campaign.illustration.view")
                : UiStrings.Format("campaign.illustration.progress", stars, CampaignProgressStore.IllustrationStarThreshold);
            for (var page = 0; page < _selectionByPage.Length; page++)
                if (!_nodes[_selectionByPage[page]].Button.interactable)
                    _selectionByPage[page] = PageStart(page);
            ShowPageCounter();
            ShowSelection();
        }

        internal void OpenAtMission(int index)
        {
            OpenMap();
            if (!IsOpen || !_nodes[index].Button.IsInteractable()) return;
            _page = index < FirstPageSize ? 0 : 1 + (index - FirstPageSize) / FollowingPageSize;
            ShowPage();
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

        private void ChangePage(int direction)
        {
            var page = _page + direction;
            if (!IsOpen || IsIllustrationOpen || page < 0 || page >= _selectionByPage.Length) return;
            _page = page;
            startErrorPanel.SetActive(false);
            EventSystem.current?.SetSelectedGameObject(null);
            ShowPage();
            ShowSelection();
        }

        private void ShowPage()
        {
            var start = PageStart(_page);
            var end = Mathf.Min(PageStart(_page + 1), _nodes.Length);
            var positions = new Vector2[end - start];
            for (var index = 0; index < _nodes.Length; index++)
            {
                var visible = index >= start && index < end;
                _nodes[index].gameObject.SetActive(visible);
                if (visible) positions[index - start] = _missions[index].MapPosition;
            }
            route.SetPositions(positions);
            previousPage.interactable = _page > 0;
            nextPage.interactable = _page + 1 < _selectionByPage.Length;
            ShowPageCounter();
        }

        private void ShowPageCounter() =>
            pageCounter.text = UiStrings.Format("campaign.page", _page + 1, _selectionByPage.Length);

        private void SelectMission(int index)
        {
            if (!IsOpen || IsIllustrationOpen || !_nodes[index].Button.isActiveAndEnabled || !_nodes[index].Button.IsInteractable()) return;
            _selectionByPage[_page] = index;
            startErrorPanel.SetActive(false);
            ShowSelection();
        }

        private void ShowSelection()
        {
            sanctuaryCrystal.SetActive(Selected == 0);
            for (var index = 0; index < _nodes.Length; index++)
                _nodes[index].SetSelected(index == Selected, hideSelectedName: index == 0);
            var node = _nodes[Selected];
            missionTitle.text = node.Title;
            missionRecord.text = node.BestStars > 0
                ? UiStrings.Format("campaign.best", node.BestStars, _missions[Selected].MaximumStars)
                : UiStrings.Get("campaign.no_record");
            startButton.interactable = node.Button.interactable;
        }

        private void StartMission()
        {
            if (!IsOpen || IsIllustrationOpen || !startButton.IsInteractable()) return;
            if (_start(Selected))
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
