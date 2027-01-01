using System;
using System.Collections.Generic;
using ColossalFramework.UI;
using CustomizeItRevisited.Core;
using UnityEngine;

namespace CustomizeItRevisited
{
    internal sealed class ManageWindow : UIPanel
    {
        private const float RowHeight = 44f;

        private sealed class RowWidget
        {
            public UIPanel Panel;
            public UICheckBox Check;
            public UILabel Title;
            public UILabel Category;
            public UILabel Status;
            public string BoundName;
            public string BoundTitle;
        }

        private CityUi _ui;
        private UIView _view;
        private readonly UiBindings _bind = new UiBindings();
        private readonly BuildingSelection _selection = new BuildingSelection();
        private readonly List<BuildingRow> _buildings = new List<BuildingRow>();
        private readonly List<string> _categoryOptions = new List<string>();
        private readonly List<RowWidget> _rows = new List<RowWidget>();
        private BuildingListResult _result;
        private string _categoryFilter = BuildingList.AllCategories;
        private bool _changedOnly;
        private string _currentName = string.Empty;
        private string _statusFull = string.Empty;
        private bool _binding;
        private bool _disposed;
        private bool _statusShown;
        private float _width;
        private float _height;
        private float _scroll;
        private int _multiplyCategoryIndex;
        private int _factorIndex;

        private UIPanel _header;
        private UIDragHandle _drag;
        private UILabel _title;
        private UIButton _close;
        private UiSelect _categorySelect;
        private UICheckBox _changedCheck;
        private UILabel _statusLabel;
        private UIPanel _viewport;
        private UILabel _empty;
        private UIPanel _footer;
        private UILabel _selectedLabel;
        private UiSelect _multiplyCategory;
        private UiSelect _factor;
        private UIButton _apply;

        public bool IsOpen { get { return isVisible; } }

        public void Initialize(CityUi ui, UIView view)
        {
            _ui = ui;
            _view = view;
            name = "CustomizeItRevisitedManage";
            isInteractive = true;
            canFocus = true;
            autoLayout = false;
            clipChildren = false;
            backgroundSprite = "MenuPanel";
            color = UiStyle.Panel;
            isVisible = false;
            BuildWidgets();
        }

