using AppDemkaGPT.AppData;
using System;
using System.Collections.Generic;
using System.Data.Entity;
using System.Linq;
using System.Windows;
using System.Windows.Controls;

namespace AppDemkaGPT.Pages
{
    public partial class CartPage : Page
    {
        public static List<OrderItems> Items = new List<OrderItems>();

        public CartPage()
        {
            InitializeComponent();
            if (LoginPage.IsStaff)
            {
                CustomerPanel.Visibility = Visibility.Visible;
                try
                {
                    CustomerBox.ItemsSource = AppConnect.model01.Users.OrderBy(x => x.Surname).ToList();
                    CustomerBox.SelectedValue = LoginPage.CurrentUserId;
                }
                catch (Exception ex)
                {
                    AppConnect.Error("Не удалось загрузить клиентов. " + ex.GetBaseException().Message);
                }
            }
            Load();
        }

        private void Load()
        {
            ListItems.ItemsSource = Items;
            ListItems.Items.Refresh();
            TbSum.Text = Items.Count == 0 ? "Корзина пуста" :
                "Итого — " + Items.Sum(x => x.Sum).ToString("N2") + " ₽";
        }

        private void Change(int step)
        {
            if (LoginPage.CurrentUserId == 0)
                return;
            var item = ListItems.SelectedItem as OrderItems;
            if (item == null)
            {
                AppConnect.Error("Выберите позицию в корзине.");
                return;
            }
            if (step == 0)
                Items.Remove(item);
            else if (item.Quantity + step < 1 || item.Quantity + step > item.StockItems.Quantity)
                AppConnect.Error("Допустимо от 1 до " + item.StockItems.Quantity + " пар. Для удаления нажмите «Удалить позицию».");
            else
                item.Quantity += step;
            Load();
        }

        private void Plus_Click(object sender, RoutedEventArgs e)
        {
            Change(1);
        }

        private void Minus_Click(object sender, RoutedEventArgs e)
        {
            Change(-1);
        }

        private void Remove_Click(object sender, RoutedEventArgs e)
        {
            Change(0);
        }

        private void Back_Click(object sender, RoutedEventArgs e)
        {
            AppFrame.MainFrame.Navigate(new ObuvPage());
        }

        private void Cancel_Click(object sender, RoutedEventArgs e)
        {
            if (LoginPage.CurrentUserId != 0 && AppConnect.Confirm("Очистить корзину и вернуться в каталог?"))
            {
                Items.Clear();
                AppFrame.MainFrame.Navigate(new ObuvPage());
            }
        }

        private void Save_Click(object sender, RoutedEventArgs e)
        {
            if (LoginPage.CurrentUserId == 0)
                return;
            if (Items.Count == 0)
            {
                AppConnect.Error("Добавьте хотя бы одну пару из каталога.");
                return;
            }
            int client = LoginPage.CurrentUserId;
            if (LoginPage.IsStaff)
            {
                if (CustomerBox.SelectedValue == null)
                {
                    AppConnect.Error("Выберите клиента.");
                    return;
                }
                client = (int)CustomerBox.SelectedValue;
            }
            if (!AppConnect.Confirm("Оформить заказ? " + TbSum.Text))
                return;
            try
            {
                SaveOrder(client);
                Items.Clear();
                AppConnect.Refresh();
                MessageBox.Show("Заказ оформлен.", "Заказ", MessageBoxButton.OK, MessageBoxImage.Information);
                if (LoginPage.IsStaff)
                    AppFrame.MainFrame.Navigate(new OrdersPage());
                else
                    AppFrame.MainFrame.Navigate(new ObuvPage());
            }
            catch (Exception ex)
            {
                AppConnect.Error("Заказ не сохранён. " + ex.GetBaseException().Message);
            }
        }

        public static void SaveOrder(int client)
        {
            if (LoginPage.CurrentUserId == 0 || (!LoginPage.IsStaff && client != LoginPage.CurrentUserId) || Items.Count == 0)
                throw new InvalidOperationException("Проверьте клиента и корзину.");

            // Отдельный контекст нужен, чтобы повторно прочитать остатки перед списанием.
            using (var db = new ChudoObuvEntities())
            using (var transaction = db.Database.BeginTransaction(System.Data.IsolationLevel.Serializable))
            {
                var order = new Orders();
                order.OrderNumber = (db.Orders.Max(x => (int?)x.OrderNumber) ?? 0) + 1;
                order.OrderDate = DateTime.Now;
                order.UserId = client;
                foreach (var item in Items)
                {
                    var stock = db.StockItems.Find(item.StockItemId);
                    if (stock == null || item.Quantity < 1 || item.Quantity > stock.Quantity)
                        throw new InvalidOperationException("Остаток изменился. Удалите позицию и выберите размер заново.");
                    decimal price = stock.Products.PriceOn(order.OrderDate);
                    if (price != item.PricePerUnit)
                        throw new InvalidOperationException("Цена изменилась. Добавьте товар в корзину заново.");
                    stock.Quantity -= item.Quantity;
                    order.OrderItems.Add(new OrderItems { StockItemId = stock.Id,
                        Quantity = item.Quantity, PricePerUnit = price });
                }
                db.Orders.Add(order);
                db.SaveChanges();
                transaction.Commit();
            }
        }
    }
}
