using System;
using Arkon.Core;
using Autodesk.Revit.UI;

namespace Arkon
{
    /// <summary>Revit entry point, declared in Arkon.addin.</summary>
    public sealed class App : IExternalApplication
    {
        public Result OnStartup(UIControlledApplication application)
        {
            try
            {
                ArkonRuntime.Initialize(application);
                return Result.Succeeded;
            }
            catch (Exception ex)
            {
                ArkonLog.Error("Falha ao iniciar o Arkon.", ex);
                return Result.Failed;
            }
        }

        public Result OnShutdown(UIControlledApplication application)
        {
            try
            {
                ArkonRuntime.Shutdown(application);
            }
            catch (Exception ex)
            {
                ArkonLog.Error("Falha ao encerrar o Arkon.", ex);
            }
            return Result.Succeeded;
        }
    }
}
