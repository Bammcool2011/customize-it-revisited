using System;
using System.Collections.Generic;
using ColossalFramework.UI;
using UnityEngine;

namespace CustomizeItRevisited
{
    internal static class UiStyle
    {
        public static readonly Color32 Panel = C(43, 59, 71);
        public static readonly Color32 Header = C(34, 48, 58);
        public static readonly Color32 Input = C(22, 34, 43);
        public static readonly Color32 Text = C(238, 244, 247);
        public static readonly Color32 Muted = C(174, 191, 202);
        public static readonly Color32 Blue = C(92, 196, 242);
        public static readonly Color32 Edited = C(255, 207, 92);
        public static readonly Color32 Warning = C(255, 157, 122);
        public static readonly Color32 Button = C(61, 82, 97);
        public static readonly Color32 ButtonHover = C(74, 99, 116);
        public static readonly Color32 ButtonPressed = C(48, 66, 79);
        public static readonly Color32 Primary = C(35, 118, 157);
        public static readonly Color32 PrimaryHover = C(43, 135, 178);
        public static readonly Color32 PrimaryPressed = C(29, 99, 133);
        public static readonly Color32 RowCurrent = C(52, 73, 87);

        private static Color32 C(int r, int g, int b)
        {
            return new Color32((byte)r, (byte)g, (byte)b, (byte)255);
        }
    }


    internal sealed class UiBindings
    {
        private readonly List<Action> _unhooks = new List<Action>();

        public void Click(UIComponent component, string where, MouseEventHandler handler)
        {
            MouseEventHandler wrapped = UiWidgets.Mouse(where, handler);
            component.eventClick += wrapped;
            _unhooks.Add(delegate { if (component != null) component.eventClick -= wrapped; });
        }

        public void Wheel(UIComponent component, string where, MouseEventHandler handler)
        {
            MouseEventHandler wrapped = UiWidgets.Mouse(where, handler);
            component.eventMouseWheel += wrapped;
            _unhooks.Add(delegate { if (component != null) component.eventMouseWheel -= wrapped; });
        }

        public void Text(UITextField field, string where, PropertyChangedEventHandler<string> handler)
        {
            PropertyChangedEventHandler<string> wrapped = UiWidgets.Text(where, handler);
            field.eventTextChanged += wrapped;
            _unhooks.Add(delegate { if (field != null) field.eventTextChanged -= wrapped; });
        }

        public void Submit(UITextField field, string where, PropertyChangedEventHandler<string> handler)
        {
            PropertyChangedEventHandler<string> wrapped = UiWidgets.Text(where, handler);
            field.eventTextSubmitted += wrapped;
            _unhooks.Add(delegate { if (field != null) field.eventTextSubmitted -= wrapped; });
        }

        public void Check(UICheckBox box, string where, PropertyChangedEventHandler<bool> handler)
        {
            PropertyChangedEventHandler<bool> wrapped = UiWidgets.Check(where, handler);
            box.eventCheckChanged += wrapped;
            _unhooks.Add(delegate { if (box != null) box.eventCheckChanged -= wrapped; });
        }

        public void Position(UIComponent component, string where, PropertyChangedEventHandler<Vector2> handler)
        {
            PropertyChangedEventHandler<Vector2> wrapped = UiWidgets.Position(where, handler);
            component.eventPositionChanged += wrapped;
            _unhooks.Add(delegate { if (component != null) component.eventPositionChanged -= wrapped; });
        }

        public void Size(UIComponent component, string where, PropertyChangedEventHandler<Vector2> handler)
        {
            PropertyChangedEventHandler<Vector2> wrapped = UiWidgets.Position(where, handler);
            component.eventSizeChanged += wrapped;
            _unhooks.Add(delegate { if (component != null) component.eventSizeChanged -= wrapped; });
        }

        public void Visibility(UIComponent component, string where, PropertyChangedEventHandler<bool> handler)
        {
            PropertyChangedEventHandler<bool> wrapped = UiWidgets.Check(where, handler);
            component.eventVisibilityChanged += wrapped;
            _unhooks.Add(delegate { if (component != null) component.eventVisibilityChanged -= wrapped; });
        }

        public void Key(UIComponent component, string where, KeyPressHandler handler)
        {
            KeyPressHandler wrapped = UiWidgets.Key(where, handler);
            component.eventKeyDown += wrapped;
            _unhooks.Add(delegate { if (component != null) component.eventKeyDown -= wrapped; });
        }

        public void DetachAll()
        {
            for (int i = _unhooks.Count - 1; i >= 0; i--)
            {
                try
                {
                    _unhooks[i]();
                }
                catch (Exception ex)
                {
                    ModHost.Log("UI detach: " + ex.Message);
                }
            }
            _unhooks.Clear();
        }
    }