        private void BuildWidgets()
        {
            _header = AddUIComponent<UIPanel>();
            _header.name = "Header";
            _header.isInteractive = false;
            _header.canFocus = false;
            _header.autoLayout = false;
            _header.clipChildren = false;
            _header.backgroundSprite = "MenuPanel";
            _header.color = UiStyle.Header;

            _drag = _header.AddUIComponent<UIDragHandle>();
            _drag.name = "Drag";
            _drag.target = this;
            _drag.constrainToScreen = true;

            _title = UiWidgets.Label(_header, "Title", "Manage buildings", 0.95f, UiStyle.Text,
                UIHorizontalAlignment.Left);

            _close = UiWidgets.Button(_header, "Close", "Close", false, 46f, 30f);
            _close.tooltip = "Close";
            _bind.Click(_close, "close manage", delegate(UIComponent c, UIMouseEventParameter p)
            {
                p.Use();
                _ui.CloseManage();
            });

            var filterOptions = new List<string>();
            filterOptions.Add(BuildingList.AllCategories);
            _categoryFilter = BuildingList.AllCategories;
            _categorySelect = UiSelect.Create(_ui, this, "CategoryFilter", 12f, 50f, 160f, 28f, filterOptions, 0,
                delegate(int index)
                {
                    if (_disposed)
                        return;
                    if (index >= 0 && index < _categoryOptions.Count)
                        _categoryFilter = _categoryOptions[index];
                    _scroll = 0f;
                    Rebuild(false);
                });
            _categorySelect.tooltip = "Category";
            _categorySelect.Resize(160f, 28f);

            _changedCheck = UiWidgets.CheckBox(_view, this, "ChangedOnly", "Changed only");
            _changedCheck.relativePosition = new Vector3(184f, 52f, 0f);
            _changedCheck.width = 124f;
            _changedCheck.height = 24f;
            _bind.Check(_changedCheck, "changed only", delegate(UIComponent c, bool value)
            {
                if (_binding || _disposed)
                    return;
                _changedOnly = value;
                _scroll = 0f;
                Rebuild(false);
            });

            _statusLabel = UiWidgets.Label(this, "Status", string.Empty, 0.75f, UiStyle.Warning,
                UIHorizontalAlignment.Left);
            _statusLabel.isInteractive = true;
            _statusLabel.canFocus = false;
            _statusLabel.isVisible = false;

            _viewport = AddUIComponent<UIPanel>();
            _viewport.name = "Viewport";
            _viewport.isInteractive = true;
            _viewport.canFocus = false;
            _viewport.autoLayout = false;
            _viewport.clipChildren = true;
            _viewport.backgroundSprite = string.Empty;
            _bind.Wheel(_viewport, "manage scroll", delegate(UIComponent c, UIMouseEventParameter p)
            {
                if (_result == null || _viewport == null)
                    return;
                float delta = p.wheelDelta;
                if (delta != 0f)
                {
                    float content = _result.Rows.Count * RowHeight;
                    float next = VirtualList.ClampScroll(_scroll - delta * 48f, content, _viewport.height);
                    if (next != _scroll)
                    {
                        _scroll = next;
                        Rebind();
                    }
                }
                p.Use();
            });

            _empty = UiWidgets.Label(_viewport, "Empty", BuildingList.EmptyMessage, 0.8f, UiStyle.Muted,
                UIHorizontalAlignment.Center);
            _empty.isVisible = false;

            _footer = AddUIComponent<UIPanel>();
            _footer.name = "Footer";
            _footer.isInteractive = false;
            _footer.canFocus = false;
            _footer.autoLayout = false;
            _footer.clipChildren = false;
            _footer.backgroundSprite = "MenuPanel";
            _footer.color = UiStyle.Header;

            _selectedLabel = UiWidgets.Label(_footer, "Selected", "0 selected", 0.75f, UiStyle.Muted,
                UIHorizontalAlignment.Left);

            var categoryLabels = new List<string>();
            IList<ValueCategory> categories = ManageChoices.ValueCategories();
            foreach (ValueCategory category in categories)
                categoryLabels.Add(ValueText.CategoryTitle(category));
            _multiplyCategory = UiSelect.Create(_ui, _footer, "ValuesToChange", 96f, 9f, 116f, 28f, categoryLabels, 0,
                delegate(int index)
                {
                    if (_disposed)
                        return;
                    _multiplyCategoryIndex = index;
                });
            _multiplyCategory.tooltip = "Values to change";

            var factorLabels = new List<string>();
            IList<FactorChoice> factors = ManageChoices.Factors();
            foreach (FactorChoice factor in factors)
                factorLabels.Add(factor.Label);
            _factor = UiSelect.Create(_ui, _footer, "Amount", 218f, 9f, 88f, 28f, factorLabels, 0,
                delegate(int index)
                {
                    if (_disposed)
                        return;
                    _factorIndex = index;
                });
            _factor.tooltip = "Amount";

            _apply = UiWidgets.Button(_footer, "Apply", BuildingList.ApplyToSelected, true, 128f, 30f);
            _bind.Click(_apply, "apply multiply", delegate(UIComponent c, UIMouseEventParameter p)
            {
                p.Use();
                ApplyMultiply();
            });
        }

        public void ApplyLayout(WindowBounds bounds)
        {
            _width = bounds.Width;
            _height = bounds.Height;
            relativePosition = new Vector3(bounds.X, bounds.Y, 0f);
            width = bounds.Width;
            height = bounds.Height;
            LayoutChrome();
            FitStatus();
            LayoutPools();
            if (_result != null)
                Rebind();
        }

