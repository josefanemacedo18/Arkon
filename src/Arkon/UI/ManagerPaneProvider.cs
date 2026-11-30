using System;
using System.Windows;
using Autodesk.Revit.UI;

namespace Arkon.UI
{
    /// <summary>Hands the Arkon page to Revit as a dockable pane, docked on the right and closed by default.</summary>
    internal sealed class ManagerPaneProvider : IDockablePaneProvider
    {
        private readonly FrameworkElement _page;

        public ManagerPaneProvider(FrameworkElement page)
        {
            _page = page ?? throw new ArgumentNullException(nameof(page));
        }

        public void SetupDockablePane(DockablePaneProviderData data)
        {
            data.FrameworkElement = _page;
            data.InitialState = new DockablePaneState { DockPosition = DockPosition.Right };
            data.VisibleByDefault = false;
        }
    }
}