    internal static class UiWidgets
    {
        public static void Run(string where, Action action)
        {
            if (action == null)
                return;
            try
            {
                action();
            }
            catch (Exception ex)
            {
                ModHost.Log("UI " + where + ": " + ex.Message);
            }
        }

        public static MouseEventHandler Mouse(string where, MouseEventHandler handler)
        {
            return delegate(UIComponent c, UIMouseEventParameter p)
            {
                try
                {
                    if (handler != null)
                        handler(c, p);
                }
                catch (Exception ex)
                {
                    ModHost.Log("UI " + where + ": " + ex.Message);
                }
            };
        }

        public static KeyPressHandler Key(string where, KeyPressHandler handler)
        {
            return delegate(UIComponent c, UIKeyEventParameter p)
            {
                try
                {
                    if (handler != null)
                        handler(c, p);
                }
                catch (Exception ex)
                {
                    ModHost.Log("UI " + where + ": " + ex.Message);
                }
            };
        }

        public static PropertyChangedEventHandler<Vector2> Position(string where,
            PropertyChangedEventHandler<Vector2> handler)
        {
            return delegate(UIComponent c, Vector2 value)
            {
                try
                {
                    if (handler != null)
                        handler(c, value);
                }
                catch (Exception ex)
                {
                    ModHost.Log("UI " + where + ": " + ex.Message);
                }
            };
        }

        public static PropertyChangedEventHandler<string> Text(string where, PropertyChangedEventHandler<string> handler)
        {
            return delegate(UIComponent c, string value)
            {
                try
                {
                    if (handler != null)
                        handler(c, value);
                }
                catch (Exception ex)
                {
                    ModHost.Log("UI " + where + ": " + ex.Message);
                }
            };
        }

        public static PropertyChangedEventHandler<bool> Check(string where, PropertyChangedEventHandler<bool> handler)
        {
            return delegate(UIComponent c, bool value)
            {
                try
                {
                    if (handler != null)
                        handler(c, value);
                }
                catch (Exception ex)
                {
                    ModHost.Log("UI " + where + ": " + ex.Message);
                }
            };
        }

        public static string Sprite(UIView view, string preferred, string fallback)
        {
            UITextureAtlas atlas = view == null ? null : view.defaultAtlas;
            if (atlas == null)
                return preferred ?? string.Empty;
            if (!string.IsNullOrEmpty(preferred) && atlas[preferred] != null)
                return preferred;
            if (!string.IsNullOrEmpty(fallback) && atlas[fallback] != null)
                return fallback;
            if (atlas["MenuPanel"] != null)
                return "MenuPanel";
            return string.Empty;
        }

        public static UIButton Button(UIComponent parent, string name, string text, bool primary, float width, float height)
        {
            UIButton button = parent.AddUIComponent<UIButton>();
            button.name = name;
            button.text = text;
            button.width = width;
            button.height = height;
            button.autoSize = false;
            button.textScale = 0.8f;
            button.textHorizontalAlignment = UIHorizontalAlignment.Center;
            button.textVerticalAlignment = UIVerticalAlignment.Middle;
            button.textPadding = new RectOffset(4, 4, 1, 1);
            button.textColor = UiStyle.Text;
            button.hoveredTextColor = UiStyle.Text;
            button.pressedTextColor = UiStyle.Text;
            button.focusedTextColor = UiStyle.Text;
            button.disabledTextColor = UiStyle.Muted;
            button.normalBgSprite = "ButtonMenu";
            button.hoveredBgSprite = "ButtonMenuHovered";
            button.pressedBgSprite = "ButtonMenuPressed";
            button.focusedBgSprite = "ButtonMenuFocused";
            button.disabledBgSprite = "ButtonMenuDisabled";
            Color32 normal = primary ? UiStyle.Primary : UiStyle.Button;
            Color32 hover = primary ? UiStyle.PrimaryHover : UiStyle.ButtonHover;
            Color32 pressed = primary ? UiStyle.PrimaryPressed : UiStyle.ButtonPressed;
            button.color = normal;
            button.hoveredColor = hover;
            button.pressedColor = pressed;
            button.focusedColor = normal;
            button.disabledColor = UiStyle.Button;
            return button;
        }

        public static UILabel Label(UIComponent parent, string name, string text, float scale, Color32 color,
            UIHorizontalAlignment align)
        {
            UILabel label = parent.AddUIComponent<UILabel>();
            label.name = name;
            label.text = text;
            label.textScale = scale;
            label.textColor = color;
            label.disabledTextColor = UiStyle.Muted;
            label.autoSize = false;
            label.processMarkup = false;
            label.isInteractive = false;
            label.canFocus = false;
            label.textAlignment = align;
            label.verticalAlignment = UIVerticalAlignment.Middle;
            label.padding = new RectOffset(0, 0, 0, 0);
            return label;
        }

