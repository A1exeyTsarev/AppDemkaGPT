using AppDemkaGPT.AppData;
using System;
using System.Collections.Generic;
using System.Data.Entity;
using System.Linq;
using System.Windows;
using System.Windows.Controls;

namespace AppDemkaGPT.Pages
{
    public partial class ObuvPage : Page
    {
        private List<Products> products;

        public ObuvPage()
        {
            InitializeComponent();
            if (LoginPage.CurrentUserId == 0)
            {
                Tools.Visibility = Visibility.Collapsed;
                BtnCart.Visibility = Visibility.Collapsed;
                ListProduct.Focusable = false;
            }
            if (!LoginPage.IsStaff)
                BtnOrders.Visibility = Visibility.Collapsed;

            try
            {
                // За время оформления заказа остатки могли измениться на другом компьютере.
                AppConnect.Refresh();
                FilterBox.Items.Add("Все категории");
                foreach (var category in AppConnect.model01.Categories.OrderBy(x => x.CategoryName))
                    FilterBox.Items.Add(category.CategoryName);
                FilterBox.SelectedIndex = 0;
                SortBox.SelectedIndex = 0;
                products = AppConnect.model01.Products.Include("Manufacturers")
                    .Include("Subcategories.Categories").Include("StockItems.OrderItems.Orders")
                    .Include("StockItems.Sizes").OrderBy(x => x.Id).ToList();
                foreach (var item in CartPage.Items)
                    item.StockItems = AppConnect.model01.StockItems.Find(item.StockItemId);
                Load();
            }
            catch (Exception ex)
            {
                AppConnect.Error("Проверьте LocalDB и войдите заново. " + ex.GetBaseException().Message);
            }
        }

        private void Load()
        {
            var list = products.AsEnumerable();
            if (LoginPage.CurrentUserId != 0)
            {
                string search = SearchBox.Text.Trim().ToLower();
                list = list.Where(x => x.Name.ToLower().Contains(search) ||
                    (x.Description ?? "").ToLower().Contains(search));
                if (FilterBox.SelectedIndex > 0)
                    list = list.Where(x => x.Subcategories.Categories.CategoryName == (string)FilterBox.SelectedItem);
                if (SortBox.SelectedIndex == 1)
                    list = list.OrderBy(x => x.SalePrice);
                if (SortBox.SelectedIndex == 2)
                    list = list.OrderByDescending(x => x.SalePrice);
            }
            ListProduct.ItemsSource = list.ToList();
            TbCount.Text = "Моделей — " + ListProduct.Items.Count;
        }

        private void Change(object sender, RoutedEventArgs e)
        {
            if (products != null)
                Load();
        }

        private void Product_Click(object sender, SelectionChangedEventArgs e)
        {
            var product = ListProduct.SelectedItem as Products;
            if (product != null && LoginPage.CurrentUserId != 0)
                AppFrame.MainFrame.Navigate(new ProductInfoPage(product));
        }

        private void Cart_Click(object sender, RoutedEventArgs e)
        {
            if (LoginPage.CurrentUserId != 0)
                AppFrame.MainFrame.Navigate(new CartPage());
        }

        private void Orders_Click(object sender, RoutedEventArgs e)
        {
            if (LoginPage.IsStaff)
                AppFrame.MainFrame.Navigate(new OrdersPage());
        }

        private void Exit_Click(object sender, RoutedEventArgs e)
        {
            if (CartPage.Items.Count == 0 || AppConnect.Confirm("Выйти и очистить корзину?"))
                AppFrame.MainFrame.Navigate(new LoginPage());
        }
    }
}
