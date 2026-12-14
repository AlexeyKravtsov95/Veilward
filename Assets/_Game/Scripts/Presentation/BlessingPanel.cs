using UnityEngine;
using UnityEngine.UI;
using Veilward.Domain;
using Object = UnityEngine.Object;

namespace Veilward.Presentation
{
    internal sealed class BlessingPanel
    {
        private static readonly Color Ink = new Color32(14, 28, 50, 255);
        private static readonly Color Gold = new Color32(255, 219, 158, 255);
        private readonly BattleSceneController _battle;
        private readonly BattleCheckpointController _save;
        private readonly RectTransform _safe, _shade, _panel, _cards, _badge, _info;
        private readonly Font _body, _display;
        private readonly Text _title, _subtitle, _confirmText, _retryText, _infoTitle, _infoText;
        private readonly Text[] _names = new Text[3], _details = new Text[3];
        private readonly EvolutionFrame[] _frames = new EvolutionFrame[3];
        private readonly GameObject[] _ticks = new GameObject[3];
        private readonly EvolutionButton _confirm, _retry;
        private readonly VeilwardUiGlyph _active;
        private BlessingOffer _offer;
        private string _selected, _shownActive;
        private UiLanguage? _language;
        private bool _failed;

        internal BlessingPanel(BattleSceneController battle, BattleCheckpointController save, BattlePauseController pause,
            RectTransform safe, Font body, VeilwardUiGlyph source)
        {
            _battle = battle;
            _save = save;
            _safe = safe;
            _body = body;
            _display = safe.Find("Phase Plate/Battle Phase")?.GetComponent<Text>()?.font ?? body;
            _shade = Rect("Blessing Overlay", safe, 0, 0, 0, 0);
            _shade.anchorMin = Vector2.zero;
            _shade.anchorMax = Vector2.one;
            var dim = Rect("Dim", _shade, 0, 0, 0, 0);
            dim.anchorMin = Vector2.zero;
            dim.anchorMax = Vector2.one;
            dim.sizeDelta = new Vector2(1024, 1024);
            dim.gameObject.AddComponent<Image>().color = new Color32(4, 10, 25, 173);
            _panel = Rect("Blessing Panel", _shade, 0, 0, 678, 340);
            Frame(_panel, Ink, true);
            _title = Label(_panel, 0, 139, 540, 38, 29, true);
            _subtitle = Label(_panel, 0, 109, 550, 32, 17);
            var menu = Action("Blessing Pause", _panel, 294, 129, 46, 46, Gold, pause.Pause);
            Icon(source, menu.transform, VeilwardGlyph.Pause, 0, 30);
            _cards = Rect("Cards", _panel, 0, 0, 678, 340);
            var options = battle.Simulation.Blessings.Options;
            for (int i = 0; i < options.Count; i++)
            {
                var id = options[i];
                var button = Action("Blessing " + id, _cards, (i - 1) * 214, 0, 202, 180, Ink, () => Select(id));
                _frames[i] = (EvolutionFrame)button.targetGraphic;
                Icon(source, button.transform, Glyph(id), 47, 68);
                _names[i] = Label(button.transform, 0, -4, 192, 34, 21, true);
                _details[i] = Label(button.transform, 0, -49, 180, 68, 16);
                var tick = Rect("Selected", button.transform, 77, 65, 27, 27);
                _ticks[i] = tick.gameObject;
                Stroke(tick, -6, -2, 11, -45);
                Stroke(tick, 4, 1, 21, 52);
            }
            _confirm = Action("Accept Blessing", _cards, 0, -128, 232, 50, Ink, Confirm);
            _confirmText = Label(_confirm.transform, 0, 0, 210, 45, 22, true);
            _retry = Action("Retry Blessing Save", _panel, 0, -25, 238, 56, Ink, Retry);
            _retryText = Label(_retry.transform, 0, 0, 225, 46, 20, true);
            var badge = Action("Active Blessing", safe, 40, 40, 54, 54, Ink,
                () => _info.gameObject.SetActive(!_info.gameObject.activeSelf));
            _badge = (RectTransform)badge.transform;
            _badge.anchorMin = _badge.anchorMax = Vector2.zero;
            _active = Icon(source, badge.transform, VeilwardGlyph.Seal, 0, 42);
            _info = Rect("Blessing Details", _badge, 176, 21, 282, 96);
            Frame(_info, Ink, true);
            _infoTitle = Label(_info, 0, 22, 264, 32, 21, true);
            _infoText = Label(_info, 0, -15, 258, 52, 16);
            _info.gameObject.SetActive(false);
            _badge.gameObject.SetActive(false);
            _shade.gameObject.SetActive(false);
        }