        private void LayoutChrome()
        {
            float w = _width;
            float h = _height;
            if (w <= 0f || h <= 0f)
                return;
            float closeW = 46f;
            float closeX = w - 12f - closeW;
            _header.relativePosition = Vector3.zero;
            _header.width = w;
            _header.height = 44f;
            _drag.relativePosition = Vector3.zero;
            _drag.width = Mathf.Max(20f, closeX - 6f);
            _drag.height = 44f;
            _title.relativePosition = new Vector3(12f, 2f, 0f);
            _title.width = Mathf.Max(60f, closeX - 18f);
            _title.height = 40f;
            _close.relativePosition = new Vector3(closeX, 7f, 0f);

            float catW = Mathf.Min(170f, Mathf.Max(96f, w * 0.36f));
            _categorySelect.relativePosition = new Vector3(12f, 50f, 0f);
            _categorySelect.Resize(catW, 28f);
            _changedCheck.relativePosition = new Vector3(12f + catW + 10f, 52f, 0f);
            _changedCheck.width = Mathf.Max(90f, w - (12f + catW + 10f) - 12f);
            _changedCheck.height = 24f;

            _statusLabel.relativePosition = new Vector3(12f, 84f, 0f);
            _statusLabel.width = w - 24f;
            _statusLabel.height = 18f;

            float viewportY = _statusShown ? 105f : 82f;
            float footerH = 46f;
            float vw = Mathf.Max(60f, w - 24f);
            _viewport.relativePosition = new Vector3(12f, viewportY, 0f);
            _viewport.width = vw;
            _viewport.height = Mathf.Max(36f, h - viewportY - footerH - 6f);
            _empty.relativePosition = new Vector3(8f, 18f, 0f);
            _empty.width = Mathf.Max(20f, vw - 16f);
            _empty.height = 44f;

            _footer.relativePosition = new Vector3(0f, h - footerH, 0f);
            _footer.width = w;
            _footer.height = footerH;
            float margin = w < 460f ? 8f : 12f;
            float applyW = w < 460f ? 112f : 128f;
            float factorW = w < 460f ? 78f : 88f;
            float categoryW = w < 460f ? 96f : 116f;
            float applyX = w - margin - applyW;
            float factorX = applyX - 6f - factorW;
            float categoryX = factorX - 6f - categoryW;
            float selectedW = Mathf.Max(36f, categoryX - margin - 4f);
            _selectedLabel.relativePosition = new Vector3(margin, 9f, 0f);
            _selectedLabel.width = selectedW;
            _selectedLabel.height = 28f;
            _selectedLabel.textScale = w < 460f ? 0.68f : 0.75f;
            _multiplyCategory.relativePosition = new Vector3(categoryX, 9f, 0f);
            _multiplyCategory.Resize(categoryW, 28f);
            _factor.relativePosition = new Vector3(factorX, 9f, 0f);
            _factor.Resize(factorW, 28f);
            _apply.relativePosition = new Vector3(applyX, 8f, 0f);
            _apply.width = applyW;
            _apply.height = 30f;
            FitStatus();
        }

        private static int MaxChars(float width, float scale)
        {
            float charWidth = Mathf.Max(4f, 10f * scale);
            int count = (int)Mathf.Floor(width / charWidth);
            return count < 1 ? 1 : count;
        }

        private static bool FitLabel(UILabel label, string text, float width)
        {
            if (label == null)
                return false;
            string full = text ?? string.Empty;
            string shown = TextFit.Shorten(full, MaxChars(width, label.textScale));
            if (label.text != shown)
                label.text = shown;
            bool shortened = !string.Equals(shown, full, StringComparison.Ordinal);
            label.tooltip = shortened ? full : string.Empty;
            return shortened;
        }

        private void FitStatus()
        {
            if (_statusLabel != null)
                FitLabel(_statusLabel, _statusFull, _statusLabel.width);
        }

