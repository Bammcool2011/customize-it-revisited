using System;
using System.Collections.Generic;
using System.Reflection;
using ColossalFramework;
using ColossalFramework.UI;
using CustomizeItRevisited.Core;
using UnityEngine;

namespace CustomizeItRevisited
{
    internal sealed class InfoPanelButtons
    {
        private sealed class Entry
        {
            public PanelPlacement Placement;
            public UIComponent PanelRoot;
            public WorldInfoPanel Panel;
            public FieldInfo IdField;
            public UIButton Button;
            public UIComponent Host;
            public UIPanel Overlay;
            public MouseEventHandler ClickHandler;
            public bool Skipped;
            public bool HasResolved;
            public ushort LastId;
            public CityStatus LastStatus;
            public EditableBuildingInfo Info;
            public bool WasShown;
        }

        private readonly CityUi _ui;
        private readonly UiBindings _bind = new UiBindings();
        private readonly List<Entry> _entries = new List<Entry>();
        private bool _disposed;

        public InfoPanelButtons(CityUi ui)
        {
            _ui = ui;
            IList<PanelPlacement> placements = PanelPlacements.All;
            foreach (PanelPlacement placement in placements)
            {
                Entry entry = new Entry();
                entry.Placement = placement;
                _entries.Add(entry);
            }
        }

        public void InspectPanels()
        {
            for (int i = 0; i < _entries.Count; i++)
            {
                Entry entry = _entries[i];
                try
                {
                    Resolve(entry);
                }
                catch (Exception ex)
                {
                    entry.Skipped = true;
                    ModHost.Log("Panel " + entry.Placement.PanelName + " could not be inspected: " + ex.Message);
                }
            }
        }

        private void Resolve(Entry entry)
        {
            PanelPlacement placement = entry.Placement;
            UIComponent root = UIView.library == null ? null : UIView.library.Get(placement.PanelName);
            WorldInfoPanel panel = root == null ? null : root.GetComponent<WorldInfoPanel>();
            if (root == null || panel == null)
            {
                entry.Skipped = true;
                ModHost.Log("Panel " + placement.PanelName + " is not available; its button is skipped.");
                return;
            }
            FieldInfo field = typeof(WorldInfoPanel).GetField(placement.BuildingField,
                BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public);
            if (field == null || field.FieldType != typeof(InstanceID))
            {
                entry.Skipped = true;
                ModHost.Log("Panel " + placement.PanelName + " changed: " + placement.BuildingField +
                    " is missing; its button is skipped.");
                return;
            }
            entry.PanelRoot = panel.component != null ? panel.component : root;
            entry.Panel = panel;
            entry.IdField = field;
            Entry captured = entry;
            _bind.Position(entry.PanelRoot, "panel position", delegate(UIComponent c, Vector2 value)
            {
                SyncPosition(captured);
            });
            _bind.Size(entry.PanelRoot, "panel size", delegate(UIComponent c, Vector2 value)
            {
                SyncPosition(captured);
            });
            _bind.Visibility(entry.PanelRoot, "panel visibility", delegate(UIComponent c, bool value)
            {
                if (_disposed || captured.PanelRoot == null)
                    return;
                if (!value)
                {
                    Hide(captured);
                    return;
                }
                if (captured.Button != null && captured.Button.isVisible)
                    SyncPosition(captured);
                _ui.BringRootToFront();
            });
        }

        public void Tick()
        {
            if (_disposed)
                return;
            CityStatus status = GameApi.GetCityStatus();
            for (int i = 0; i < _entries.Count; i++)
            {
                Entry entry = _entries[i];
                if (entry.Skipped)
                    continue;
                try
                {
                    TickEntry(entry, status);
                }
                catch (Exception ex)
                {
                    entry.Skipped = true;
                    Hide(entry);
                    ModHost.Log("Panel " + entry.Placement.PanelName + " could not be updated: " + ex.Message);
                }
            }
        }

        private void TickEntry(Entry entry, CityStatus status)
        {
            if (entry.PanelRoot == null)
            {
                Hide(entry);
                return;
            }
            if (!entry.PanelRoot.isVisible)
            {
                Hide(entry);
                return;
            }
            ushort id = ReadBuildingId(entry);
            if (id == 0)
            {
                entry.LastId = 0;
                entry.LastStatus = status;
                entry.Info = null;
                entry.HasResolved = true;
                Hide(entry);
                return;
            }
            if (!entry.HasResolved || entry.LastId != id || entry.LastStatus != status)
            {
                entry.Info = GameApi.GetPlacedBuilding(id);
                entry.LastId = id;
                entry.LastStatus = status;
                entry.HasResolved = true;
            }
            if (entry.Info == null)
            {
                Hide(entry);
                return;
            }
            if (entry.Button == null)
                CreateButton(entry);
            Show(entry, true);
            SyncPosition(entry);
        }