        public static UITextField TextField(UIView view, UIComponent parent, string name, bool rightAligned)
        {
            UITextField field = parent.AddUIComponent<UITextField>();
            field.name = name;
            field.atlas = view == null ? null : view.defaultAtlas;
            field.builtinKeyNavigation = true;
            field.isInteractive = true;
            field.readOnly = false;
            field.selectionSprite = "EmptySprite";
            field.selectionBackgroundColor = new Color32(0, 172, 234, 255);
            if (view != null && view.defaultFont != null)
                field.font = view.defaultFont;
            string normal = Sprite(view, "TextFieldPanel", "TextFieldPanelHovered");
            field.normalBgSprite = normal;
            field.hoveredBgSprite = Sprite(view, "TextFieldPanelHovered", normal);
            field.focusedBgSprite = Sprite(view, "TextFieldPanelFocused", normal);
            field.disabledBgSprite = normal;
            field.color = UiStyle.Input;
            field.disabledColor = UiStyle.Input;
            field.textColor = UiStyle.Text;
            field.disabledTextColor = UiStyle.Muted;
            field.textScale = 0.85f;
            field.horizontalAlignment = rightAligned ? UIHorizontalAlignment.Right : UIHorizontalAlignment.Left;
            field.verticalAlignment = UIVerticalAlignment.Middle;
            field.padding = new RectOffset(6, 6, 3, 3);
            field.maxLength = 64;
            field.submitOnFocusLost = true;
            field.selectOnFocus = true;
            return field;
        }

        public static UICheckBox CheckBox(UIView view, UIComponent parent, string name, string text)
        {
            UICheckBox box = parent.AddUIComponent<UICheckBox>();
            box.name = name;
            box.width = text == null ? 20f : 120f;
            box.height = 24f;
            box.isInteractive = true;

            UISprite uncheckedSprite = box.AddUIComponent<UISprite>();
            uncheckedSprite.name = "Unchecked";
            uncheckedSprite.atlas = view == null ? null : view.defaultAtlas;
            uncheckedSprite.spriteName = "ToggleBase";
            uncheckedSprite.size = new Vector2(16f, 16f);
            uncheckedSprite.relativePosition = new Vector3(2f, 4f);
            uncheckedSprite.isInteractive = false;

            UISprite checkedSprite = uncheckedSprite.AddUIComponent<UISprite>();
            checkedSprite.name = "Checked";
            checkedSprite.atlas = view == null ? null : view.defaultAtlas;
            checkedSprite.spriteName = "ToggleBaseFocused";
            checkedSprite.size = new Vector2(16f, 16f);
            checkedSprite.relativePosition = Vector3.zero;
            checkedSprite.isInteractive = false;
            checkedSprite.isVisible = false;
            box.checkedBoxObject = checkedSprite;

            if (text != null)
            {
                UILabel label = Label(box, "Label", text, 0.8f, UiStyle.Text, UIHorizontalAlignment.Left);
                label.relativePosition = new Vector3(24f, 2f);
                label.width = 120f;
                label.height = 22f;
                box.label = label;
            }
            return box;
        }
    }

    internal sealed class UiSelect : UIPanel
    {
        private readonly List<UIButton> _optionButtons = new List<UIButton>();
        private readonly List<MouseEventHandler> _optionHandlers = new List<MouseEventHandler>();
        private MouseEventHandler _toggleHandler;
        private CityUi _owner;
        private UIButton _button;
        private UIPanel _popup;
        private IList<string> _options = new List<string>();
        private Action<int> _changed;
        private int _selectedIndex;

        public static UiSelect Create(CityUi owner, UIComponent parent, string name, float x, float y, float width,
            float height, IList<string> options, int selectedIndex, Action<int> changed)
        {
            UiSelect select = parent.AddUIComponent<UiSelect>();
            select.name = name;
            select._owner = owner;
            select.isInteractive = false;
            select.canFocus = false;
            select.autoLayout = false;
            select.clipChildren = false;
            select.relativePosition = new Vector3(x, y, 0f);
            select.width = width;
            select.height = height;
            select._changed = changed;
            select._button = UiWidgets.Button(select, name + "Button", string.Empty, false, width, height);
            select._button.relativePosition = Vector3.zero;
            select._button.isInteractive = true;
            select._toggleHandler = UiWidgets.Mouse("select toggle", delegate(UIComponent c, UIMouseEventParameter p)
            {
                select.TogglePopup();
            });
            select._button.eventClick += select._toggleHandler;
            select._popup = select.AddUIComponent<UIPanel>();
            select._popup.name = name + "Popup";
            select._popup.backgroundSprite = "MenuPanel";
            select._popup.color = UiStyle.Header;
            select._popup.isInteractive = true;
            select._popup.canFocus = false;
            select._popup.relativePosition = new Vector3(0f, height + 2f, 0f);
            select._popup.width = Mathf.Max(width, 140f);
            select._popup.isVisible = false;
            select.SetOptions(options, selectedIndex);
            if (owner != null)
                owner.RegisterSelect(select);
            return select;
        }

