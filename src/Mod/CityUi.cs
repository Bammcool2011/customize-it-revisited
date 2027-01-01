using System;
using System.Collections.Generic;
using ColossalFramework.UI;
using CustomizeItRevisited.Core;
using UnityEngine;

namespace CustomizeItRevisited
{
    internal sealed class CityUi : UIPanel
    {
        private const string RootName = "CustomizeItRevisitedUi";
        private static CityUi _instance;

        private UIView _view;
        private readonly UiBindings _bind = new UiBindings();
        private readonly List<UiSelect> _selects = new List<UiSelect>();
        private EventHandler<ValuesChangedEventArgs> _valuesHandler;
        private EditorWindow _editor;
        private ManageWindow _manage;
        private InfoPanelButtons _panelButtons;
        private CopiedValues _clipboard;
        private UIPanel _toastPanel;
        private UILabel _toastLabel;
        private float _toastUntil;
        private bool _layoutApplied;
        private Vector2 _lastScreen;
        private bool _disposed;

        public CopiedValues Clipboard { get { return _clipboard; } }
        public int ClipboardCount { get { return _clipboard == null ? 0 : _clipboard.Count; } }

        public static void Create()
        {
            UIView view = UIView.GetAView();
            if (view == null)
                return;
            DestroyAll();
            UIComponent component = view.AddUIComponent(typeof(CityUi));
            CityUi ui = component as CityUi;
            if (ui == null)
                return;
            _instance = ui;
            ui.Initialize(view);
        }

        public static void DestroyAll()
        {
            CityUi ui = _instance;
            _instance = null;
            if (ui != null)
            {
                try
                {
                    ui.Teardown();
                }
                catch (Exception ex)
                {
                    ModHost.Log("UI teardown failed: " + ex.Message);
                }
                if (ui.gameObject != null)
                    UnityEngine.Object.Destroy(ui.gameObject);
            }
            try
            {
                GameObject stale = GameObject.Find(RootName);
                if (stale != null)
                {
                    CityUi staleUi = stale.GetComponent<CityUi>();
                    if (staleUi != null && staleUi != ui)
                        staleUi.Teardown();
                    stale.SetActive(false);
                    UnityEngine.Object.Destroy(stale);
                }
            }
            catch (Exception ex)
            {
                ModHost.Log("UI cleanup failed: " + ex.Message);
            }
        }

        private void Initialize(UIView view)
        {
            _view = view;
            name = RootName;
            autoLayout = false;
            clipChildren = false;
            backgroundSprite = string.Empty;
            size = new Vector2(1f, 1f);
            relativePosition = Vector3.zero;
            isInteractive = true;
            canFocus = true;
            isVisible = true;

            _editor = AddUIComponent<EditorWindow>();
            _editor.Initialize(this, view);
            _manage = AddUIComponent<ManageWindow>();
            _manage.Initialize(this, view);

            _toastPanel = AddUIComponent<UIPanel>();
            _toastPanel.name = "Toast";
            _toastPanel.isInteractive = false;
            _toastPanel.canFocus = false;
            _toastPanel.autoLayout = false;
            _toastPanel.clipChildren = false;
            _toastPanel.backgroundSprite = "MenuPanel";
            _toastPanel.color = UiStyle.Header;
            _toastPanel.isVisible = false;
            _toastLabel = UiWidgets.Label(_toastPanel, "ToastLabel", string.Empty, 0.8f, UiStyle.Text,
                UIHorizontalAlignment.Center);
            _toastLabel.relativePosition = new Vector3(8f, 0f, 0f);
            _toastLabel.height = 32f;

            _panelButtons = new InfoPanelButtons(this, view);
            _panelButtons.InspectPanels();

            _valuesHandler = delegate(object sender, ValuesChangedEventArgs args)
            {
                UiWidgets.Run("values changed", delegate
                {
                    if (!_disposed)
                        RefreshAll(args == null ? null : args.Buildings);
                });
            };
            GameApi.ValuesChanged += _valuesHandler;

            _bind.Key(this, "root key", delegate(UIComponent c, UIKeyEventParameter p)
            {
                OnRootKey(p);
            });
        }

