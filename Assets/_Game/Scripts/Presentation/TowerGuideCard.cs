using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.UI;
using Veilward.Domain;

namespace Veilward.Presentation
{
    // Один набор элементов на всё время жизни меню. Перерисовка только при смене выбора, языка или размера.
    internal sealed class TowerGuideCard
    {
        private static readonly Color Ink = new Color32(14, 28, 50, 255);
        private static readonly Color Tile = new Color32(26, 47, 74, 255);
        private static readonly Color Selected = new Color32(128, 43, 48, 255);
        private static readonly Color Gold = new Color32(255, 213, 139, 255);
        private static readonly Color Paper = new Color32(255, 241, 216, 255);
        private readonly RectTransform _safe, _panel;
        private readonly TowerGuideCatalog _catalog;
        private readonly IReadOnlyDictionary<(TowerDefinitionId, int), SpriteRenderer[]> _art;
        private readonly Text _bases, _hybrids, _name, _school, _cost, _stats, _effect, _formula, _description;
        private readonly ScrollRect _scroll;
        private readonly Image[] _portrait;
        private readonly TileButton[] _schools, _levels, _links;
        private TowerDefinitionId _selection;
        private int _level;
        private Vector2 _size;
        private UiLanguage _language;

        public TowerGuideCard(RectTransform safe, Font display, TowerGuideCatalog catalog,
            IReadOnlyDictionary<(TowerDefinitionId, int), SpriteRenderer[]> art)
        {
            _safe = safe;
            _catalog = catalog;
            _art = art;
            _bases = Label("Bases", safe, 19, Gold, display);
            _hybrids = Label("Hybrids", safe, 19, Gold, display);
            _schools = catalog.Schools.Select(id => new TileButton("School " + id.Value, safe, () => Select(id), 1)).ToArray();
            _panel = Rect("Guide Card", safe);
            var border = _panel.gameObject.AddComponent<EvolutionFrame>();
            border.color = Ink;
            border.DoubleBorder = true;
            _portrait = TowerEvolutionPanel.Layers(_panel);
            _school = Label("School", _panel, 14, Gold);
            _school.alignment = TextAnchor.MiddleLeft;
            _cost = Label("Price", _panel, 14, Gold);
            _cost.alignment = TextAnchor.MiddleRight;
            _name = Label("Guardian", _panel, 25, Paper, display);
            _name.alignment = TextAnchor.MiddleLeft;
            _levels = Enumerable.Range(1, TowerArchetypeDefinition.RequiredLevelCount)
                .Select(level => new TileButton("Level " + level, _panel, () => { _level = level; Render(); }, 0)).ToArray();
            _stats = Label("Stats", _panel, 15, Gold);
            _stats.fontStyle = FontStyle.Bold;
            _effect = Label("Effect", _panel, 15, Paper);
            _formula = Label("Formula", _panel, 15, Gold);
            _links = new TileButton[catalog.Schools.Max(id => catalog.Recipes.Count(r => r.TryPartner(id, out _)))];
            for (int i = 0; i < _links.Length; i++)
            {
                int slot = i;
                _links[i] = new TileButton("Link " + i, _panel, () => Select(_links[slot].Target), 3);
            }

            var viewport = Rect("Guide Details", _panel);
            viewport.gameObject.AddComponent<Image>().color = new Color32(14, 28, 50, 1);
            viewport.gameObject.AddComponent<RectMask2D>();
            _description = Label("Description", viewport, 15, Paper);
            _description.alignment = TextAnchor.UpperLeft;
            _scroll = viewport.gameObject.AddComponent<ScrollRect>();
            _scroll.viewport = viewport;
            _scroll.content = _description.rectTransform;
            _scroll.movementType = ScrollRect.MovementType.Clamped;
            _scroll.horizontal = false;
            _scroll.scrollSensitivity = 24;
            var rail = Rect("Scroll Track", _panel);
            rail.gameObject.AddComponent<Image>().color = Tile;
            var thumb = Rect("Thumb", rail).gameObject.AddComponent<Image>();
            thumb.color = Gold;
            thumb.rectTransform.sizeDelta = Vector2.zero;
            var bar = rail.gameObject.AddComponent<Scrollbar>();
            bar.handleRect = thumb.rectTransform;
            bar.targetGraphic = thumb;
            bar.direction = Scrollbar.Direction.BottomToTop;
            _scroll.verticalScrollbar = bar;
            _scroll.verticalScrollbarVisibility = ScrollRect.ScrollbarVisibility.AutoHide;
        }

        public void Show()
        {
            _level = 1;
            Select(new TowerDefinitionId("flame"));
        }

        public void RefreshIfNeeded()
        {
            if (_language != UiStrings.Language || _size != _safe.rect.size) Render();
        }

