using AppDemkaGPT.AppData;
using System;
using System.Collections.Generic;
using System.Data.Entity;
using System.Linq;
using System.Windows;
using System.Windows.Controls;

namespace AppDemkaGPT.Pages
{
    public partial class OrdersPage : Page
    {
        public OrdersPage()
        {
            InitializeComponent();
            Load();
        }

        private void Load()
        {
            if (!LoginPage.IsStaff)
                return;
            try
            {
                ListOrders.ItemsSource = AppConnect.model01.Orders.Include("Users")
                    .OrderByDescending(x => x.OrderDate).ThenByDescending(x => x.Id).ToList();
            }
            catch (Exception ex)
            {
                AppConnect.Error("Проверьте подключение и откройте заказы снова. " + ex.GetBaseException().Message);
            }
        }

        private void Back_Click(object sender, RoutedEventArgs e)
        {
            AppFrame.MainFrame.Navigate(new ObuvPage());
        }

        private void Add_Click(object sender, RoutedEventArgs e)
        {
            if (LoginPage.IsStaff)
                AppFrame.MainFrame.Navigate(new ObuvPage());
        }

        private void Open_Click(object sender, RoutedEventArgs e)
        {
            if (!LoginPage.IsStaff)
                return;
            var order = ListOrders.SelectedItem as Orders;
            if (order == null)
                AppConnect.Error("Выберите заказ для просмотра.");
            else
                AppFrame.MainFrame.Navigate(new OrderInfoPage(order.Id));
        }

        private void Delete_Click(object sender, RoutedEventArgs e)
        {
            if (!LoginPage.IsStaff)
                return;
            var order = ListOrders.SelectedItem as Orders;
            if (order == null)
            {
                AppConnect.Error("Выберите заказ для удаления.");
                return;
            }
            if (!AppConnect.Confirm("Удалить заказ № " + order.OrderNumber + " и вернуть все пары на склад?"))
                return;
            try
            {
                Delete(order.Id);
                AppConnect.Refresh();
                Load();
            }
            catch (Exception ex)
            {
                AppConnect.Error("Не удалось удалить заказ. Обновите список. " + ex.GetBaseException().Message);
            }
        }

        public static void Delete(int id)
        {
            if (!LoginPage.IsStaff)
                return;
            using (var db = new ChudoObuvEntities())
            using (var transaction = db.Database.BeginTransaction(System.Data.IsolationLevel.Serializable))
            {
                var order = db.Orders.Single(x => x.Id == id);
                foreach (var item in order.OrderItems.ToList())
                {
                    item.StockItems.Quantity += item.Quantity;
                    db.OrderItems.Remove(item);
                }
                db.Orders.Remove(order);
                db.SaveChanges();
                transaction.Commit();
            }
        }
    }
}
