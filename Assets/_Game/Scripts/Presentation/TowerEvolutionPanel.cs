using System;
using UnityEngine;
using UnityEngine.UI;
using Veilward.Domain;
using Object = UnityEngine.Object;

namespace Veilward.Presentation
{
    internal sealed class TowerEvolutionPanel
    {
        private const float Width = 286, Height = 424;
        private const float FirstRow = 50, RowStep = 44, PreviewBottom = 309, FormulaHeight = 29;
        private static readonly Color32 Ink = new Color32(14, 28, 50, 255);
        private static readonly Color32 Gold = new Color32(255, 219, 158, 255);
        private static readonly Color32 Paper = new Color32(255, 237, 208, 255);
        private static readonly Color32 Red = new Color32(139, 38, 42, 255);
        private static readonly string[] Numerals = { "", "I", "II", "III" };
        private readonly BattleSceneController _battle;
        private readonly BattlePlacementController _owner;
        private readonly RectTransform _root, _safe, _backing;
        private readonly Font _body, _display;
        private readonly Text _title, _ability, _stats, _action, _sell;
        private readonly Image[] _art;
        private readonly Row[] _rows = new Row[4];
        private readonly VeilwardUiGlyph _symbol, _leftElement, _rightElement;
        private readonly RectTransform _formula;
        private float _previewTop;
        private readonly EvolutionButton _confirm;
        private readonly BattleCameraFraming _camera;
        private TowerState _tower;
        private TowerDefinition _shown;
        private UiLanguage _language;
        private int _selected, _gold, _count;
        private Vector2 _size;
        private Rect _area;

        private sealed class Row
        {
            public Button Button;
            public Text Name, Detail;
            public VeilwardUiGlyph Mark;
            public Image[] Art;
            public TowerDefinition Result;
            public TowerEvolution Proposal;
            public TowerRecipe Recipe;
            public int Price, Level;
            public bool Upgrade;
        }

        public TowerEvolutionPanel(BattleSceneController battle, BattlePlacementController owner, Camera camera,
            RectTransform safe, Font body, VeilwardUiGlyph glyph)
        {
            _battle = battle;
            _owner = owner;
            _safe = safe;
            _body = body;
            _camera = camera.GetComponent<BattleCameraFraming>();
            if (_camera != null) _camera.SetBackdrop(battle.ActiveEnvironment);
            _display = safe.Find("Phase Plate/Battle Phase")?.GetComponent<Text>()?.font ?? body;
            _backing = Rect("Panel Backdrop", safe, 0, 0, 1, 1);
            _backing.gameObject.AddComponent<Image>().color = Ink;
            _backing.gameObject.SetActive(false);
            _root = Rect("Evolution", safe, 0, 0, Width, Height);
            _root.anchorMin = _root.anchorMax = _root.pivot = new Vector2(1, .5f);
            _root.gameObject.SetActive(false);
            var border = _root.gameObject.AddComponent<EvolutionFrame>();
            border.color = Ink;
            border.DoubleBorder = true;
            foreach (var item in safe.root.GetComponentsInChildren<Image>(true))
            {
                if (item.sprite == null || item.sprite.name != "Blossom") continue;
                var branch = Rect("Sakura", _root, 4, 0, 52, 52).gameObject.AddComponent<Image>();
                branch.sprite = item.sprite;
                branch.raycastTarget = false;
                break;
            }
            _symbol = Icon(glyph, _root, 26, 17, 26);
            _title = Label("Title", _root, 50, 8, 186, 41, 21, true);
            var close = Action("Close", _root, 236, 7, 42, 42, Ink, owner.CancelSelection);
            Label("Dismiss", close.transform, 0, 0, 42, 42, 23).text = UiStrings.Get("common.dismiss_symbol");
            for (var i = 0; i < _rows.Length; i++)
            {
                var index = i;
                var button = Action("Choice " + i, _root, 13, FirstRow + RowStep * i, 260, 42, Ink, () => Select(index));
                _rows[i] = new Row
                {
                    Button = button, Art = Layers(button.transform),
                    Name = Label("Name", button.transform, 61, 0, 194, 23, 18, true, TextAnchor.MiddleLeft),
                    Mark = Icon(glyph, button.transform, 61, 23, 17),
                    Detail = Label("Price", button.transform, 84, 21, 172, 20, 15, false, TextAnchor.MiddleLeft)
                };
            }
            _art = Layers(_root);
            _formula = Rect("Formula", _root, 0, 0, 90, FormulaHeight);
            _leftElement = Icon(glyph, _formula, 0, 0, FormulaHeight);
            _rightElement = Icon(glyph, _formula, 58, 0, FormulaHeight);
            var plus = Label("Plus", _formula, 32, 0, 26, FormulaHeight, 25);
            plus.text = "+";
            plus.color = Gold;
            _ability = Label("Effect", _root, 142, 228, 129, 68, 17, true);
            _stats = Label("Stats", _root, 15, 309, 256, 22, 14);
            _confirm = Action("Confirm", _root, 13, 332, 260, 44, Red, Confirm);
            _action = Label("Action", _confirm.transform, 2, 0, 256, 44, 21, true);
            var sell = Action("Sell", _root, 13, 378, 260, 38, Ink, owner.RequestSellSelectedTower);
            _sell = Label("Refund", sell.transform, 0, 0, 260, 38, 15);
            _sell.color = Gold;
        }

