using System;
using System.Collections.ObjectModel;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Windows;
using System.Windows.Input;
using Arkon.Core;

namespace Arkon.UI
{
    /// <summary>State and actions of the Arkon panel.</summary>
    public sealed class ManagerViewModel : ObservableObject
    {
        private string _search = "";
        private string _newProfileName = "";
        private string _status = "";
        private bool _isEmpty = true;

        public ManagerViewModel()
        {
            ShowAllCommand = new RelayCommand(_ => ShowAll());
            HideAllCommand = new RelayCommand(_ => HideAll(), _ => Groups.Count > 0);
            RefreshCommand = new RelayCommand(_ => Refresh());
            SaveProfileCommand = new RelayCommand(_ => SaveProfile(), _ => !string.IsNullOrWhiteSpace(NewProfileName));
            ApplyProfileCommand = new RelayCommand(p => ApplyProfile(p as string));
            DeleteProfileCommand = new RelayCommand(p => DeleteProfile(p as string));
            OpenLogCommand = new RelayCommand(_ => OpenLogFolder());

            ArkonRuntime.SnapshotChanged += (_, _) => Rebuild();
            ArkonRuntime.Session.Changed += (_, _) => SyncFromSession();
            Rebuild();
        }

        public ObservableCollection<GroupViewModel> Groups { get; } = new ObservableCollection<GroupViewModel>();
        public ObservableCollection<ProfileViewModel> Profiles { get; } = new ObservableCollection<ProfileViewModel>();

        public ICommand ShowAllCommand { get; }
        public ICommand HideAllCommand { get; }
        public ICommand RefreshCommand { get; }
        public ICommand SaveProfileCommand { get; }
        public ICommand ApplyProfileCommand { get; }
        public ICommand DeleteProfileCommand { get; }
        public ICommand OpenLogCommand { get; }

        public string Search
        {
            get => _search;
            set
            {
                if (Set(ref _search, value ?? "")) ApplyFilter();
            }
        }

        public string NewProfileName
        {
            get => _newProfileName;
            set
            {
                if (Set(ref _newProfileName, value ?? "")) CommandManager.InvalidateRequerySuggested();
            }
        }

        public string Status
        {
            get => _status;
            private set => Set(ref _status, value);
        }

        public bool IsEmpty
        {
            get => _isEmpty;
            private set => Set(ref _isEmpty, value);
        }

        public bool HasProfiles => Profiles.Count > 0;

        public string ActiveProfileText
        {
            get
            {
                var session = ArkonRuntime.Session;
                // Only count items on the ribbon now; keys of plugins that did not load are kept but not shown.
                var hiddenCount = ArkonRuntime.Snapshot.Groups
                    .SelectMany(g => g.Panels.Select(p => p.Key).Prepend(g.Key))
                    .Count(session.IsHidden);
                var hiddenText = hiddenCount == 0 ? "tudo visível" : $"{hiddenCount} item(ns) oculto(s)";
                if (session.ActiveProfile is null) return "Sem perfil · " + hiddenText;
                var modified = session.IsActiveProfileModified ? " (alterado)" : "";
                return $"Perfil: {session.ActiveProfile}{modified} · {hiddenText}";
            }
        }

        private void Rebuild()
        {
            var session = ArkonRuntime.Session;
            Groups.Clear();
            foreach (var group in ArkonRuntime.Snapshot.Groups)
            {
                Groups.Add(new GroupViewModel(group, session.IsHidden, OnToggle));
            }
            IsEmpty = Groups.Count == 0;
            // "Ocultar tudo" depends on the list; without this the button can stay greyed out after a scan.
            CommandManager.InvalidateRequerySuggested();
            ApplyFilter();
            RefreshProfiles();
        }

        private void SyncFromSession()
        {
            var session = ArkonRuntime.Session;
            foreach (var group in Groups) group.Sync(session.IsHidden);
            RefreshProfiles();
            if (!session.LastSaveSucceeded)
            {
                Status = "Atenção: não foi possível salvar a configuração. Veja o log.";
            }
        }

