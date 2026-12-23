using AppDemkaGPT.AppData;
using AppDemkaGPT.Pages;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Navigation;

namespace AppDemkaGPT
{
    public partial class MainWindow : Window
    {
        public MainWindow()
        {
            InitializeComponent();
            AppFrame.MainFrame = MainFrame;
            MainFrame.Navigate(new LoginPage());
        }

        private void Frame_Navigated(object sender, NavigationEventArgs e)
        {
            TbTitle.Text = ((Page)e.Content).Title;
            Title = "Чудо Обувь — " + TbTitle.Text;
            TbName.Text = LoginPage.CurrentUserName;
            TbRole.Text = LoginPage.CurrentRoleName;
            // После выхода нельзя вернуться к заказам клавишами Alt + Влево.
            while (MainFrame.CanGoBack)
                MainFrame.RemoveBackEntry();
        }
    }
}