        private void LayoutPools()
        {
            if (_viewport == null)
                return;
            float vw = _viewport.width;
            foreach (RowWidget row in _rows)
            {
                if (row != null)
                    LayoutRowWidget(row, vw);
            }
        }

        private void LayoutRowWidget(RowWidget row, float vw)
        {
            if (row == null || row.Panel == null)
                return;
            float checkX = 8f;
            float textX = 34f;
            float statusW = Mathf.Min(104f, Mathf.Max(60f, vw * 0.24f));
            float statusX = vw - statusW - 8f;
            float textW = Mathf.Max(40f, statusX - textX - 6f);
            row.Panel.width = vw;
            row.Panel.height = RowHeight;
            row.Check.relativePosition = new Vector3(checkX, 10f, 0f);
            row.Check.width = 20f;
            row.Check.height = 24f;
            row.Title.relativePosition = new Vector3(textX, 2f, 0f);
            row.Title.width = textW;
            row.Title.height = 22f;
            row.Category.relativePosition = new Vector3(textX, 22f, 0f);
            row.Category.width = textW;
            row.Category.height = 18f;
            row.Status.relativePosition = new Vector3(statusX, 0f, 0f);
            row.Status.width = statusW;
            row.Status.height = RowHeight;
        }

        public void LoadBuildings()
        {
            _buildings.Clear();
            if (!_disposed)
            {
                IList<EditableBuildingInfo> infos = GameApi.ListEditableBuildings();
                if (infos != null)
                {
                    foreach (EditableBuildingInfo info in infos)
                    {
                        if (info == null)
                            continue;
                        _buildings.Add(new BuildingRow(info.Name, info.Title, info.Category, info.ChangedFieldCount));
                    }
                }
            }
            PruneSelection();
            Rebuild(true);
        }

        private void PruneSelection()
        {
            IList<string> names = _selection.Names();
            if (names.Count == 0)
                return;
            for (int i = 0; i < names.Count; i++)
            {
                string name = names[i];
                bool exists = false;
                for (int j = 0; j < _buildings.Count; j++)
                {
                    if (string.Equals(_buildings[j].Name, name, StringComparison.Ordinal))
                    {
                        exists = true;
                        break;
                    }
                }
                if (!exists)
                    _selection.Set(name, false);
            }
        }

        public void RefreshFromGame()
        {
            if (_disposed)
                return;
            LoadBuildings();
        }

        public void SetCurrentBuilding(string name)
        {
            _currentName = name ?? string.Empty;
            if (_disposed || _result == null)
                return;
            Rebuild(true);
        }

        private void UpdateCategoryOptions(IList<string> options)
        {
            bool same = options != null && options.Count == _categoryOptions.Count;
            if (same)
            {
                for (int i = 0; i < options.Count; i++)
                {
                    if (!string.Equals(options[i], _categoryOptions[i], StringComparison.Ordinal))
                    {
                        same = false;
                        break;
                    }
                }
            }
            int selected = 0;
            if (options != null)
            {
                for (int i = 0; i < options.Count; i++)
                {
                    if (string.Equals(options[i], _categoryFilter, StringComparison.Ordinal))
                    {
                        selected = i;
                        break;
                    }
                    if (i == options.Count - 1)
                    {
                        _categoryFilter = BuildingList.AllCategories;
                        selected = 0;
                    }
                }
            }
            if (!same)
            {
                _categoryOptions.Clear();
                if (options != null)
                    _categoryOptions.AddRange(options);
                if (_categorySelect != null)
                    _categorySelect.SetOptions(_categoryOptions, selected);
            }
            else if (_categorySelect != null)
            {
                _categorySelect.SetSelectedIndex(selected);
            }
        }

