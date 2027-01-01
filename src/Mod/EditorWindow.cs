using System;
using System.Collections.Generic;
using ColossalFramework.UI;
using CustomizeItRevisited.Core;
using UnityEngine;

namespace CustomizeItRevisited
{
    internal sealed class EditorWindow : UIPanel
    {
        private sealed class RowWidget
        {
            public UIPanel Panel;
            public UILabel Label;
            public UILabel Hint;
            public UILabel Original;
            public UITextField Field;
            public UIButton Reset;
            public string BoundBuilding;
            public string BoundField;
            public ValueRowState State;
            public bool Dirty;
        }

        private CityUi _ui;
        private UIView _view;
        private readonly UiBindings _bind = new UiBindings();
        private string _buildingName;
        private string _buildingTitle;
        private string _query = string.Empty;
        private bool _binding;
        private bool _statusShown;
        private bool _disposed;
        private float _width;
        private float _height;
        private float _scroll;
        private ValueList _list;
        private WindowActions _actions;
        private readonly List<ValueSnapshot> _snapshots = new List<ValueSnapshot>();
        private readonly Dictionary<string, string> _drafts = new Dictionary<string, string>(StringComparer.Ordinal);
        private readonly Dictionary<string, string> _refusals = new Dictionary<string, string>(StringComparer.Ordinal);
        private readonly List<UILabel> _headers = new List<UILabel>();
        private readonly List<RowWidget> _rows = new List<RowWidget>();

        private UIPanel _header;
        private UIDragHandle _drag;
        private UILabel _title;
        private UILabel _subtitle;
        private UIButton _undo;
        private UIButton _close;
        private UITextField _search;
        private UILabel _placeholder;
        private UILabel _statusLabel;
        private UIPanel _columnHeader;
        private UILabel _columnValue;
        private UILabel _columnOriginal;
        private UILabel _columnCurrent;
        private UIPanel _viewport;
        private UILabel _empty;
        private UIPanel _footer;
        private UIButton _copy;
        private UIButton _paste;
        private UIButton _resetAll;

        public bool IsOpen { get { return isVisible; } }
        public string BuildingName { get { return _buildingName; } }

