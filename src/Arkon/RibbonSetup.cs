using Arkon.Core;
using Arkon.UI;
using Autodesk.Revit.UI;

namespace Arkon
{
    /// <summary>
    /// Arkon's own panel, placed on the native Add-Ins tab so Arkon adds no new tab of its own.
    /// It is never listed in Arkon and can never be hidden.
    /// </summary>
    internal static class RibbonSetup
    {
        public static void CreateArkonPanel(UIControlledApplication application)
        {
            var panel = application.CreateRibbonPanel(Tab.AddIns, RibbonRules.ArkonPanelName);
            var assemblyPath = typeof(RibbonSetup).Assembly.Location;

            var manager = new PushButtonData("ArkonManager", "Arkon", assemblyPath, typeof(ToggleManagerCommand).FullName)
            {
                AvailabilityClassName = typeof(AlwaysAvailable).FullName,
                ToolTip = "Abre ou fecha o painel do Arkon.",
                LongDescription = "Escolha quais abas e painéis de plugins aparecem na ribbon. " +
                                  "A mudança vale na hora, sem reiniciar o Revit. Abas nativas do Revit nunca são ocultadas.",
                LargeImage = Icons.Create(32, showAll: false),
                Image = Icons.Create(16, showAll: false),
            };

            var showAll = new PushButtonData("ArkonShowAll", "Mostrar\ntudo", assemblyPath, typeof(ShowAllCommand).FullName)
            {
                AvailabilityClassName = typeof(AlwaysAvailable).FullName,
                ToolTip = "Mostra de novo todas as abas e painéis de plugins.",
                LargeImage = Icons.Create(32, showAll: true),
                Image = Icons.Create(16, showAll: true),
            };

            panel.AddItem(manager);
            panel.AddItem(showAll);
        }
    }
}
