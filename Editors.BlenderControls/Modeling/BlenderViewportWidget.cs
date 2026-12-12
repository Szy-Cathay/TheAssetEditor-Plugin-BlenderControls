using System.Windows;
using System.Windows.Automation;
using System.Windows.Controls;
using GameWorld.Core.Components.Gizmo;

namespace Editors.BlenderControls.Modeling;

internal sealed class BlenderViewportWidget : StackPanel
{
    private readonly BlenderViewportOptions _options;
    private readonly ComboBox _space;
    private readonly ComboBox _pivot;
    private readonly ComboBox _tool;
    private readonly CheckBox _xray;
    private bool _syncing;

    public BlenderViewportWidget(BlenderViewportOptions options, Func<string, string> text,
        Action<bool> selectCircleTool, Action returnViewportFocus)
    {
        _options = options;
        Orientation = Orientation.Horizontal;
        VerticalAlignment = VerticalAlignment.Center;
        SetResourceReference(BackgroundProperty, "ToolBarTrayBackground");

        _space = AddChoice("Space", [text("World"), text("Local")], options.Space == TransformSpace.World ? 0 : 1);
        _space.SelectionChanged += (_, _) =>
        {
            if (_space.SelectedIndex >= 0)
                options.Space = _space.SelectedIndex == 0 ? TransformSpace.World : TransformSpace.Local;
        };

        _pivot = AddChoice("Pivot", [text("ObjectCenter"), text("SelectionCenter"), text("WorldOrigin")], (int)options.Pivot);
        _pivot.SelectionChanged += (_, _) =>
        {
            if (_pivot.SelectedIndex >= 0)
                options.Pivot = (PivotType)_pivot.SelectedIndex;
        };

        _xray = new CheckBox
        {
            Content = text("XRay"),
            Margin = new Thickness(6, 0, 0, 0),
            VerticalAlignment = VerticalAlignment.Center,
            IsChecked = options.XRay
        };
        _xray.Checked += (_, _) => ChangeXRay(true);
        _xray.Unchecked += (_, _) => ChangeXRay(false);
        Children.Add(_xray);

        _tool = AddChoice("SelectionTool", [text("Box"), text("Circle")], options.Circle ? 1 : 0);
        _tool.SelectionChanged += (_, _) =>
        {
            if (!_syncing && _tool.SelectedIndex >= 0)
                selectCircleTool(_tool.SelectedIndex == 1);
        };

        ComboBox AddChoice(string label, string[] choices, int selected)
        {
            var name = text(label);
            var combo = new ComboBox
            {
                ItemsSource = choices,
                SelectedIndex = selected,
                ToolTip = name,
                VerticalAlignment = VerticalAlignment.Center,
                Margin = new Thickness(Children.Count == 0 ? 0 : 4, 0, 0, 0)
            };
            AutomationProperties.SetName(combo, name);
            combo.DropDownClosed += (_, _) => returnViewportFocus();
            Children.Add(combo);
            return combo;
        }

        void ChangeXRay(bool enabled)
        {
            options.XRay = enabled;
            returnViewportFocus();
        }
    }

    public void UpdateState(bool busy, bool edit)
    {
        _space.IsEnabled = _pivot.IsEnabled = _xray.IsEnabled = !busy;
        _tool.IsEnabled = !busy && edit;
        var selection = edit && _options.Circle ? 1 : 0;
        if (_tool.SelectedIndex == selection)
            return;
        _syncing = true;
        try { _tool.SelectedIndex = selection; }
        finally { _syncing = false; }
    }
}