        public void Initialize(CityUi ui, UIView view)
        {
            _ui = ui;
            _view = view;
            name = "CustomizeItRevisitedEditor";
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

            _title = UiWidgets.Label(_header, "Title", string.Empty, 0.95f, UiStyle.Text, UIHorizontalAlignment.Left);
            _subtitle = UiWidgets.Label(_header, "Subtitle", string.Empty, 0.72f, UiStyle.Muted, UIHorizontalAlignment.Left);

            _undo = UiWidgets.Button(_header, "Undo", "Undo", false, 58f, 30f);
            _undo.tooltip = "Undo";
            _bind.Click(_undo, "undo", delegate(UIComponent c, UIMouseEventParameter p)
            {
                p.Use();
                DoUndo();
            });

            _close = UiWidgets.Button(_header, "Close", "Close", false, 46f, 30f);
            _close.tooltip = "Close";
            _bind.Click(_close, "close editor", delegate(UIComponent c, UIMouseEventParameter p)
            {
                p.Use();
                _ui.CloseEditor();
            });

            _search = UiWidgets.TextField(_view, this, "Search", false);
            _search.maxLength = 80;
            _bind.Text(_search, "search", delegate(UIComponent c, string value)
            {
                if (_binding)
                    return;
                _query = value ?? string.Empty;
                if (_placeholder != null)
                    _placeholder.isVisible = _query.Length == 0;
                _scroll = 0f;
                ReloadList();
            });

            _placeholder = UiWidgets.Label(this, "SearchPlaceholder", "Search values", 0.8f, UiStyle.Muted,
                UIHorizontalAlignment.Left);

            _statusLabel = UiWidgets.Label(this, "Status", string.Empty, 0.75f, UiStyle.Warning,
                UIHorizontalAlignment.Left);
            _statusLabel.isVisible = false;

            _columnHeader = AddUIComponent<UIPanel>();
            _columnHeader.name = "Columns";
            _columnHeader.isInteractive = false;
            _columnHeader.canFocus = false;
            _columnHeader.autoLayout = false;
            _columnHeader.clipChildren = false;

            _columnValue = UiWidgets.Label(_columnHeader, "Value", "Value", 0.7f, UiStyle.Muted, UIHorizontalAlignment.Left);
            _columnOriginal = UiWidgets.Label(_columnHeader, "Original", "Original", 0.7f, UiStyle.Muted,
                UIHorizontalAlignment.Right);
            _columnCurrent = UiWidgets.Label(_columnHeader, "Current", "Current", 0.7f, UiStyle.Muted,
                UIHorizontalAlignment.Right);

            _viewport = AddUIComponent<UIPanel>();
            _viewport.name = "Viewport";
            _viewport.isInteractive = true;
            _viewport.canFocus = false;
            _viewport.autoLayout = false;
            _viewport.clipChildren = true;
            _viewport.backgroundSprite = string.Empty;
            _bind.Wheel(_viewport, "editor scroll", delegate(UIComponent c, UIMouseEventParameter p)
            {
                if (_list == null || _viewport == null)
                    return;
                float delta = p.wheelDelta;
                if (delta != 0f)
                {
                    float next = VirtualList.ClampScroll(_scroll - delta * 48f, _list.TotalHeight, _viewport.height);
                    if (next != _scroll)
                    {
                        _scroll = next;
                        Rebind();
                    }
                }
                p.Use();
            });

            _empty = UiWidgets.Label(_viewport, "Empty", string.Empty, 0.8f, UiStyle.Muted, UIHorizontalAlignment.Center);
            _empty.isVisible = false;

            _footer = AddUIComponent<UIPanel>();
            _footer.name = "Footer";
            _footer.isInteractive = false;
            _footer.canFocus = false;
            _footer.autoLayout = false;
            _footer.clipChildren = false;
            _footer.backgroundSprite = "MenuPanel";
            _footer.color = UiStyle.Header;

            _copy = UiWidgets.Button(_footer, "Copy", "Copy values", false, 92f, 30f);
            _bind.Click(_copy, "copy", delegate(UIComponent c, UIMouseEventParameter p)
            {
                p.Use();
                DoCopy();
            });

            _paste = UiWidgets.Button(_footer, "Paste", "Paste values", false, 100f, 30f);
            _bind.Click(_paste, "paste", delegate(UIComponent c, UIMouseEventParameter p)
            {
                p.Use();
                DoPaste();
            });

            _resetAll = UiWidgets.Button(_footer, "ResetAll", "Reset all", false, 88f, 30f);
            _bind.Click(_resetAll, "reset all", delegate(UIComponent c, UIMouseEventParameter p)
            {
                p.Use();
                DoResetAll();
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
            LayoutPools();
            if (_list != null)
                Rebind();
        }

        private void LayoutChrome()
        {
            float w = _width;
            float h = _height;
            if (w <= 0f || h <= 0f)
                return;

            float closeW = 46f;
            float undoW = 58f;
            float closeX = w - 12f - closeW;
            float undoX = closeX - 6f - undoW;
            float titleW = Mathf.Max(60f, undoX - 12f - 6f);

            _header.relativePosition = Vector3.zero;
            _header.width = w;
            _header.height = 46f;
            _drag.relativePosition = Vector3.zero;
            _drag.width = Mathf.Max(20f, closeX - 6f);
            _drag.height = 46f;
            _title.relativePosition = new Vector3(12f, 3f, 0f);
            _title.width = titleW;
            _title.height = 24f;
            _subtitle.relativePosition = new Vector3(12f, 25f, 0f);
            _subtitle.width = titleW;
            _subtitle.height = 18f;
            _undo.relativePosition = new Vector3(undoX, 8f, 0f);
            _close.relativePosition = new Vector3(closeX, 8f, 0f);

            _search.relativePosition = new Vector3(12f, 52f, 0f);
            _search.width = w - 24f;
            _search.height = 30f;
            _placeholder.relativePosition = new Vector3(18f, 52f, 0f);
            _placeholder.width = Mathf.Max(20f, w - 42f);
            _placeholder.height = 30f;

            _statusLabel.relativePosition = new Vector3(12f, 84f, 0f);
            _statusLabel.width = w - 24f;
            _statusLabel.height = 18f;
            float colY = _statusShown ? 104f : 84f;
            float vw = Mathf.Max(60f, w - 24f);
            _columnHeader.relativePosition = new Vector3(12f, colY, 0f);
            _columnHeader.width = vw;
            _columnHeader.height = 18f;

            float labelW, origW, curW, resetW, gap;
            ColumnWidths(vw, out labelW, out origW, out curW, out resetW, out gap);
            _columnValue.relativePosition = new Vector3(6f, 0f, 0f);
            _columnValue.width = labelW;
            _columnValue.height = 18f;
            _columnOriginal.relativePosition = new Vector3(6f + labelW + gap, 0f, 0f);
            _columnOriginal.width = origW;
            _columnOriginal.height = 18f;
            _columnCurrent.relativePosition = new Vector3(6f + labelW + gap + origW + gap, 0f, 0f);
            _columnCurrent.width = curW;
            _columnCurrent.height = 18f;

            float viewportY = colY + 20f;
            float footerH = 46f;
            float viewportH = Mathf.Max(36f, h - viewportY - footerH - 6f);
            _viewport.relativePosition = new Vector3(12f, viewportY, 0f);
            _viewport.width = vw;
            _viewport.height = viewportH;
            _empty.relativePosition = new Vector3(8f, 18f, 0f);
            _empty.width = Mathf.Max(20f, vw - 16f);
            _empty.height = 44f;

            _footer.relativePosition = new Vector3(0f, h - footerH, 0f);
            _footer.width = w;
            _footer.height = footerH;
            float copyW = Mathf.Min(92f, Mathf.Max(64f, (w - 40f) * 0.3f));
            float pasteW = Mathf.Min(100f, Mathf.Max(70f, (w - 40f) * 0.33f));
            float resetAllW = Mathf.Min(88f, Mathf.Max(64f, (w - 40f) * 0.28f));
            _copy.width = copyW;
            _copy.relativePosition = new Vector3(12f, 8f, 0f);
            _paste.width = pasteW;
            _paste.relativePosition = new Vector3(12f + copyW + 8f, 8f, 0f);
            _resetAll.width = resetAllW;
            _resetAll.relativePosition = new Vector3(w - 12f - resetAllW, 8f, 0f);
        }

        private void ColumnWidths(float vw, out float labelW, out float origW, out float curW, out float resetW,
            out float gap)
        {
            gap = 6f;
            origW = Mathf.Min(84f, Mathf.Max(48f, vw * 0.2f));
            curW = Mathf.Min(108f, Mathf.Max(58f, vw * 0.26f));
            resetW = 48f;
            labelW = Mathf.Max(70f, vw - 6f - origW - curW - resetW - gap * 3f - 6f);
            if (labelW < 70f)
                labelW = Mathf.Max(40f, vw - 6f - origW - curW - resetW - gap * 3f - 6f);
        }

        private void LayoutPools()
        {
            if (_viewport == null)
                return;
            float vw = _viewport.width;
            float labelW, origW, curW, resetW, gap;
            ColumnWidths(vw, out labelW, out origW, out curW, out resetW, out gap);
            float origX = 6f + labelW + gap;
            float curX = origX + origW + gap;
            float resetX = curX + curW + gap;
            foreach (UILabel header in _headers)
            {
                if (header == null)
                    continue;
                header.width = vw;
            }
            foreach (RowWidget row in _rows)
            {
                if (row == null)
                    continue;
                if (row.Panel != null)
                {
                    row.Panel.width = vw;
                    row.Panel.height = ValueWindow.RowHeight;
                }
                if (row.Label != null)
                {
                    row.Label.relativePosition = new Vector3(6f, 0f, 0f);
                    row.Label.width = labelW;
                    row.Label.height = 20f;
                }
                if (row.Hint != null)
                {
                    row.Hint.relativePosition = new Vector3(6f, 20f, 0f);
                    row.Hint.width = labelW;
                    row.Hint.height = 18f;
                }
                if (row.Original != null)
                {
                    row.Original.relativePosition = new Vector3(origX, 0f, 0f);
                    row.Original.width = origW;
                    row.Original.height = ValueWindow.RowHeight;
                }
                if (row.Field != null)
                {
                    row.Field.relativePosition = new Vector3(curX, 8f, 0f);
                    row.Field.width = curW;
                    row.Field.height = 28f;
                }
                if (row.Reset != null)
                {
                    row.Reset.relativePosition = new Vector3(resetX, 10f, 0f);
                    row.Reset.width = resetW;
                    row.Reset.height = 24f;
                }
            }
        }

        public void OpenBuilding(string name, string title)
        {
            if (_disposed || string.IsNullOrEmpty(name))
                return;
            if (!string.IsNullOrEmpty(_buildingName) &&
                !string.Equals(_buildingName, name, StringComparison.Ordinal))
                FlushPending();
            _buildingName = name;
            _buildingTitle = title ?? name;
            _drafts.Clear();
            _refusals.Clear();
            _scroll = 0f;
            _query = string.Empty;
            _binding = true;
            try
            {
                if (_search != null)
                    _search.text = string.Empty;
            }
            finally
            {
                _binding = false;
            }
            if (_placeholder != null)
                _placeholder.isVisible = true;
            if (_title != null)
                _title.text = _buildingTitle;
            LoadSnapshots();
            ReloadList();
            isVisible = true;
            BringToFront();
        }

        public void ShowWindow()
        {
            if (_disposed)
                return;
            isVisible = true;
            BringToFront();
        }

        public void Close()
        {
            if (_disposed)
                return;
            FlushPending();
            isVisible = false;
        }

        public void DetachEvents()
        {
            _disposed = true;
            _bind.DetachAll();
        }

        private void LoadSnapshots()
        {
            _snapshots.Clear();
            if (string.IsNullOrEmpty(_buildingName))
                return;
            IList<BuildingValueInfo> values = GameApi.ReadValues(_buildingName);
            if (values == null)
                return;
            foreach (BuildingValueInfo value in values)
            {
                if (value == null)
                    continue;
                _snapshots.Add(new ValueSnapshot(value.Field, value.Original, value.Current, value.Changed));
            }
        }

        public void RefreshFromGame(bool clearDrafts)
        {
            if (_disposed)
                return;
            if (string.IsNullOrEmpty(_buildingName))
            {
                UpdateActions();
                return;
            }
            if (clearDrafts)
            {
                _drafts.Clear();
                _refusals.Clear();
            }
            LoadSnapshots();
            ReloadList();
        }

        private void ReloadList()
        {
            if (_disposed)
                return;
            _list = ValueWindow.Build(_snapshots, _query);
            bool wasStatus = _statusShown;
            UpdateActions();
            if (wasStatus != _statusShown)
                LayoutChrome();
            LayoutPools();
            Rebind();
        }

        public void UpdateActions()
        {
            if (_disposed)
                return;
            CityStatus status = GameApi.GetCityStatus();
            int changed = _list == null ? 0 : _list.ChangedCount;
            _actions = WindowRules.Compute(status, changed, GameApi.CanUndo(), _ui == null ? 0 : _ui.ClipboardCount);
            string statusText = WindowMessages.Status(status);
            bool showStatus = !string.IsNullOrEmpty(statusText);
            if (_statusLabel != null)
            {
                if (_statusLabel.text != (statusText ?? string.Empty))
                    _statusLabel.text = statusText ?? string.Empty;
                if (_statusLabel.isVisible != showStatus)
                    _statusLabel.isVisible = showStatus;
            }
            _statusShown = showStatus;
            if (_undo != null)
                _undo.isEnabled = _actions.CanUndo;
            if (_resetAll != null)
                _resetAll.isEnabled = _actions.CanResetAll;
            if (_copy != null)
                _copy.isEnabled = _actions.CanCopy;
            if (_paste != null)
                _paste.isEnabled = _actions.CanPaste;
            if (_subtitle != null && _list != null && _subtitle.text != _list.Subtitle)
                _subtitle.text = _list.Subtitle;
        }

        private UILabel CreateHeaderWidget()
        {
            UILabel label = UiWidgets.Label(_viewport, "Group", string.Empty, 0.82f, UiStyle.Blue,
                UIHorizontalAlignment.Left);
            _headers.Add(label);
            return label;
        }

        private RowWidget CreateRowWidget()
        {
            RowWidget widget = new RowWidget();
            widget.Panel = _viewport.AddUIComponent<UIPanel>();
            widget.Panel.name = "Row";
            widget.Panel.isInteractive = false;
            widget.Panel.canFocus = false;
            widget.Panel.autoLayout = false;
            widget.Panel.clipChildren = false;
            widget.Panel.backgroundSprite = "MenuPanel";
            widget.Panel.color = UiStyle.Panel;

            widget.Label = UiWidgets.Label(widget.Panel, "Label", string.Empty, 0.82f, UiStyle.Text,
                UIHorizontalAlignment.Left);
            widget.Hint = UiWidgets.Label(widget.Panel, "Hint", string.Empty, 0.68f, UiStyle.Muted,
                UIHorizontalAlignment.Left);
            widget.Original = UiWidgets.Label(widget.Panel, "Original", string.Empty, 0.8f, UiStyle.Muted,
                UIHorizontalAlignment.Right);
            widget.Field = UiWidgets.TextField(_view, widget.Panel, "Field", true);
            widget.Reset = UiWidgets.Button(widget.Panel, "Reset", "Reset", false, 48f, 24f);
            widget.Reset.textScale = 0.7f;

            RowWidget captured = widget;
            _bind.Text(widget.Field, "value field", delegate(UIComponent c, string value)
            {
                if (_binding || _disposed)
                    return;
                OnRowText(captured, value);
            });
            _bind.Submit(widget.Field, "value submit", delegate(UIComponent c, string value)
            {
                if (_binding || _disposed)
                    return;
                OnRowSubmit(captured, value);
            });
            _bind.Click(widget.Reset, "reset value", delegate(UIComponent c, UIMouseEventParameter p)
            {
                p.Use();
                if (_binding || _disposed)
                    return;
                OnRowReset(captured);
            });
            _rows.Add(widget);
            return widget;
        }

        private void Rebind()
        {
            if (_disposed || _list == null || _viewport == null)
                return;
            _binding = true;
            try
            {
                float vh = _viewport.height;
                float total = _list.TotalHeight;
                _scroll = VirtualList.ClampScroll(_scroll, total, vh);
                _empty.text = _list.HasLines ? string.Empty : (_list.EmptyMessage ?? string.Empty);
                _empty.isVisible = !_list.HasLines;

                for (int i = 0; i < _headers.Count; i++)
                {
                    if (_headers[i] != null)
                        _headers[i].isVisible = false;
                }
                for (int i = 0; i < _rows.Count; i++)
                {
                    RowWidget row = _rows[i];
                    if (row != null && row.Panel != null)
                        row.Panel.isVisible = false;
                }
                if (!_list.HasLines)
                    return;

                int first = _list.FirstVisibleLine(_scroll, vh);
                int count = _list.VisibleLineCount(_scroll, vh);
                int headerIndex = 0;
                int rowIndex = 0;
                bool canEdit = _actions != null && _actions.CanEdit;
                for (int i = first; i < first + count && i < _list.Lines.Count; i++)
                {
                    ValueLine line = _list.Lines[i];
                    float y = line.Y - _scroll;
                    if (line.IsHeader)
                    {
                        if (headerIndex >= _headers.Count)
                            CreateHeaderWidget();
                        UILabel header = _headers[headerIndex++];
                        header.text = line.Header ?? string.Empty;
                        header.relativePosition = new Vector3(0f, y, 0f);
                        header.width = _viewport.width;
                        header.height = line.Height;
                        header.isVisible = true;
                    }
                    else
                    {
                        if (rowIndex >= _rows.Count)
                            CreateRowWidget();
                        BindRow(_rows[rowIndex++], line.Row, y, _viewport.width, canEdit);
                    }
                }
            }
            finally
            {
                _binding = false;
            }
        }

        private void BindRow(RowWidget widget, ValueRowState baseState, float y, float vw, bool canEdit)
        {
            string field = baseState.Field;
            string draft;
            string refusal;
            bool hasDraft = _drafts.TryGetValue(field, out draft);
            bool hasRefusal = _refusals.TryGetValue(field, out refusal);
            ValueRowState state = baseState;
            if (hasDraft || hasRefusal)
                state = baseState.WithDraft(hasDraft ? draft : baseState.CurrentText, hasRefusal ? refusal : null);

            widget.Panel.relativePosition = new Vector3(0f, y, 0f);
            widget.Panel.width = vw;
            widget.Panel.height = ValueWindow.RowHeight;
            widget.Panel.color = state.Invalid ? UiStyle.Header : (state.Changed ? UiStyle.RowCurrent : UiStyle.Panel);
            widget.Panel.isVisible = true;

            widget.BoundBuilding = _buildingName;
            widget.BoundField = field;
            widget.State = baseState;
            widget.Dirty = hasDraft && !hasRefusal && draft != null &&
                !string.Equals(draft, baseState.CurrentText, StringComparison.Ordinal);

            widget.Label.text = state.Label ?? string.Empty;
            widget.Label.textColor = state.Invalid ? UiStyle.Warning : (state.Changed ? UiStyle.Edited : UiStyle.Text);
            widget.Hint.text = state.Hint ?? string.Empty;
            widget.Hint.textColor = state.Invalid ? UiStyle.Warning : UiStyle.Muted;
            widget.Original.text = state.OriginalText ?? string.Empty;
            string currentText = state.CurrentText ?? string.Empty;
            if (widget.Field.text != currentText)
                widget.Field.text = currentText;
            widget.Field.isEnabled = canEdit;
            widget.Field.textColor = state.Invalid ? UiStyle.Warning : (state.Changed ? UiStyle.Edited : UiStyle.Text);
            widget.Field.disabledTextColor = state.Invalid ? UiStyle.Warning : UiStyle.Muted;
            widget.Reset.isVisible = state.ResetVisible;
            widget.Reset.isEnabled = canEdit && state.ResetVisible;
        }

        private RowWidget FindRowByField(UIComponent component)
        {
            if (component == null)
                return null;
            for (int i = 0; i < _rows.Count; i++)
            {
                RowWidget row = _rows[i];
                if (row != null && row.Field == component)
                    return row;
            }
            return null;
        }

        private bool HasPending(RowWidget row)
        {
            if (row == null || string.IsNullOrEmpty(row.BoundField))
                return false;
            return row.Dirty || _drafts.ContainsKey(row.BoundField) || _refusals.ContainsKey(row.BoundField);
        }

        public bool IsEditorField(UIComponent component)
        {
            return component != null && (component == _search || FindRowByField(component) != null);
        }

        // Returns true when the key was consumed without closing the window (text dropped).
        public bool HandleEscape(UIComponent active)
        {
            if (_disposed || !isVisible)
                return false;
            if (active == _search)
            {
                if (!string.IsNullOrEmpty(_search.text))
                {
                    _binding = true;
                    try
                    {
                        _search.text = string.Empty;
                    }
                    finally
                    {
                        _binding = false;
                    }
                    _query = string.Empty;
                    if (_placeholder != null)
                        _placeholder.isVisible = true;
                    _scroll = 0f;
                    ReloadList();
                    return true;
                }
                return false;
            }
            RowWidget row = FindRowByField(active);
            if (row != null && HasPending(row))
            {
                DropPending(row);
                return true;
            }
            return false;
        }

        private void DropPending(RowWidget row)
        {
            if (row == null)
                return;
            if (!string.IsNullOrEmpty(row.BoundField))
            {
                _drafts.Remove(row.BoundField);
                _refusals.Remove(row.BoundField);
            }
            row.Dirty = false;
            ReloadList();
        }

        private void OnRowText(RowWidget row, string value)
        {
            if (row == null || string.IsNullOrEmpty(row.BoundField))
                return;
            row.Dirty = true;
            _drafts[row.BoundField] = value ?? string.Empty;
            if (_refusals.Remove(row.BoundField) && row.Hint != null && row.State != null)
            {
                row.Hint.text = row.State.BaseHint ?? string.Empty;
                row.Hint.textColor = UiStyle.Muted;
            }
        }

        private void OnRowSubmit(RowWidget row, string value)
        {
            if (row == null || string.IsNullOrEmpty(row.BoundField))
                return;
            if (!row.Dirty)
                return;
            row.Dirty = false;
            _drafts[row.BoundField] = value ?? string.Empty;
            Commit(row.BoundBuilding, row.BoundField, value ?? string.Empty);
        }

        private void OnRowReset(RowWidget row)
        {
            if (row == null || string.IsNullOrEmpty(row.BoundField) || string.IsNullOrEmpty(row.BoundBuilding))
                return;
            string building = row.BoundBuilding;
            string field = row.BoundField;
            _drafts.Remove(field);
            _refusals.Remove(field);
            row.Dirty = false;
            GameApi.ResetValue(building, field, delegate(bool applied)
            {
                UiWidgets.Run("reset value result", delegate
                {
                    if (_disposed)
                        return;
                    if (string.Equals(_buildingName, building, StringComparison.Ordinal))
                        RefreshFromGame(false);
                });
            });
        }

        private void Commit(string building, string field, string text)
        {
            if (string.IsNullOrEmpty(building) || string.IsNullOrEmpty(field))
                return;
            GameApi.SetValue(building, field, text, delegate(SetResult result)
            {
                UiWidgets.Run("commit result", delegate
                {
                    HandleSetResult(building, field, text, result);
                });
            });
        }

        private void HandleSetResult(string building, string field, string text, SetResult result)
        {
            if (_disposed || result == null)
                return;
            string refusal = RefusalText.For(result);
            bool sameBuilding = string.Equals(_buildingName, building, StringComparison.Ordinal);
            bool showHere = sameBuilding && isVisible;
            if (result.Outcome == SetOutcome.Applied)
            {
                if (showHere)
                {
                    _drafts.Remove(field);
                    _refusals.Remove(field);
                    RefreshFromGame(false);
                }
                return;
            }
            if (result.Outcome == SetOutcome.Unchanged)
            {
                if (showHere)
                {
                    _drafts.Remove(field);
                    _refusals.Remove(field);
                    RefreshFromGame(false);
                }
                return;
            }
            if (!string.IsNullOrEmpty(refusal))
            {
                if (showHere)
                {
                    _refusals[field] = refusal;
                    _drafts[field] = text ?? string.Empty;
                    RefreshFromGame(false);
                }
                else if (_ui != null)
                {
                    _ui.Toast(refusal);
                }
            }
        }

        public void FlushPending()
        {
            if (_disposed)
                return;
            if (GameApi.GetCityStatus() != CityStatus.Active)
            {
                for (int i = 0; i < _rows.Count; i++)
                {
                    if (_rows[i] != null)
                        _rows[i].Dirty = false;
                }
                return;
            }
            for (int i = 0; i < _rows.Count; i++)
            {
                RowWidget row = _rows[i];
                if (row == null || !row.Dirty)
                    continue;
                row.Dirty = false;
                if (string.IsNullOrEmpty(row.BoundField) || string.IsNullOrEmpty(row.BoundBuilding))
                    continue;
                string text = row.Field != null ? (row.Field.text ?? string.Empty) : string.Empty;
                _drafts[row.BoundField] = text;
                Commit(row.BoundBuilding, row.BoundField, text);
            }
        }

        private void DoUndo()
        {
            if (_actions == null || !_actions.CanUndo)
                return;
            GameApi.Undo(delegate(bool applied)
            {
                UiWidgets.Run("undo result", delegate
                {
                    if (_disposed)
                        return;
                    if (applied && _ui != null)
                        _ui.Toast(WindowMessages.Undone);
                    if (_ui != null)
                        _ui.RefreshAll();
                });
            });
        }

        private void DoResetAll()
        {
            if (_actions == null || !_actions.CanResetAll || string.IsNullOrEmpty(_buildingName))
                return;
            FlushPending();
            string building = _buildingName;
            GameApi.ResetBuilding(building, delegate(bool applied)
            {
                UiWidgets.Run("reset all result", delegate
                {
                    if (_disposed)
                        return;
                    if (applied && _ui != null)
                        _ui.Toast(WindowMessages.AllReset);
                    if (_ui != null)
                        _ui.RefreshAll();
                });
            });
        }

        private void DoCopy()
        {
            if (_actions == null || !_actions.CanCopy || string.IsNullOrEmpty(_buildingName))
                return;
            FlushPending();
            CopiedValues copied = GameApi.CopyValues(_buildingName);
            if (_ui != null)
                _ui.SetClipboard(copied);
            if (copied != null && _ui != null)
                _ui.Toast(WindowMessages.Copied(copied.Count, _buildingTitle));
            UpdateActions();
        }

        private void DoPaste()
        {
            if (_actions == null || !_actions.CanPaste || string.IsNullOrEmpty(_buildingName) || _ui == null)
                return;
            CopiedValues copied = _ui.Clipboard;
            if (copied == null || copied.Count == 0)
                return;
            FlushPending();
            GameApi.PasteValues(_buildingName, copied, delegate(PasteResult result)
            {
                UiWidgets.Run("paste result", delegate
                {
                    if (_disposed)
                        return;
                    if (result != null && result.NoCity)
                    {
                        if (_ui != null)
                            _ui.Toast(WindowMessages.Status(GameApi.GetCityStatus()));
                    }
                    else if (result != null && _ui != null)
                    {
                        _ui.Toast(WindowMessages.Pasted(result.Applied, result.Skipped));
                    }
                    if (_ui != null)
                        _ui.RefreshAll();
                });
            });
        }
    }
}