        private ushort ReadBuildingId(Entry entry)
        {
            if (entry.Panel == null || entry.IdField == null)
                return 0;
            object raw = entry.IdField.GetValue(entry.Panel);
            if (raw == null)
                return 0;
            InstanceID instance = (InstanceID)raw;
            return instance.Building;
        }

        private void CreateButton(Entry entry)
        {
            PanelPlacement placement = entry.Placement;
            UIComponent panelRoot = entry.PanelRoot;
            UIComponent existing = panelRoot.Find(placement.ButtonName);
            if (existing != null)
            {
                ModHost.Log("Replacing a leftover " + placement.ButtonName + " on " + placement.PanelName + ".");
                UnityEngine.Object.Destroy(existing.gameObject);
            }
            UIComponent host = panelRoot;
            UIPanel overlay = null;
            if (panelRoot is UIPanel && ((UIPanel)panelRoot).autoLayout)
            {
                overlay = _ui.CreateOverlayPanel();
                if (overlay != null)
                {
                    overlay.name = placement.ButtonName + "Overlay";
                    host = overlay;
                }
            }
            UIButton button = UiWidgets.Button(host, placement.ButtonName, placement.ButtonText, true, 108f, 30f);
            button.tooltip = placement.ButtonText;
            button.isVisible = false;
            button.AlignTo(host, UIAlignAnchor.BottomLeft);
            button.relativePosition = new Vector3(placement.OffsetX,
                Mathf.Max(0f, host.height - button.height - placement.OffsetY), 0f);
            entry.Host = host;
            entry.Overlay = overlay;
            entry.Button = button;
            entry.ClickHandler = UiWidgets.Mouse("panel button", delegate(UIComponent c, UIMouseEventParameter p)
            {
                p.Use();
                ushort id = ReadBuildingId(entry);
                if (id == 0)
                    return;
                EditableBuildingInfo info = GameApi.GetPlacedBuilding(id);
                if (info != null && _ui != null)
                    _ui.OpenFromPanel(info.Name, info.Title);
            });
            button.eventClick += entry.ClickHandler;
        }

        private void Show(Entry entry, bool show)
        {
            if (entry.Overlay != null && entry.Overlay.isVisible != show)
                entry.Overlay.isVisible = show;
            if (entry.Button != null && entry.Button.isVisible != show)
                entry.Button.isVisible = show;
            if (show && !entry.WasShown)
            {
                if (entry.Button != null)
                    entry.Button.BringToFront();
                _ui.BringRootToFront();
            }
            entry.WasShown = show;
        }

        private void Hide(Entry entry)
        {
            Show(entry, false);
        }

        private void SyncPosition(Entry entry)
        {
            if (_disposed || entry == null || entry.Skipped)
                return;
            if (entry.PanelRoot == null)
            {
                Hide(entry);
                return;
            }
            UIButton button = entry.Button;
            if (button == null)
                return;
            PanelPlacement placement = entry.Placement;
            if (entry.Overlay != null)
            {
                entry.Overlay.size = entry.PanelRoot.size;
                Vector3 absolute = entry.PanelRoot.absolutePosition;
                UIComponent parent = entry.Overlay.parent;
                entry.Overlay.relativePosition = parent == null ? absolute : absolute - parent.absolutePosition;
                Vector3 position = new Vector3(placement.OffsetX,
                    Mathf.Max(0f, entry.Overlay.height - button.height - placement.OffsetY), 0f);
                if (button.relativePosition != position)
                    button.relativePosition = position;
            }
            else
            {
                Vector3 position = new Vector3(placement.OffsetX,
                    Mathf.Max(0f, entry.Host.height - button.height - placement.OffsetY), 0f);
                if (button.relativePosition != position)
                    button.relativePosition = position;
            }
        }

        public void Destroy()
        {
            if (_disposed)
                return;
            _disposed = true;
            _bind.DetachAll();
            for (int i = 0; i < _entries.Count; i++)
            {
                Entry entry = _entries[i];
                try
                {
                    if (entry.Button != null)
                    {
                        if (entry.ClickHandler != null)
                            entry.Button.eventClick -= entry.ClickHandler;
                        entry.ClickHandler = null;
                        if (entry.Overlay != null)
                        {
                            if (entry.Button.gameObject != null)
                                UnityEngine.Object.Destroy(entry.Button.gameObject);
                        }
                        else
                        {
                            if (entry.Button.parent != null)
                                entry.Button.parent.RemoveUIComponent(entry.Button);
                            if (entry.Button.gameObject != null)
                                UnityEngine.Object.Destroy(entry.Button.gameObject);
                        }
                        entry.Button = null;
                    }
                    if (entry.Overlay != null)
                    {
                        if (entry.Overlay.parent != null)
                            entry.Overlay.parent.RemoveUIComponent(entry.Overlay);
                        if (entry.Overlay.gameObject != null)
                            UnityEngine.Object.Destroy(entry.Overlay.gameObject);
                        entry.Overlay = null;
                    }
                }
                catch (Exception ex)
                {
                    ModHost.Log("Panel button cleanup failed: " + ex.Message);
                }
            }
            _entries.Clear();
        }
    }
}