        public void Hide()
        {
            if (_root == null || !_root.gameObject.activeSelf) return;
            _backing.gameObject.SetActive(false);
            _root.gameObject.SetActive(false);
            if (_camera != null) _camera.ReserveRight(0);
            _tower = null;
        }

        public void Show(TowerState tower, int gold, int count)
        {
            if (!_root.gameObject.activeSelf || _size != _safe.rect.size || _area != Screen.safeArea)
            {
                _root.gameObject.SetActive(true);
                _size = _safe.rect.size;
                _area = Screen.safeArea;
                var scale = Mathf.Min(_size.y / Height, _size.x * .39f / Width);
                _root.localScale = Vector3.one * scale;
                _backing.gameObject.SetActive(true);
                var edge = _root.TransformPoint(_root.rect.min).x;
                var bottom = _safe.InverseTransformPoint(new Vector3(edge, 0));
                var upperCorner = _safe.InverseTransformPoint(new Vector3(Screen.width, Screen.height));
                SetRect(_backing, bottom.x - _safe.rect.xMin, _safe.rect.yMax - upperCorner.y, upperCorner.x - bottom.x, upperCorner.y - bottom.y);
                if (_camera != null) _camera.ReserveRight(1f - edge / Screen.width);
            }
            if (_tower == tower && _shown == tower.Definition && _gold == gold && _count == count &&
                _language == UiStrings.Language) return;
            _tower = tower;
            _shown = tower.Definition;
            _gold = gold;
            _count = count;
            _language = UiStrings.Language;
            var id = _shown.Id;
            _title.text = Name(id, tower.Level);
            _symbol.Glyph = TowerDisplay.Glyph(id);
            _sell.text = UiStrings.Format("tower.action.sell", (long)tower.InvestedGold * 70 / 100);
            var levels = _battle.Simulation.TowerCatalog.Get(id).Levels;
            var next = tower.Level < levels.Count ? levels[tower.Level] : null;
            Set(_rows[0], next ?? _shown, next == null ? tower.Level : tower.Level + 1, default);
            var n = 1;
            foreach (var recipe in TowerRecipe.Active)
                if (_battle.Simulation.TryPreviewEvolution(tower.Id, recipe.Result, out var offer))
                    Set(_rows[n++], offer.Result, tower.Level, offer, recipe);
            for (var i = n; i < _rows.Length; i++) _rows[i].Button.gameObject.SetActive(false);
            // Для трёх и менее вариантов возвращаем свободное место строкам, сохраняя высоту иллюстрации.
            float step = n == 4 ? RowStep : 53;
            for (int i = 0; i < n; i++)
            {
                var rect = (RectTransform)_rows[i].Button.transform;
                SetRect(rect, 13, FirstRow + step * i + (step - RowStep) * .5f, 260, 42);
            }
            _previewTop = FirstRow + n * step;
            Select(0);
        }

