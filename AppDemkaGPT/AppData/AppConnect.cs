using System;
using System.IO;
using System.Linq;
using System.Windows;

namespace AppDemkaGPT.AppData
{
    public static class AppConnect
    {
        public static ChudoObuvEntities model01 = new ChudoObuvEntities();

        public static void Refresh()
        {
            model01.Dispose();
            model01 = new ChudoObuvEntities();
        }

        public static void Error(string text)
        {
            MessageBox.Show(text, "Ошибка", MessageBoxButton.OK, MessageBoxImage.Error);
        }

        public static bool Confirm(string text)
        {
            return MessageBox.Show(text, "Подтверждение", MessageBoxButton.YesNo,
                MessageBoxImage.Warning, MessageBoxResult.No) == MessageBoxResult.Yes;
        }
    }

    public partial class Users
    {
        public string FullName => (Surname + " " + FirstName + " " + Patronymic).Trim();
    }

    public partial class Products
    {
        public string ImagePath
        {
            get
            {
                string folder = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "Images");
                string path = Path.Combine(folder, (Image ?? "").Trim());
                return File.Exists(path) ? path : Path.Combine(folder, "picture.png");
            }
        }

        public string Caption => Manufacturers.ManufacturerName + " | " + Name;
        public int Total => StockItems.Sum(x => x.Quantity);
        public string QuantityText => Total > 5 ? "Много" : "Мало";
        public string RowColor => Total <= 3 ? "#FF8080" : "#FFFFFF";

        public decimal PriceOn(DateTime date)
        {
            // Верхняя граница не включается, чтобы учесть любое время последнего дня.
            DateTime end = new DateTime(date.Year, date.Month, 1);
            DateTime start = end.AddMonths(-1);
            bool ordered = StockItems.SelectMany(x => x.OrderItems)
                .Any(x => x.Orders.OrderDate >= start && x.Orders.OrderDate < end);
            return ordered ? Price : Math.Round(Price * 0.75m, 2, MidpointRounding.AwayFromZero);
        }

        public decimal SalePrice => PriceOn(DateTime.Today);
    }

    public partial class OrderItems
    {
        public decimal Sum => PricePerUnit * Quantity;
    }
}
