using System.Windows.Controls;
using System.Windows.Input;

namespace Arkon.UI
{
    public partial class ManagerPage : Page
    {
        public ManagerPage(ManagerViewModel viewModel)
        {
            InitializeComponent();
            DataContext = viewModel;
        }

        private void ProfileNameBox_KeyDown(object sender, KeyEventArgs e)
        {
            if (e.Key != Key.Enter) return;
            if (DataContext is ManagerViewModel vm && vm.SaveProfileCommand.CanExecute(null))
            {
                vm.SaveProfileCommand.Execute(null);
            }
            e.Handled = true;
        }
    }
}