        private void Set(Row row, TowerDefinition result, int level, TowerEvolution proposal, TowerRecipe recipe = default)
        {
            row.Button.gameObject.SetActive(true);
            row.Result = result;
            row.Level = level;
            row.Proposal = proposal;
            row.Recipe = recipe;
            row.Upgrade = proposal.Result == null;
            row.Price = row.Upgrade ? result.Price : proposal.Price;
            row.Name.text = Name(result.Id, level);
            var locked = proposal.Failure == TowerOperationFailureReason.MissingPartner;
            var max = result == _shown;
            row.Mark.Glyph = locked ? VeilwardGlyph.Lock : VeilwardGlyph.Gold;
            row.Mark.gameObject.SetActive(!max);
            row.Detail.text = locked ? UiStrings.Format("evolution.partner", TowerDisplay.Name(proposal.Partner), row.Price)
                : max ? UiStrings.Get("tower.action.max_level") : row.Price.ToString(UiStrings.Culture);
            row.Detail.color = !locked && !max && row.Price > _gold ? new Color32(255, 163, 138, 255) : Gold;
            row.Name.color = locked ? new Color32(192, 189, 188, 255) : Paper;
            Draw(row.Art, result.Id, level, 6, 1, 50, 40, locked);
        }

        private void Select(int index)
        {
            if (_tower == null || !_root.gameObject.activeInHierarchy ||
                !_battle.CanAcceptInput(BattleInputOwner.Placement) || !_rows[index].Button.gameObject.activeSelf) return;
            _confirm.CancelPress();
            _selected = index;
            for (int i = 0; i < _rows.Length; i++)
            {
                var frame = (EvolutionFrame)_rows[i].Button.targetGraphic;
                frame.Border = i == index ? Gold : new Color32(172, 134, 87, 255);
                frame.color = i == index ? Red : new Color32(32, 49, 70, 255);
            }
            var choice = _rows[index];
            var result = choice.Result;
            var missing = choice.Proposal.Failure == TowerOperationFailureReason.MissingPartner;
            Draw(_art, result.Id, choice.Level, 12, _previewTop, 124, PreviewBottom - _previewTop, false);
            _formula.gameObject.SetActive(!choice.Upgrade);
            var effectTop = _previewTop;
            if (!choice.Upgrade)
            {
                // Порядок задаёт рецепт. Выбор второй основы не меняет стороны формулы.
                var recipe = choice.Recipe;
                SetElement(_leftElement, recipe.Left, missing && choice.Proposal.Partner == recipe.Left);
                SetElement(_rightElement, recipe.Right, missing && choice.Proposal.Partner == recipe.Right);
                var inset = Mathf.Max(0, (PreviewBottom - _previewTop - FormulaHeight - 54) * .5f);
                _formula.anchoredPosition = new Vector2(160, -_previewTop - inset);
                effectTop += FormulaHeight + inset;
            }
            SetRect(_ability.rectTransform, 137, effectTop, 136, PreviewBottom - effectTop);
            _ability.text = result.IntrinsicReaction != null
                ? UiStrings.Get(result.Id.Value == "steam" ? "evolution.steam" : "evolution.storm")
                : TowerDisplay.Effect(result);
            _stats.text = TowerDisplay.CoreStats(result, true, _battle.Simulation);
            _owner.ShowResultRange(_battle.Simulation.AttackRange(result));
            _confirm.interactable = choice.Upgrade ? result != _shown && _gold >= choice.Price : choice.Proposal.Available;
            _action.text = result == _shown ? UiStrings.Get("tower.action.max_level") :
                missing ? choice.Detail.text : choice.Price > _gold ? UiStrings.Format("tower.action.need_gold", choice.Price) :
                UiStrings.Format(choice.Upgrade ? "tower.action.upgrade" : "evolution.confirm", choice.Price);
        }

        private static void SetElement(VeilwardUiGlyph icon, TowerDefinitionId element, bool missing)
        {
            icon.Glyph = TowerDisplay.Glyph(element);
            icon.color = new Color(1f, 1f, 1f, missing ? .38f : 1f);
        }

        private void Confirm()
        {
            if (!_confirm.interactable || _tower == null || _tower.Definition != _shown ||
                _owner.SelectedTowerId != _tower.Id || !_battle.CanAcceptInput(BattleInputOwner.Placement)) return;
            var choice = _rows[_selected];
            var result = choice.Upgrade ? _owner.UpgradeSelectedTower() : _battle.ConfirmEvolution(choice.Proposal);
            if (result.Success) _owner.CancelSelection();
        }