        public override void Update()
        {
            base.Update();
            if (_disposed)
                return;
            try
            {
                if (AnyWindowOpen())
                {
                    UIComponent active = UIView.activeComponent;
                    if (active == null || (active != this && IsInsideHiddenWindow(active)))
                        UIView.SetFocus(this);
                    EnsureOnScreen();
                }
                if (_panelButtons != null)
                    _panelButtons.Tick();
                if (_toastUntil > 0f && Time.realtimeSinceStartup >= _toastUntil)
                {
                    _toastUntil = 0f;
                    if (_toastPanel != null)
                        _toastPanel.isVisible = false;
                }
                if (AnyPopupOpen() && Input.GetMouseButtonDown(0))
                    CloseSelectsOutsideHover();
            }
            catch (Exception ex)
            {
                ModHost.Log("UI update: " + ex.Message);
            }
        }

        public override void OnDestroy()
        {
            Teardown();
            base.OnDestroy();
            if (_instance == this)
                _instance = null;
        }

        private void Teardown()
        {
            if (_disposed)
                return;
            _disposed = true;
            try
            {
                if (_valuesHandler != null)
                {
                    GameApi.ValuesChanged -= _valuesHandler;
                    _valuesHandler = null;
                }
                _bind.DetachAll();
                if (_panelButtons != null)
                {
                    _panelButtons.Destroy();
                    _panelButtons = null;
                }
                if (_editor != null)
                {
                    _editor.FlushPending();
                    _editor.DetachEvents();
                    _editor = null;
                }
                if (_manage != null)
                {
                    _manage.DetachEvents();
                    _manage = null;
                }
                for (int i = 0; i < _selects.Count; i++)
                {
                    if (_selects[i] != null)
                        _selects[i].DetachEvents();
                }
                _selects.Clear();
                _clipboard = null;
            }
            catch (Exception ex)
            {
                ModHost.Log("UI teardown: " + ex.Message);
            }
        }

        public void RegisterSelect(UiSelect select)
        {
            if (select != null && !_selects.Contains(select))
                _selects.Add(select);
        }

        public void CloseSelectsExcept(UiSelect keep)
        {
            for (int i = 0; i < _selects.Count; i++)
            {
                UiSelect select = _selects[i];
                if (select != null && select != keep)
                    select.HidePopup();
            }
        }

        private bool AnyPopupOpen()
        {
            for (int i = 0; i < _selects.Count; i++)
            {
                if (_selects[i] != null && _selects[i].IsPopupVisible)
                    return true;
            }
            return false;
        }

        private void CloseSelectsOutsideHover()
        {
            UIComponent hovered = UIInput.hoveredComponent;
            for (int i = 0; i < _selects.Count; i++)
            {
                UiSelect select = _selects[i];
                if (select == null || !select.IsPopupVisible)
                    continue;
                if (hovered == null || !select.ContainsComponent(hovered))
                    select.HidePopup();
            }
        }

        private bool AnyWindowOpen()
        {
            return (_editor != null && _editor.IsOpen) || (_manage != null && _manage.IsOpen);
        }

        private bool IsInsideHiddenWindow(UIComponent component)
        {
            UIComponent current = component;
            while (current != null)
            {
                if (current == _editor)
                    return _editor == null || !_editor.IsOpen;
                if (current == _manage)
                    return _manage == null || !_manage.IsOpen;
                if (current == this)
                    break;
                current = current.parent;
            }
            return false;
        }

        private void EnsureLayout()
        {
            if (_layoutApplied && _view != null)
                return;
            if (_view == null)
                return;
            _layoutApplied = true;
            _lastScreen = _view.GetScreenResolution();
            WindowLayoutResult layout = WindowLayout.Compute(_lastScreen.x, _lastScreen.y);
            if (_editor != null)
                _editor.ApplyLayout(layout.Editor);
            if (_manage != null)
                _manage.ApplyLayout(layout.Manage);
        }

        private void EnsureOnScreen()
        {
            if (_view == null)
                return;
            Vector2 screen = _view.GetScreenResolution();
            if (screen != _lastScreen)
            {
                _lastScreen = screen;
                ClampWindow(_editor, screen);
                ClampWindow(_manage, screen);
            }
        }

        private static void ClampWindow(UIPanel window, Vector2 screen)
        {
            if (window == null || !window.isVisible)
                return;
            float maxX = Mathf.Max(0f, screen.x - window.width);
            float maxY = Mathf.Max(0f, screen.y - window.height);
            Vector3 position = window.relativePosition;
            float x = Mathf.Clamp(position.x, 0f, maxX);
            float y = Mathf.Clamp(position.y, 0f, maxY);
            if (x != position.x || y != position.y)
                window.relativePosition = new Vector3(x, y, 0f);
        }