        private void Rebuild(bool keepScroll)
        {
            if (_disposed)
                return;
            CityStatus status = GameApi.GetCityStatus();
            _result = BuildingList.Build(_buildings, _categoryFilter, _changedOnly, _selection, _currentName, status);
            UpdateCategoryOptions(_result.CategoryOptions);

            string statusText = WindowMessages.Status(status);
            bool wasStatus = _statusShown;
            bool showStatus = !string.IsNullOrEmpty(statusText);
            _statusFull = statusText ?? string.Empty;
            if (_statusLabel != null)
                _statusLabel.isVisible = showStatus;
            _statusShown = showStatus;
            if (wasStatus != _statusShown)
                LayoutChrome();
            FitStatus();

            if (_selectedLabel != null)
                _selectedLabel.text = _result.SelectedCount + " selected";
            if (_apply != null)
                _apply.isEnabled = _result.CanApply;
            if (!keepScroll)
                _scroll = 0f;
            _scroll = VirtualList.ClampScroll(_scroll, _result.Rows.Count * RowHeight,
                _viewport == null ? 0f : _viewport.height);
            LayoutPools();
            Rebind();
        }

        private RowWidget CreateRowWidget()
        {
            RowWidget widget = new RowWidget();
            widget.Panel = _viewport.AddUIComponent<UIPanel>();
            widget.Panel.name = "BuildingRow";
            widget.Panel.isInteractive = true;
            widget.Panel.canFocus = false;
            widget.Panel.autoLayout = false;
            widget.Panel.clipChildren = false;
            widget.Panel.backgroundSprite = "MenuPanel";
            widget.Panel.color = UiStyle.Panel;
            widget.Panel.isVisible = false;
            widget.Panel.width = _viewport.width;
            widget.Panel.height = RowHeight;

            widget.Check = UiWidgets.CheckBox(_view, widget.Panel, "Select", null);
            widget.Title = UiWidgets.Label(widget.Panel, "Title", string.Empty, 0.82f, UiStyle.Text,
                UIHorizontalAlignment.Left);
            widget.Category = UiWidgets.Label(widget.Panel, "Category", string.Empty, 0.66f, UiStyle.Muted,
                UIHorizontalAlignment.Left);
            widget.Status = UiWidgets.Label(widget.Panel, "Status", string.Empty, 0.7f, UiStyle.Muted,
                UIHorizontalAlignment.Right);

            RowWidget captured = widget;
            _bind.Click(widget.Panel, "open building", delegate(UIComponent c, UIMouseEventParameter p)
            {
                if (_binding || _disposed || string.IsNullOrEmpty(captured.BoundName))
                    return;
                p.Use();
                _ui.OpenFromManage(captured.BoundName, captured.BoundTitle);
            });
            _bind.Check(widget.Check, "select building", delegate(UIComponent c, bool value)
            {
                if (_binding || _disposed || string.IsNullOrEmpty(captured.BoundName))
                    return;
                _selection.Set(captured.BoundName, value);
                Rebuild(true);
            });
            _rows.Add(widget);
            LayoutRowWidget(widget, _viewport.width);
            return widget;
        }

        private void Rebind()
        {
            if (_disposed || _result == null || _viewport == null)
                return;
            _binding = true;
            try
            {
                float vh = _viewport.height;
                _empty.text = _result.Rows.Count == 0 ? (_result.EmptyMessage ?? string.Empty) : string.Empty;
                _empty.isVisible = _result.Rows.Count == 0;
                for (int i = 0; i < _rows.Count; i++)
                {
                    if (_rows[i] != null && _rows[i].Panel != null)
                        _rows[i].Panel.isVisible = false;
                }
                ListRange range = VirtualList.Compute(_result.Rows.Count, RowHeight, vh, _scroll);
                _scroll = VirtualList.ClampScroll(_scroll, _result.Rows.Count * RowHeight, vh);
                float vw = _viewport.width;
                for (int i = 0; i < range.Count; i++)
                {
                    int index = range.FirstIndex + i;
                    if (index < 0 || index >= _result.Rows.Count)
                        continue;
                    if (i >= _rows.Count)
                        CreateRowWidget();
                    BindRow(_rows[i], _result.Rows[index], index, vw);
                }
            }
            finally
            {
                _binding = false;
            }
        }