        internal void Refresh()
        {
            var sim = _battle.Simulation;
            var visible = !_battle.IsPaused && _battle.ActiveModalOwner == BattleInputOwner.Blessing;
            var active = sim.ActiveBlessing != null && _battle.CanAcceptInput() &&
                sim.State.Phase is BattlePhase.Preparation or BattlePhase.WaveComplete;
            if (_badge.gameObject.activeSelf != active)
            {
                _badge.gameObject.SetActive(active);
                if (!active) _info.gameObject.SetActive(false);
            }
            if (_shade.gameObject.activeSelf != visible) _shade.gameObject.SetActive(visible);
            if (!visible && !active) return;
            if (visible)
            {
                var size = _safe.rect.size;
                _panel.localScale = Vector3.one * Mathf.Min(1, (size.x - 12) / 678, (size.y - 12) / 340);
                if (MultiTouch()) _confirm.CancelPress();
            }
            if (_offer == sim.PendingBlessing && _shownActive == sim.ActiveBlessing &&
                _failed == _battle.BlessingSaveBlocked && _language == UiStrings.Language) return;
            if (_offer != sim.PendingBlessing) _selected = null;
            _offer = sim.PendingBlessing;
            _shownActive = sim.ActiveBlessing;
            _language = UiStrings.Language;
            _failed = _battle.BlessingSaveBlocked;
            _confirm.CancelPress();
            _retry.CancelPress();
            if (active)
            {
                _active.Glyph = Glyph(_shownActive);
                _infoTitle.text = UiStrings.Get("blessing." + _shownActive);
                _infoText.text = _shownActive == Blessing.Gift
                    ? UiStrings.Format("blessing.received", Blessing.Gold) : Detail(_shownActive);
                return;
            }
            _cards.gameObject.SetActive(!_failed);
            _retry.gameObject.SetActive(_failed);
            _retryText.text = UiStrings.Get("action.retry_save");
            _title.text = UiStrings.Get(_failed ? "battle.save.warning" : "blessing.title");
            _subtitle.text = UiStrings.Get(_failed ? "pause.save.warning" : "blessing.duration");
            if (_failed) return;
            _confirmText.text = UiStrings.Get("blessing.confirm");
            for (int i = 0; i < 3; i++)
            {
                var id = _offer.Rules.Options[i];
                _names[i].text = UiStrings.Get("blessing." + id);
                _details[i].text = Detail(id);
            }
            Highlight();
        }


        private static bool MultiTouch() =>
            UnityEngine.InputSystem.EnhancedTouch.EnhancedTouchSupport.enabled &&
            UnityEngine.InputSystem.EnhancedTouch.Touch.activeTouches.Count > 1;

        private void Select(string id)
        {
            _confirm.CancelPress();
            if (MultiTouch() || !_battle.CanAcceptInput(BattleInputOwner.Blessing) ||
                _offer == null || _offer != _battle.Simulation.PendingBlessing || _failed) return;
            _selected = id;
            Highlight();
        }

        private void Highlight()
        {
            for (int i = 0; i < 3; i++)
            {
                bool on = _offer.Rules.Options[i] == _selected;
                _ticks[i].SetActive(on);
                _frames[i].DoubleBorder = on;
                _frames[i].color = on ? new Color32(22, 73, 82, 255) : new Color32(23, 40, 65, 255);
                _frames[i].SetVerticesDirty();
            }
            _confirm.interactable = _selected != null;
            _confirm.targetGraphic.color = _selected != null ? new Color32(154, 50, 55, 255) : Ink;
            _confirmText.color = _selected == null ? Color.gray : Gold;
        }

