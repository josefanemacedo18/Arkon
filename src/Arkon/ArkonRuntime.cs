using System;
using System.Collections.Concurrent;
using System.IO;
using Arkon.Core;
using Arkon.UI;
using Autodesk.Revit.DB.Events;
using Autodesk.Revit.UI;
using Autodesk.Revit.UI.Events;
using RevitApplication = Autodesk.Revit.ApplicationServices.Application;

namespace Arkon
{
    /// <summary>
    /// Holds Arkon's single instance of everything: saved state, ribbon controller, last ribbon scan,
    /// and the external event that runs ribbon changes inside Revit's API context.
    /// </summary>
    internal static class ArkonRuntime
    {
        public static readonly DockablePaneId PaneId = new DockablePaneId(new Guid("5e4cb90b-4c9c-4ae3-b7a6-b64a57e3bcde"));

        private static readonly ConcurrentQueue<Action<UIApplication>> Pending = new ConcurrentQueue<Action<UIApplication>>();
        private static UIControlledApplication? _application;
        private static ExternalEvent? _externalEvent;
        private static ManagerPage? _page;

        public static ArkonSession Session { get; private set; } = null!;

        public static RibbonController Ribbon { get; } = new RibbonController();

        /// <summary>The ribbon as found by the last scan.</summary>
        public static RibbonSnapshot Snapshot { get; private set; } = RibbonSnapshot.Empty;

        /// <summary>Raised on Revit's UI thread after each ribbon scan.</summary>
        public static event EventHandler? SnapshotChanged;

        public static string DataDirectory { get; } =
            Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "Arkon");

        public static void Initialize(UIControlledApplication application)
        {
            _application = application;
            ArkonLog.Initialize(Path.Combine(DataDirectory, "logs"));
            ArkonLog.Info($"Iniciando Arkon {typeof(ArkonRuntime).Assembly.GetName().Version}.");

            Session = ArkonSession.Load(new StateStore(Path.Combine(DataDirectory, "arkon-revit2027.json")));
            _externalEvent = ExternalEvent.Create(new PendingActionsHandler());

            RibbonSetup.CreateArkonPanel(application);

            _page = new ManagerPage(new ManagerViewModel());
            ThemeService.Apply(_page, UIThemeManager.CurrentTheme);
            application.RegisterDockablePane(PaneId, "Arkon", new ManagerPaneProvider(_page));

            application.ThemeChanged += OnThemeChanged;
            application.ControlledApplication.ApplicationInitialized += OnApplicationInitialized;
            application.ControlledApplication.DocumentOpened += OnDocumentOpened;
            application.Idling += OnFirstIdling;
            application.ViewActivated += OnViewActivated;
        }

        public static void Shutdown(UIControlledApplication application)
        {
            application.ThemeChanged -= OnThemeChanged;
            application.ControlledApplication.ApplicationInitialized -= OnApplicationInitialized;
            application.ControlledApplication.DocumentOpened -= OnDocumentOpened;
            application.Idling -= OnFirstIdling;
            application.ViewActivated -= OnViewActivated;
            _externalEvent?.Dispose();
            _externalEvent = null;
            ArkonLog.Info("Arkon encerrado.");
        }

        /// <summary>
        /// Scans the ribbon and applies the saved visibility. Must run in Revit's API context.
        /// </summary>
        public static void Refresh(UIApplication uiApplication)
        {
            try
            {
                Snapshot = Ribbon.Discover(uiApplication);
                Ribbon.Apply(Snapshot, Session.Hidden);
            }
            catch (Exception ex)
            {
                ArkonLog.Error("Falha ao ler ou aplicar a ribbon.", ex);
            }
            SnapshotChanged?.Invoke(null, EventArgs.Empty);
        }

        /// <summary>Applies the current visibility to the ribbon, from any UI handler.</summary>
        public static void RequestApply() => Enqueue(_ => Ribbon.Apply(Snapshot, Session.Hidden));

        /// <summary>Rescans the ribbon, from any UI handler.</summary>
        public static void RequestRefresh() => Enqueue(Refresh);

        private static void Enqueue(Action<UIApplication> action)
        {
            Pending.Enqueue(action);
            var result = _externalEvent?.Raise();
            if (result == ExternalEventRequest.Denied || result == ExternalEventRequest.TimedOut)
            {
                ArkonLog.Error($"O Revit recusou o pedido do Arkon ({result}). Ele será executado no próximo pedido.");
            }
        }

        private static void OnApplicationInitialized(object? sender, ApplicationInitializedEventArgs e)
        {
            if (sender is RevitApplication application) Refresh(new UIApplication(application));
        }

        private static void OnDocumentOpened(object? sender, DocumentOpenedEventArgs e)
        {
            // Some plugins build their ribbon only when the first document opens.
            var application = e.Document?.Application ?? sender as RevitApplication;
            if (application != null) Refresh(new UIApplication(application));
        }

        private static void OnFirstIdling(object? sender, IdlingEventArgs e)
        {
            // One more pass once Revit is idle, for plugins that finish their ribbon late.
            if (_application != null) _application.Idling -= OnFirstIdling;
            if (sender is UIApplication uiApplication) Refresh(uiApplication);
        }

        private static void OnViewActivated(object? sender, ViewActivatedEventArgs e)
        {
            // Switching between a project and a family can rebuild the ribbon; re-apply what is hidden.
            // Only items whose state differs are touched, so this is cheap.
            try
            {
                Ribbon.Apply(Snapshot, Session.Hidden);
            }
            catch (Exception ex)
            {
                ArkonLog.Error("Falha ao reaplicar a ribbon ao trocar de vista.", ex);
            }
        }

        private static void OnThemeChanged(object? sender, ThemeChangedEventArgs e)
        {
            if (_page != null) ThemeService.Apply(_page, UIThemeManager.CurrentTheme);
        }

        private sealed class PendingActionsHandler : IExternalEventHandler
        {
            public void Execute(UIApplication app)
            {
                while (Pending.TryDequeue(out var action))
                {
                    try
                    {
                        action(app);
                    }
                    catch (Exception ex)
                    {
                        ArkonLog.Error("Falha ao executar uma ação do Arkon.", ex);
                    }
                }
            }

            public string GetName() => "Arkon";
        }
    }
}