        private void BindRow(RowWidget widget, BuildingListItemState item, int index, float vw)
        {
            LayoutRowWidget(widget, vw);
            widget.Panel.relativePosition = new Vector3(0f, index * RowHeight - _scroll, 0f);
            widget.Panel.color = item.Current ? UiStyle.RowCurrent : UiStyle.Panel;

            widget.BoundName = item.Row.Name;
            widget.BoundTitle = item.Row.Title;

            widget.Check.name = item.CheckboxLabel;
            widget.Check.tooltip = item.CheckboxLabel;
            widget.Check.isChecked = item.Selected;

            bool titleShort = FitLabel(widget.Title, item.Row.Title, widget.Title.width);
            bool categoryShort = FitLabel(widget.Category, item.Row.CategoryLabel, widget.Category.width);
            FitLabel(widget.Status, item.StatusText, widget.Status.width);
            string titleFull = item.Row.Title ?? string.Empty;
            string categoryFull = item.Row.CategoryLabel ?? string.Empty;
            if (titleShort && categoryShort)
                widget.Panel.tooltip = titleFull + " - " + categoryFull;
            else if (titleShort)
                widget.Panel.tooltip = titleFull;
            else if (categoryShort)
                widget.Panel.tooltip = categoryFull;
            else
                widget.Panel.tooltip = string.Empty;
            widget.Title.textColor = UiStyle.Text;
            widget.Status.textColor = item.Changed ? UiStyle.Edited : UiStyle.Muted;
            widget.Panel.isVisible = true;
        }

        public void ShowWindow()
        {
            if (_disposed)
                return;
            if (ListLoadRules.ShouldLoadBuildings(false, true))
                RefreshFromGame();
            isVisible = true;
            BringToFront();
        }

        public void Close()
        {
            if (_disposed)
                return;
            HidePopups();
            isVisible = false;
        }

        public void HidePopups()
        {
            if (_categorySelect != null)
                _categorySelect.HidePopup();
            if (_multiplyCategory != null)
                _multiplyCategory.HidePopup();
            if (_factor != null)
                _factor.HidePopup();
        }

        public void DetachEvents()
        {
            _disposed = true;
            _bind.DetachAll();
            if (_categorySelect != null)
                _categorySelect.DetachEvents();
            if (_multiplyCategory != null)
                _multiplyCategory.DetachEvents();
            if (_factor != null)
                _factor.DetachEvents();
        }

        private void ApplyMultiply()
        {
            if (_disposed || _result == null || !_result.CanApply)
                return;
            IList<string> names = _selection.Names();
            if (names.Count == 0)
                return;
            IList<ValueCategory> categories = ManageChoices.ValueCategories();
            IList<FactorChoice> factors = ManageChoices.Factors();
            if (_multiplyCategoryIndex < 0 || _multiplyCategoryIndex >= categories.Count)
                _multiplyCategoryIndex = 0;
            if (_factorIndex < 0 || _factorIndex >= factors.Count)
                _factorIndex = 0;
            ValueCategory category = categories[_multiplyCategoryIndex];
            FactorChoice factor = factors[_factorIndex];
            GameApi.MultiplyValues(names, category, factor.FactorText, delegate(MultiplyResult result)
            {
                UiWidgets.Run("multiply result", delegate
                {
                    if (_disposed)
                        return;
                    if (result != null)
                    {
                        if (result.Outcome == MultiplyOutcome.Applied && _ui != null)
                            _ui.Toast(WindowMessages.Multiplied(result.BuildingsChanged));
                        else if (result.Outcome == MultiplyOutcome.NoCity && _ui != null)
                            _ui.Toast(WindowMessages.Status(GameApi.GetCityStatus()));
                    }
                    if (_ui != null)
                        _ui.RefreshAll();
                });
            });
        }
    }
}
