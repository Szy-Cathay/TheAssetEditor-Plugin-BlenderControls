using System.Windows;
using Shared.Core.Events;
using Shared.Core.Services;

namespace Editors.BlenderControls.Settings;

public partial class BlenderShortcutsWindow : Window
{
    internal BlenderShortcutsWindow(LocalizationManager strings)
    {
        InitializeComponent();
        DataContext = new BlenderShortcutsContent(key => strings.Get(BlenderControlsPlugin.Strings + key));
    }

    private void Close_Click(object sender, RoutedEventArgs e) => Close();
}

internal sealed class BlenderShortcutsContent
{
    public BlenderShortcutsContent(Func<string, string> text)
    {
        Title = text("HelpTitle");
        Close = text("Close");
        Navigation = new ShortcutColumn(text("HelpNavigationHeading"),
        [
            Group("Mouse", "Orbit", "Pan", "DragZoom", "WheelZoom", "AltMouse"),
            Group("View", "AxisGizmo", "FrontRightTop", "BackLeftBottom", "Projection", "FrameSelection")
        ]);
        Modeling = new ShortcutColumn(text("HelpModelingHeading"),
        [
            Group("Transform", "Move", "Rotate", "Trackball", "Scale", "Axis", "Plane",
                "Precision", "Snap", "FineSnap", "Confirm", "Cancel", "NativeTools"),
            Group("Numeric", "Number", "Expression", "Field", "EditCharacters", "Caret", "SelectText", "Paste"),
            Group("Selection", "EditMode", "EditComponents", "Circle", "Radius", "Select", "Add", "Remove",
                "All", "Clear", "Invert", "Linked", "FinishCircle"),
            Group("History", "Undo", "Redo")
        ]);

        ShortcutGroup Group(string heading, params string[] shortcuts) =>
            new(text("HelpGroup." + heading), shortcuts.Select(id => new ShortcutRow(
                text($"HelpShortcut.{id}.Keys"), text($"HelpShortcut.{id}.Description"))).ToArray());
    }

    public string Title { get; }
    public string Close { get; }
    public ShortcutColumn Navigation { get; }
    public ShortcutColumn Modeling { get; }

    internal sealed record ShortcutColumn(string Heading, IReadOnlyList<ShortcutGroup> Groups);
    internal sealed record ShortcutGroup(string Heading, IReadOnlyList<ShortcutRow> Rows);
    internal sealed record ShortcutRow(string Keys, string Description);
}

internal sealed class OpenBlenderShortcutsCommand(LocalizationManager strings) : IAeCommand
{
    public void Execute()
    {
        var window = new BlenderShortcutsWindow(strings) { Owner = Application.Current.MainWindow };
        window.ShowDialog();
    }
}