        private static string Name(TowerDefinitionId id, int level) =>
            TowerDisplay.ArchetypeName(id) + " " + Numerals[level];

        private static RectTransform Rect(string name, Transform parent, float x, float y, float w, float h)
        {
            var rect = new GameObject(name, typeof(RectTransform)).GetComponent<RectTransform>();
            rect.SetParent(parent, false);
            SetRect(rect, x, y, w, h);
            return rect;
        }

        private static void SetRect(RectTransform rect, float x, float y, float w, float h)
        {
            rect.anchorMin = rect.anchorMax = rect.pivot = Vector2.up;
            rect.anchoredPosition = new Vector2(x, -y);
            rect.sizeDelta = new Vector2(w, h);
        }

        private static EvolutionButton Action(string name, Transform parent, float x, float y, float w, float h,
            Color32 color, UnityEngine.Events.UnityAction click)
        {
            var rect = Rect(name, parent, x, y, w, h);
            var frame = rect.gameObject.AddComponent<EvolutionFrame>();
            frame.color = color;
            var button = rect.gameObject.AddComponent<EvolutionButton>();
            button.targetGraphic = frame;
            var colors = button.colors;
            colors.fadeDuration = 0;
            colors.disabledColor = new Color(.64f, .64f, .7f, .75f);
            colors.selectedColor = Color.white;
            colors.highlightedColor = Color.white;
            button.colors = colors;
            button.onClick.AddListener(click);
            return button;
        }

        private Text Label(string name, Transform parent, float x, float y, float w, float h, int size,
            bool display = false, TextAnchor alignment = TextAnchor.MiddleCenter)
        {
            var label = Rect(name, parent, x, y, w, h).gameObject.AddComponent<Text>();
            label.raycastTarget = false;
            label.font = display ? _display : _body;
            label.fontSize = size;
            label.alignment = alignment;
            label.color = Paper;
            label.resizeTextForBestFit = true;
            label.resizeTextMinSize = 13;
            label.resizeTextMaxSize = size;
            return label;
        }

        private static VeilwardUiGlyph Icon(VeilwardUiGlyph source, Transform parent, float x, float y, float size)
        {
            var icon = Object.Instantiate(source, parent);
            SetRect(icon.rectTransform, x, y, size, size);
            icon.raycastTarget = false;
            icon.color = Color.white;
            icon.gameObject.SetActive(true);
            return icon;
        }

        internal static Image[] Layers(Transform parent)
        {
            var images = new Image[3];
            for (int i = 0; i < images.Length; i++)
            {
                var image = Rect("Art " + i, parent, 0, 0, 1, 1).gameObject.AddComponent<Image>();
                image.raycastTarget = false;
                images[i] = image;
            }
            return images;
        }

        // Слои префаба уже имеют авторские pivot, масштаб и глубину. Переносим их в плоскость uGUI.
        private void Draw(Image[] art, TowerDefinitionId id, int level, float x, float y, float w, float h, bool dim) =>
            Draw(art, _battle.TowerIllustration(id, level), x, y, w, h, dim);

        internal static void Draw(Image[] art, SpriteRenderer[] layers, float x, float y, float w, float h, bool dim = false)
        {
            var bounds = layers[0].bounds;
            foreach (var layer in layers) bounds.Encapsulate(layer.bounds);
            float scale = Mathf.Min(w / bounds.size.x, h / bounds.size.y);
            for (var i = 0; i < art.Length; i++)
            {
                var image = art[i];
                image.enabled = i < layers.Length;
                if (!image.enabled) continue;
                var sprite = layers[i];
                var b = sprite.bounds;
                image.sprite = sprite.sprite;
                image.color = dim ? new Color(.65f, .65f, .7f) : Color.white;
                SetRect(image.rectTransform, x + w / 2 + (b.min.x - bounds.center.x) * scale,
                    y + h / 2 - (b.max.y - bounds.center.y) * scale, b.size.x * scale, b.size.y * scale);
            }
        }
    }
}
