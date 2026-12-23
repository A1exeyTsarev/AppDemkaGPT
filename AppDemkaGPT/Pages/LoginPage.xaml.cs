using AppDemkaGPT.AppData;
using System;
using System.Collections.Generic;
using System.Data.Entity;
using System.Linq;
using System.Windows;
using System.Windows.Controls;

namespace AppDemkaGPT.Pages
{
    public partial class LoginPage : Page
    {
        public static int CurrentUserId;
        public static string CurrentUserName;
        public static string CurrentRoleName;
        public static bool IsAdmin => CurrentRoleName == "Администратор";
        public static bool IsStaff => IsAdmin || CurrentRoleName == "Менеджер";

        public LoginPage()
        {
            InitializeComponent();
            CurrentUserId = 0;
            CurrentUserName = "";
            CurrentRoleName = "";
            CartPage.Items.Clear();
            AppConnect.Refresh();
        }

        private void Login_Click(object sender, RoutedEventArgs e)
        {
            string login = TbLogin.Text.Trim();
            if (login == "")
            {
                AppConnect.Error("Введите логин или выберите вход гостя.");
                return;
            }

            try
            {
                var user = AppConnect.model01.Users.FirstOrDefault(x => x.Login == login);
                if (user == null)
                {
                    AppConnect.Error("Логин не найден. Проверьте написание и повторите вход.");
                    return;
                }
                CurrentUserId = user.Id;
                CurrentUserName = user.FullName;
                CurrentRoleName = user.Roles.RoleName;
                AppFrame.MainFrame.Navigate(new ObuvPage());
            }
            catch (Exception ex)
            {
                AppConnect.Error("Проверьте подключение к LocalDB. " + ex.GetBaseException().Message);
            }
        }

        private void Guest_Click(object sender, RoutedEventArgs e)
        {
            CurrentUserId = 0;
            CurrentUserName = "Гость";
            CurrentRoleName = "";
            AppFrame.MainFrame.Navigate(new ObuvPage());
        }
    }
}