        public void SetOptions(IList<string> options, int selectedIndex)
        {
            _options = options == null ? new List<string>() : new List<string>(options);
            if (selectedIndex < 0 || selectedIndex >= _options.Count)
                selectedIndex = 0;
            _selectedIndex = selectedIndex;
            for (int i = 0; i < _optionButtons.Count; i++)
            {
                if (_optionButtons[i] != null)
                {
                    _optionButtons[i].eventClick -= _optionHandlers[i];
                    UnityEngine.Object.Destroy(_optionButtons[i].gameObject);
                }
            }
            _optionButtons.Clear();
            _optionHandlers.Clear();
            float optionHeight = 26f;
            float popupWidth = Mathf.Max(width, 140f);
            for (int i = 0; i < _options.Count; i++)
            {
                int index = i;
                UIButton option = UiWidgets.Button(_popup, name + "Option" + i, _options[i], false, popupWidth - 4f, optionHeight);
                option.textHorizontalAlignment = UIHorizontalAlignment.Left;
                option.relativePosition = new Vector3(2f, 2f + i * optionHeight, 0f);
                MouseEventHandler optionHandler = UiWidgets.Mouse("select option", delegate(UIComponent c, UIMouseEventParameter p)
                {
                    p.Use();
                    Choose(index);
                });
                option.eventClick += optionHandler;
                _optionButtons.Add(option);
                _optionHandlers.Add(optionHandler);
            }
            _popup.height = _options.Count * optionHeight + 4f;
            UpdateButtonText();
        }

        public void Resize(float newWidth, float newHeight)
        {
            width = newWidth;
            height = newHeight;
            if (_button != null)
            {
                _button.width = newWidth;
                _button.height = newHeight;
            }
            if (_popup != null)
            {
                float popupWidth = Mathf.Max(newWidth, 140f);
                _popup.width = popupWidth;
                for (int i = 0; i < _optionButtons.Count; i++)
                {
                    if (_optionButtons[i] != null)
                        _optionButtons[i].width = popupWidth - 4f;
                }
            }
        }

        public void SetSelectedIndex(int index)
        {
            if (index < 0 || index >= _options.Count)
                return;
            _selectedIndex = index;
            UpdateButtonText();
        }

        private void UpdateButtonText()
        {
            if (_button == null)
                return;
            string label = _selectedIndex >= 0 && _selectedIndex < _options.Count ? _options[_selectedIndex] : string.Empty;
            _button.text = label;
        }

        private void TogglePopup()
        {
            if (_popup == null)
                return;
            if (_popup.isVisible)
            {
                _popup.isVisible = false;
                return;
            }
            Vector2 screen = GetUIView() == null ? Vector2.zero : GetUIView().GetScreenResolution();
            Vector2 position = absolutePosition;
            float popupHeight = _popup.height;
            bool openAbove = position.y + height + popupHeight + 8f > screen.y;
            _popup.relativePosition = new Vector3(0f, openAbove ? -popupHeight - 2f : height + 2f, 0f);
            _popup.isVisible = true;
            _popup.BringToFront();
            BringToFront();
            if (_owner != null)
                _owner.CloseSelectsExcept(this);
        }

        private void Choose(int index)
        {
            _selectedIndex = index;
            UpdateButtonText();
            if (_popup != null)
                _popup.isVisible = false;
            Action<int> changed = _changed;
            if (changed != null)
                changed(index);
        }

        public void HidePopup()
        {
            if (_popup != null && _popup.isVisible)
                _popup.isVisible = false;
        }

        public bool IsPopupVisible
        {
            get { return _popup != null && _popup.isVisible; }
        }

        public void DetachEvents()
        {
            if (_button != null && _toggleHandler != null)
            {
                _button.eventClick -= _toggleHandler;
                _toggleHandler = null;
            }
            for (int i = 0; i < _optionButtons.Count; i++)
            {
                if (_optionButtons[i] != null && i < _optionHandlers.Count)
                    _optionButtons[i].eventClick -= _optionHandlers[i];
            }
            _optionButtons.Clear();
            _optionHandlers.Clear();
        }

        public bool ContainsComponent(UIComponent component)
        {
            UIComponent current = component;
            while (current != null)
            {
                if (current == this)
                    return true;
                current = current.parent;
            }
            return false;
        }
    }
}