        private void RefreshProfiles()
        {
            var session = ArkonRuntime.Session;
            Profiles.Clear();
            foreach (var name in session.ProfileNames)
            {
                var isActive = string.Equals(name, session.ActiveProfile, StringComparison.OrdinalIgnoreCase);
                Profiles.Add(new ProfileViewModel(name, isActive, isActive && session.IsActiveProfileModified));
            }
            OnPropertyChanged(nameof(HasProfiles));
            OnPropertyChanged(nameof(ActiveProfileText));
        }

        private void ApplyFilter()
        {
            var filter = Search.Trim();
            foreach (var group in Groups) group.ApplyFilter(filter);
        }

        private void OnToggle(string key, bool shown)
        {
            Run(() =>
            {
                ArkonRuntime.Session.SetHidden(key, !shown);
                ArkonRuntime.RequestApply();
            });
        }

        private void ShowAll()
        {
            Run(() =>
            {
                ArkonRuntime.Session.ShowAll();
                ArkonRuntime.RequestApply();
                SetStatus("Todas as abas e painéis de plugins estão visíveis.");
            });
        }

        private void HideAll()
        {
            Run(() =>
            {
                ArkonRuntime.Session.HideAll(ArkonRuntime.Snapshot);
                ArkonRuntime.RequestApply();
                SetStatus("Todas as abas e painéis de plugins foram ocultados.");
            });
        }

        private void Refresh()
        {
            Run(() =>
            {
                ArkonRuntime.RequestRefresh();
                SetStatus("Lista atualizada.");
            });
        }

        private void SaveProfile()
        {
            Run(() =>
            {
                var name = NewProfileName.Trim();
                switch (ArkonRuntime.Session.SaveProfile(name))
                {
                    case ProfileSaveResult.Created:
                        NewProfileName = "";
                        SetStatus($"Perfil \"{name}\" criado.");
                        break;
                    case ProfileSaveResult.Updated:
                        NewProfileName = "";
                        SetStatus($"Perfil \"{name}\" atualizado.");
                        break;
                    default:
                        Status = $"Nome inválido. Use de 1 a {ArkonSession.MaxProfileNameLength} caracteres.";
                        break;
                }
            });
        }

        private void ApplyProfile(string? name)
        {
            if (string.IsNullOrWhiteSpace(name)) return;
            Run(() =>
            {
                if (ArkonRuntime.Session.ApplyProfile(name))
                {
                    ArkonRuntime.RequestApply();
                    SetStatus($"Perfil \"{name}\" aplicado.");
                }
                else
                {
                    Status = $"O perfil \"{name}\" não existe mais.";
                    RefreshProfiles();
                }
            });
        }

        private void DeleteProfile(string? name)
        {
            if (string.IsNullOrWhiteSpace(name)) return;
            var answer = MessageBox.Show(
                $"Excluir o perfil \"{name}\"?\n\nAs abas e painéis continuam como estão agora.",
                "Arkon", MessageBoxButton.YesNo, MessageBoxImage.Question, MessageBoxResult.No);
            if (answer != MessageBoxResult.Yes) return;

            Run(() =>
            {
                if (ArkonRuntime.Session.DeleteProfile(name)) SetStatus($"Perfil \"{name}\" excluído.");
            });
        }

        private void OpenLogFolder()
        {
            Run(() =>
            {
                var folder = Path.GetDirectoryName(ArkonLog.FilePath ?? "") ?? ArkonRuntime.DataDirectory;
                if (string.IsNullOrEmpty(folder)) folder = ArkonRuntime.DataDirectory;
                Directory.CreateDirectory(folder);
                Process.Start(new ProcessStartInfo { FileName = folder, UseShellExecute = true });
            });
        }

        /// <summary>Sets a status message, unless the last save failed (that warning wins).</summary>
        private void SetStatus(string message)
        {
            Status = ArkonRuntime.Session.LastSaveSucceeded
                ? message
                : "Atenção: não foi possível salvar a configuração. Veja o log.";
        }

        /// <summary>Runs a UI action; an error is logged and shown, never thrown into Revit.</summary>
        private void Run(Action action)
        {
            try
            {
                action();
            }
            catch (Exception ex)
            {
                ArkonLog.Error("Erro no painel do Arkon.", ex);
                Status = "Erro: " + ex.Message;
            }
        }
    }
}