        private void Select(TowerDefinitionId id)
        {
            _selection = id;
            Render();
        }

        private void Render()
        {
            _language = UiStrings.Language;
            _size = _safe.rect.size;
            float width = Mathf.Min(840, _size.x - 16);
            float height = Mathf.Min(420, _size.y - 68);
            float left = (_size.x - width) / 2;
            float top = 62 + (_size.y - 68 - height) / 2;
            float indexWidth = Mathf.Clamp(width * .29f, 190, 248);
            float cardWidth = width - indexWidth - 10;
            Set(_panel, left + indexWidth + 10, top, cardWidth, height);
            _bases.text = UiStrings.Get("guide.bases");
            _hybrids.text = UiStrings.Get("guide.hybrids");
            Set(_bases.rectTransform, left, top, indexWidth, 24);
            Set(_hybrids.rectTransform, left, top + height / 2, indexWidth, 24);
            float w = (indexWidth - 5) / 2;
            float h = (height / 2 - 32) / 2;
            for (int i = 0; i < _schools.Length; i++)
            {
                var id = _catalog.Schools[i];
                int local = i < _catalog.BaseCount ? i : i - _catalog.BaseCount;
                float groupTop = top + (i < _catalog.BaseCount ? 0 : height / 2);
                var tile = _schools[i];
                tile.Show(left + local % 2 * (w + 5), groupTop + 25 + local / 2 * (h + 4), w, h, School(id), id == _selection);
                TowerEvolutionPanel.Draw(tile.Art[0], _art[(id, 1)], 3, 3, w - 6, h - 24);
                Set(tile.Caption.rectTransform, 0, h - 22, w, 20);
            }

            var tower = _catalog.Definition(_selection, _level);
            var recipe = _catalog.Recipes.FirstOrDefault(r => r.Result == _selection);
            bool hybrid = recipe.Result == _selection;
            TowerEvolutionPanel.Draw(_portrait, _art[(_selection, _level)], 12, 10, 96, 93);
            _school.text = TowerDisplay.Name(_selection);
            _school.color = TowerDisplay.ElementTint(_selection);
            _cost.text = hybrid ? UiStrings.Get("guide.convert") :
                UiStrings.Format(_level == 1 ? "guide.build" : "guide.upgrade", tower.Price);
            _name.text = TowerDisplay.ArchetypeName(_selection);
            Set(_school.rectTransform, 114, 7, 124, 18);
            Set(_cost.rectTransform, 238, 7, cardWidth - 253, 18);
            Set(_name.rectTransform, 113, 20, cardWidth - 127, 34);
            float step = (cardWidth - 123) / _levels.Length;
            for (int i = 0; i < _levels.Length; i++)
                _levels[i].Show(113 + step * i, 54, step - 5, 60, UiStrings.Format("guide.level", i + 1), _level == i + 1);

            _stats.text = UiStrings.Format("guide.stats", tower.Damage, tower.Range, tower.FireRate);
            _effect.text = _catalog.Effect(tower);
            Set(_stats.rectTransform, 10, 115, cardWidth - 20, 20);
            Set(_effect.rectTransform, 13, 135, cardWidth - 26, 37);
            Set(_formula.rectTransform, 10, 172, cardWidth - 20, 21);
            foreach (var link in _links) link.Hide();
            if (hybrid)
            {
                _formula.text = School(recipe.Left) + " + " + School(recipe.Right) + " → " + School(recipe.Result);
                float half = (cardWidth - 24) / 2;
                Ingredient(_links[0], recipe.Left, 15, half - 6);
                Ingredient(_links[1], recipe.Right, 15 + half, half - 6);
            }
            else
            {
                _formula.text = UiStrings.Get("guide.recipes");
                var recipes = _catalog.Recipes.Where(r => r.TryPartner(_selection, out _)).ToArray();
                float span = Mathf.Min((cardWidth - 24) / recipes.Length, 185);
                for (int i = 0; i < recipes.Length; i++)
                    Result(_links[i], recipes[i], (cardWidth - span * recipes.Length) / 2 + span * i + 3, span - 6);
            }

            _description.text = _catalog.Details(_selection);
            Set(_description.rectTransform, 0, 0, cardWidth - 41, 0);
            float textHeight = _description.preferredHeight;
            float line = Mathf.Max(1, textHeight / Mathf.Max(1, _description.cachedTextGeneratorForLayout.lineCount));
            float visible = Mathf.Floor((height - 273) / line) * line;
            Set(_scroll.viewport, 17, 262, cardWidth - 41, visible);
            Set((RectTransform)_scroll.verticalScrollbar.transform, cardWidth - 17, 263, 3, visible - 2);
            _description.rectTransform.sizeDelta = new Vector2(cardWidth - 41, textHeight + 3);
            _scroll.StopMovement();
            _scroll.verticalNormalizedPosition = 1;
        }

