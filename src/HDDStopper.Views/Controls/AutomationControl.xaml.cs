using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Input;
using System.Windows.Media;

namespace HDDStopper.Views.Controls;

public partial class AutomationControl
{
    public AutomationControl()
    {
        InitializeComponent();
    }

    private void OnRowClick(object sender, MouseButtonEventArgs e)
    {
        if (e.OriginalSource is DependencyObject source && FindParent<ToggleButton>(source) != null)
        {
            return;
        }

        if (FindChild<ToggleButton>((DependencyObject)sender) is { } toggle)
        {
            toggle.IsChecked = toggle.IsChecked != true;
            e.Handled = true;
        }
    }

    private static T FindParent<T>(DependencyObject child) where T : DependencyObject
    {
        for (var current = child; current != null; current = VisualTreeHelper.GetParent(current))
        {
            if (current is T match)
            {
                return match;
            }
        }

        return null;
    }

    private static T FindChild<T>(DependencyObject parent) where T : DependencyObject
    {
        for (var i = 0; i < VisualTreeHelper.GetChildrenCount(parent); i++)
        {
            var child = VisualTreeHelper.GetChild(parent, i);
            if (child is T match)
            {
                return match;
            }

            if (FindChild<T>(child) is { } nested)
            {
                return nested;
            }
        }

        return null;
    }
}