        private void Confirm()
        {
            if (_selected != null && !MultiTouch() && _battle.ConfirmBlessing(_offer, _selected)) Refresh();
        }

        private void Retry()
        {
            if (!_battle.BlessingSaveBlocked || !_save.RetrySave()) return;
            Refresh();
        }

        private static VeilwardGlyph Glyph(string id) => id switch
        {
            Blessing.Gift => VeilwardGlyph.Gold, Blessing.Sight => VeilwardGlyph.Gale,
            Blessing.Pact => VeilwardGlyph.Steam, Blessing.Breach => VeilwardGlyph.Stone,
            Blessing.Seal => VeilwardGlyph.Seal, _ => VeilwardGlyph.Flame
        };

        private static string Detail(string id) => UiStrings.Format("blessing." + id + ".detail", id switch
        {
            Blessing.Gift => Blessing.Gold, Blessing.Sight => Blessing.TowerRadius,
            Blessing.Pact => Blessing.HybridPercent, Blessing.Breach => Blessing.Penetration,
            Blessing.Seal => Blessing.SealRadius, _ => Blessing.WardenPercent
        });

        private static RectTransform Rect(string name, Transform parent, float x, float y, float w, float h)
        {
            var r = new GameObject(name, typeof(RectTransform)).GetComponent<RectTransform>();
            r.SetParent(parent, false);
            r.anchoredPosition = new Vector2(x, y);
            r.sizeDelta = new Vector2(w, h);
            return r;
        }

        private static void Stroke(Transform parent, int x, int y, int width, float angle)
        {
            var r = Rect("Tick", parent, x, y, width, 4);
            r.localRotation = Quaternion.Euler(0, 0, angle);
            var image = r.gameObject.AddComponent<Image>();
            image.color = Gold;
            image.raycastTarget = false;
        }

        private static EvolutionFrame Frame(RectTransform rect, Color color, bool border)
        {
            var frame = rect.gameObject.AddComponent<EvolutionFrame>();
            frame.DoubleBorder = border;
            frame.color = color;
            return frame;
        }

        private static EvolutionButton Action(string name, Transform parent, float x, float y, float w, float h,
            Color fill, UnityEngine.Events.UnityAction run)
        {
            var r = Rect(name, parent, x, y, w, h);
            var frame = Frame(r, fill, false);
            var b = r.gameObject.AddComponent<EvolutionButton>();
            b.targetGraphic = frame;
            b.onClick.AddListener(run);
            return b;
        }

        private Text Label(Transform parent, float x, float y, float w, float h, int size, bool title = false)
        {
            var label = Rect("Label", parent, x, y, w, h).gameObject.AddComponent<Text>();
            label.raycastTarget = false;
            label.font = title ? _display : _body;
            label.fontSize = size;
            label.resizeTextForBestFit = true;
            label.resizeTextMinSize = size - 3;
            label.resizeTextMaxSize = size;
            label.alignment = TextAnchor.MiddleCenter;
            label.color = title ? Gold : new Color32(255, 240, 218, 255);
            return label;
        }

        private static VeilwardUiGlyph Icon(VeilwardUiGlyph source, Transform parent, VeilwardGlyph glyph, int y, int size)
        {
            var icon = Object.Instantiate(source, parent);
            icon.rectTransform.anchorMin = icon.rectTransform.anchorMax = icon.rectTransform.pivot = Vector2.one * .5f;
            icon.rectTransform.anchoredPosition = new Vector2(0, y);
            icon.rectTransform.sizeDelta = Vector2.one * size;
            icon.Glyph = glyph;
            icon.raycastTarget = false;
            icon.color = Color.white;
            icon.gameObject.SetActive(true);
            return icon;
        }
    }
}