        private void Ingredient(TileButton link, TowerDefinitionId id, float x, float width)
        {
            link.Target = id;
            link.Show(x, 195, width, 61, School(id), false);
            TowerEvolutionPanel.Draw(link.Art[0], _art[(id, _level)], 4, 5, 52, 51);
            Set(link.Caption.rectTransform, 54, 7, width - 58, 22);
            link.Detail.text = UiStrings.Format("guide.extra", _catalog.Surcharge(id, _selection, _level));
            Set(link.Detail.rectTransform, 54, 29, width - 58, 23);
        }

        private void Result(TileButton link, TowerRecipe recipe, float x, float width)
        {
            link.Target = recipe.Result;
            link.Show(x, 195, width, 61, School(recipe.Result) + "  ›", false);
            float center = width / 2;
            TowerEvolutionPanel.Draw(link.Art[0], _art[(recipe.Left, _level)], center - 56, 6, 25, 30);
            TowerEvolutionPanel.Draw(link.Art[1], _art[(recipe.Right, _level)], center - 16, 6, 25, 30);
            TowerEvolutionPanel.Draw(link.Art[2], _art[(recipe.Result, _level)], center + 25, 3, 32, 36);
            link.Detail.text = "+";
            Set(link.Detail.rectTransform, center - 31, 5, 15, 32);
            link.EqualsMark.gameObject.SetActive(true);
            Set(link.EqualsMark.rectTransform, center + 9, 5, 16, 32);
            Set(link.Caption.rectTransform, 0, 37, width, 21);
        }

        private static string School(TowerDefinitionId id)
        {
            var name = TowerDisplay.Name(id);
            return name.Substring(0, 1) + name.Substring(1).ToLower(UiStrings.Culture);
        }

        private sealed class TileButton
        {
            private readonly EvolutionButton _button;
            private readonly EvolutionFrame _frame;
            public readonly Text Caption, Detail, EqualsMark;
            public readonly Image[][] Art;
            public TowerDefinitionId Target;

            public TileButton(string name, Transform parent, UnityEngine.Events.UnityAction click, int images)
            {
                var rect = Rect(name, parent);
                _frame = rect.gameObject.AddComponent<EvolutionFrame>();
                _button = rect.gameObject.AddComponent<EvolutionButton>();
                _button.targetGraphic = _frame;
                var colors = _button.colors;
                colors.pressedColor = new Color(.57f, .52f, .46f);
                colors.fadeDuration = .04f;
                _button.colors = colors;
                _button.onClick.AddListener(click);
                Art = new Image[images][];
                for (int i = 0; i < images; i++) Art[i] = TowerEvolutionPanel.Layers(rect);
                Caption = Label("Caption", rect, images == 1 ? 14 : 15, Paper);
                if (images < 3) return;
                Detail = Label("Extra", rect, 15, Gold);
                EqualsMark = Label("Equals", rect, 16, Gold);
                EqualsMark.text = "=";
            }

            public void Hide()
            {
                _button.gameObject.SetActive(false);
                EqualsMark.gameObject.SetActive(false);
                foreach (var layers in Art)
                    foreach (var layer in layers) layer.enabled = false;
            }

            public void Show(float x, float y, float width, float height, string caption, bool selected)
            {
                _button.gameObject.SetActive(true);
                Set(_frame.rectTransform, x, y, width, height);
                _frame.DoubleBorder = selected;
                _frame.color = selected ? Selected : Tile;
                Caption.text = caption;
                Caption.fontStyle = selected ? FontStyle.Bold : FontStyle.Normal;
                Caption.color = selected ? Gold : Paper;
            }
        }

        private static RectTransform Rect(string name, Transform parent)
        {
            var rect = new GameObject(name, typeof(RectTransform)).GetComponent<RectTransform>();
            rect.SetParent(parent, false);
            return rect;
        }

        private static void Set(RectTransform rect, float x, float y, float w, float h)
        {
            rect.anchorMin = rect.anchorMax = rect.pivot = Vector2.up;
            rect.anchoredPosition = new Vector2(x, -y);
            rect.sizeDelta = new Vector2(w, h);
        }

        private static Text Label(string name, Transform parent, int size, Color color, Font display = null)
        {
            var text = Rect(name, parent).gameObject.AddComponent<Text>();
            text.font = display ?? Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            text.fontSize = size;
            text.color = color;
            text.alignment = TextAnchor.MiddleCenter;
            text.raycastTarget = false;
            return text;
        }
    }
}
