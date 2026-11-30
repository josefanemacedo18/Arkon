using System;
using Arkon.Core;
using Autodesk.Revit.Attributes;
using Autodesk.Revit.DB;
using Autodesk.Revit.UI;

namespace Arkon
{
    /// <summary>Opens or closes the Arkon panel.</summary>
    [Transaction(TransactionMode.Manual)]
    public sealed class ToggleManagerCommand : IExternalCommand
    {
        public Result Execute(ExternalCommandData commandData, ref string message, ElementSet elements)
        {
            try
            {
                var uiApplication = commandData.Application;
                var pane = uiApplication.GetDockablePane(ArkonRuntime.PaneId);
                if (pane.IsShown())
                {
                    pane.Hide();
                }
                else
                {
                    ArkonRuntime.Refresh(uiApplication);
                    pane.Show();
                }
                return Result.Succeeded;
            }
            catch (Exception ex)
            {
                ArkonLog.Error("Falha ao abrir o painel do Arkon.", ex);
                message = "Não foi possível abrir o painel do Arkon: " + ex.Message;
                return Result.Failed;
            }
        }
    }

    /// <summary>Shows every plugin tab and panel again. Always reachable, as a way back.</summary>
    [Transaction(TransactionMode.Manual)]
    public sealed class ShowAllCommand : IExternalCommand
    {
        public Result Execute(ExternalCommandData commandData, ref string message, ElementSet elements)
        {
            try
            {
                ArkonRuntime.Session.ShowAll();
                ArkonRuntime.Refresh(commandData.Application);
                return Result.Succeeded;
            }
            catch (Exception ex)
            {
                ArkonLog.Error("Falha ao mostrar todos os plugins.", ex);
                message = "Não foi possível mostrar todos os plugins: " + ex.Message;
                return Result.Failed;
            }
        }
    }

    /// <summary>Keeps Arkon's buttons enabled even with no project open.</summary>
    public sealed class AlwaysAvailable : IExternalCommandAvailability
    {
        public bool IsCommandAvailable(UIApplication applicationData, CategorySet selectedCategories) => true;
    }
}
