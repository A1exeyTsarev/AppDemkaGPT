using AppDemkaGPT.AppData;
using System;
using System.Collections.Generic;
using System.Data.Entity;
using System.Linq;
using System.Windows;
using System.Windows.Controls;

namespace AppDemkaGPT.Pages
{
    public partial class ProductInfoPage : Page
    {
        public ProductInfoPage(Products product)
        {
            InitializeComponent();
            DataContext = product;
            var sizes = product.StockItems.OrderBy(x => x.Sizes.SizeValue).ToList();
            TbSizes.Text = "Размерный ряд — " + string.Join(", ", sizes.Select(x => x.Sizes.SizeValue.ToString("0.#")));
            SizeBox.ItemsSource = sizes.Where(x => x.Quantity > 0).ToList();
            SizeBox.SelectedIndex = 0;
            TbAvailable.Text = "Доступные размеры";
            if (SizeBox.Items.Count == 0)
            {
                BuyPanel.Visibility = Visibility.Collapsed;
                TbAvailable.Text = "Сейчас нет в наличии";
            }
        }

        private void Add_Click(object sender, RoutedEventArgs e)
        {
            if (LoginPage.CurrentUserId == 0)
                return;
            var stock = SizeBox.SelectedItem as StockItems;
            if (stock == null)
            {
                AppConnect.Error("Выберите доступный размер.");
                return;
            }

            var item = CartPage.Items.FirstOrDefault(x => x.StockItemId == stock.Id);
            int available = stock.Quantity - (item == null ? 0 : item.Quantity);
            if (!int.TryParse(TbQuantity.Text, out int count) || count < 1 || count > available)
            {
                AppConnect.Error(available <= 0 ? "Все пары этого размера уже в корзине." :
                    "Введите целое количество пар от 1 до " + available + ".");
                return;
            }

            if (item == null)
                CartPage.Items.Add(new OrderItems { StockItems = stock, StockItemId = stock.Id,
                    Quantity = count, PricePerUnit = stock.Products.SalePrice });
            else
                item.Quantity += count;
            AppFrame.MainFrame.Navigate(new CartPage());
        }

        private void Back_Click(object sender, RoutedEventArgs e)
        {
            AppFrame.MainFrame.Navigate(new ObuvPage());
        }

        private void Cart_Click(object sender, RoutedEventArgs e)
        {
            if (LoginPage.CurrentUserId != 0)
                AppFrame.MainFrame.Navigate(new CartPage());
        }
    }
}
