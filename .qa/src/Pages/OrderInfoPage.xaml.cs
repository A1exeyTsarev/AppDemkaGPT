using AppDemkaGPT.AppData;
using System;
using System.Collections.Generic;
using System.Data.Entity;
using System.Linq;
using System.Windows;
using System.Windows.Controls;

namespace AppDemkaGPT.Pages
{
    public partial class OrderInfoPage : Page
    {
        private int orderId;
        private DateTime savedDate;

        public OrderInfoPage(int id)
        {
            InitializeComponent();
            orderId = id;
            if (!LoginPage.IsAdmin)
                EditPanel.Visibility = Visibility.Collapsed;
            Load();
        }

        private void Load()
        {
            if (!LoginPage.IsStaff)
                return;
            try
            {
                var order = AppConnect.model01.Orders.Include("Users")
                    .Include("OrderItems.StockItems.Products.Manufacturers")
                    .Include("OrderItems.StockItems.Sizes").Single(x => x.Id == orderId);
                TbOrder.Text = "№ " + order.OrderNumber + " от " + order.OrderDate.ToString("dd.MM.yyyy") +
                    " · " + order.Users.FullName;
                savedDate = order.OrderDate.Date;
                OrderDate.SelectedDate = savedDate;
                ListItems.ItemsSource = order.OrderItems.ToList();
                TbSum.Text = "Итого — " + order.OrderItems.Sum(x => x.Sum).ToString("N2") + " ₽";
            }
            catch (Exception ex)
            {
                AppConnect.Error("Вернитесь к списку и проверьте заказ. " + ex.GetBaseException().Message);
            }
        }

        private void Back_Click(object sender, RoutedEventArgs e)
        {
            if (LoginPage.IsStaff)
                AppFrame.MainFrame.Navigate(new OrdersPage());
        }

        private void DateError(object sender, DatePickerDateValidationErrorEventArgs e)
        {
            OrderDate.SelectedDate = savedDate;
            AppConnect.Error("Введите существующую дату в формате ДД.ММ.ГГГГ.");
        }

        private void Date_Click(object sender, RoutedEventArgs e)
        {
            if (!LoginPage.IsAdmin)
                return;
            if (!OrderDate.SelectedDate.HasValue || OrderDate.SelectedDate < new DateTime(1753, 1, 1))
            {
                AppConnect.Error("Выберите дату начиная с 01.01.1753.");
                return;
            }
            if (OrderDate.SelectedDate != savedDate)
                Save(OrderDate.SelectedDate, null);
        }

        private void Delete_Click(object sender, RoutedEventArgs e)
        {
            if (!LoginPage.IsAdmin)
                return;
            var item = ListItems.SelectedItem as OrderItems;
            if (item == null)
            {
                AppConnect.Error("Выберите позицию для удаления.");
                return;
            }
            if (AppConnect.Confirm("Удалить позицию и вернуть пары на склад?"))
                Save(null, item.Id);
        }

        private void Save(DateTime? date, int? itemId)
        {
            try
            {
                Edit(orderId, date, itemId);
                AppConnect.Refresh();
                Load();
            }
            catch (Exception ex)
            {
                AppConnect.Error("Изменения не сохранены. " + ex.GetBaseException().Message);
            }
        }

        public static void Edit(int id, DateTime? date, int? itemId)
        {
            if (!LoginPage.IsAdmin)
                return;
            using (var db = new ChudoObuvEntities())
            using (var transaction = db.Database.BeginTransaction(System.Data.IsolationLevel.Serializable))
            {
                var order = db.Orders.Single(x => x.Id == id);
                if (date.HasValue)
                    order.OrderDate = date.Value.Date.Add(order.OrderDate.TimeOfDay);
                if (itemId.HasValue)
                {
                    if (order.OrderItems.Count == 1)
                        throw new InvalidOperationException("Для удаления последней позиции удалите заказ целиком.");
                    var item = order.OrderItems.Single(x => x.Id == itemId);
                    item.StockItems.Quantity += item.Quantity;
                    db.OrderItems.Remove(item);
                }
                db.SaveChanges();
                transaction.Commit();
            }
        }
    }
}