        public void FocusRoot()
        {
            if (!_disposed && isVisible)
                UIView.SetFocus(this);
        }

        public void SetClipboard(CopiedValues copied)
        {
            _clipboard = copied;
            if (_editor != null)
                _editor.UpdateActions();
        }

        public void Toast(string text)
        {
            if (_disposed || _toastPanel == null || string.IsNullOrEmpty(text))
                return;
            if (_toastLabel != null)
                _toastLabel.text = text;
            Vector2 screen = _view == null ? new Vector2(1280f, 720f) : _view.GetScreenResolution();
            float width = Mathf.Clamp(32f + text.Length * 8f, 140f, Mathf.Max(140f, screen.x - 40f));
            _toastPanel.size = new Vector2(width, 32f);
            _toastPanel.relativePosition = new Vector3((screen.x - width) * 0.5f, screen.y - 72f, 0f);
            if (_toastLabel != null)
                _toastLabel.width = width - 16f;
            _toastPanel.isVisible = true;
            _toastPanel.BringToFront();
            _toastUntil = Time.realtimeSinceStartup + 2.4f;
        }

        public void RefreshAll()
        {
            RefreshAll(null);
        }

        private void RefreshAll(IList<string> affectedBuildings)
        {
            if (_disposed)
                return;
            if (_editor != null)
            {
                bool affectsEditor = affectedBuildings == null || ContainsBuilding(affectedBuildings, _editor.BuildingName);
                if (_editor.IsOpen && affectsEditor)
                    _editor.RefreshFromGame(true);
                else
                    _editor.UpdateActions();
            }
            if (_manage != null)
                _manage.RefreshFromGame();
        }

        private static bool ContainsBuilding(IList<string> buildings, string name)
        {
            if (buildings == null || string.IsNullOrEmpty(name))
                return false;
            for (int i = 0; i < buildings.Count; i++)
            {
                if (string.Equals(buildings[i], name, StringComparison.Ordinal))
                    return true;
            }
            return false;
        }

        public void OpenFromPanel(string buildingName, string title)
        {
            if (_disposed || string.IsNullOrEmpty(buildingName) || _editor == null)
                return;
            EnsureLayout();
            bool editorWasOpen = _editor.IsOpen;
            if (_manage != null)
                _manage.SetCurrentBuilding(buildingName);
            _editor.OpenBuilding(buildingName, title);
            if (_manage != null && !editorWasOpen)
            {
                _manage.ShowWindow();
                _editor.ShowWindow();
            }
            else if (_manage != null && _manage.IsOpen)
            {
                _editor.ShowWindow();
            }
            FocusRoot();
        }

        public void OpenFromManage(string buildingName, string title)
        {
            if (_disposed || string.IsNullOrEmpty(buildingName) || _editor == null)
                return;
            EnsureLayout();
            _editor.OpenBuilding(buildingName, title);
            _editor.ShowWindow();
            if (_manage != null)
                _manage.SetCurrentBuilding(buildingName);
            FocusRoot();
        }

        public void CloseEditor()
        {
            if (_editor == null || !_editor.IsOpen)
                return;
            _editor.Close();
            if (_manage != null && _manage.IsOpen)
                _manage.ShowWindow();
            FocusRoot();
        }

        public void CloseManage()
        {
            if (_manage == null || !_manage.IsOpen)
                return;
            _manage.Close();
            if (_editor != null && _editor.IsOpen)
                _editor.ShowWindow();
            FocusRoot();
        }

        private void OnRootKey(UIKeyEventParameter p)
        {
            if (_disposed || p == null || p.used)
                return;
            if (p.keycode != KeyCode.Escape)
                return;
            if (!AnyWindowOpen())
                return;
            UIComponent active = UIView.activeComponent;
            if (_editor != null && _editor.IsOpen)
            {
                if (_editor.HandleEscape(active))
                {
                    p.Use();
                    return;
                }
                _editor.Close();
                p.Use();
                FocusRoot();
                return;
            }
            if (_manage != null && _manage.IsOpen)
            {
                _manage.Close();
                p.Use();
                FocusRoot();
            }
        }
    }
}
