using System;
using System.Collections.Generic;

namespace CustomizeItRevisited.Core
{
    public enum FocusOwner
    {
        None,
        OurOpenWindow,
        OurHiddenWindow,
        GameTextField,
        GameDropDown,
        GameModal,
        GameControl
    }

    public static class FocusRules
    {
        public static bool ShouldRefocusRoot(bool anyWindowOpen, FocusOwner owner)
        {
            if (!anyWindowOpen)
                return false;
            return owner == FocusOwner.None || owner == FocusOwner.OurHiddenWindow ||
                owner == FocusOwner.GameControl;
        }
    }

    public enum EscapeFocus
    {
        OurTextField,
        OurControl,
        GameTextField,
        GameDropDown,
        GameModal
    }

    public enum EscapeAction
    {
        Pass,
        DropText,
        CloseEditor,
        CloseManage
    }

    public static class EscapeRules
    {
        public static EscapeAction Decide(bool editorOpen, bool manageOpen, bool hasTextToDrop, EscapeFocus focus)
        {
            if (!editorOpen && !manageOpen)
                return EscapeAction.Pass;
            if (focus == EscapeFocus.GameTextField || focus == EscapeFocus.GameDropDown ||
                focus == EscapeFocus.GameModal)
                return EscapeAction.Pass;
            if (focus == EscapeFocus.OurTextField && hasTextToDrop)
                return EscapeAction.DropText;
            if (editorOpen)
                return EscapeAction.CloseEditor;
            if (manageOpen)
                return EscapeAction.CloseManage;
            return EscapeAction.Pass;
        }
    }

    public static class ListLoadRules
    {
        public static bool ShouldLoadBuildings(bool cityFinishedLoading, bool windowOpened)
        {
            return cityFinishedLoading || windowOpened;
        }
    }

    public static class TextFit
    {
        private const string Ellipsis = "...";

        public static string Shorten(string text, int maxChars)
        {
            string value = text ?? string.Empty;
            if (maxChars <= 0)
                return string.Empty;
            if (value.Length <= maxChars)
                return value;
            if (maxChars <= Ellipsis.Length)
                return value.Substring(0, maxChars);
            return value.Substring(0, maxChars - Ellipsis.Length).TrimEnd() + Ellipsis;
        }
    }
}
