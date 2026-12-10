using System;
using System.Collections.Generic;
using System.Data.Entity;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using Velosiped;

namespace Velosiped.Views
{
    public partial class CatalogWindow : Window
    {
        private List<Products> _allProducts = new List<Products>();

        public CatalogWindow()
        {
            InitializeComponent();
            ConfigureRoleAccess();
            LoadProducts();
        }

        // Настройка видимости элементов в зависимости от роли пользователя
        private void ConfigureRoleAccess()
        {
            UserFullNameText.Text = Session.DisplayName;
            UserRoleText.Text = $"Роль: {Session.RoleName}";

            // Поиск, сортировка и фильтрация доступны только Менеджеру и Администратору
            if (Session.IsManager || Session.IsAdmin)
            {
                FilterPanel.Visibility = Visibility.Visible;
                OrdersButton.Visibility = Visibility.Visible;
            }
            else
            {
                FilterPanel.Visibility = Visibility.Collapsed;
                OrdersButton.Visibility = Visibility.Collapsed;
            }

            // Добавление, редактирование и удаление товаров — только Администратор
            AdminButtonsPanel.Visibility = Session.IsAdmin ? Visibility.Visible : Visibility.Collapsed;
        }

        // Загрузка товаров из БД с подгрузкой справочников
        public void LoadProducts()
        {
            try
            {
                using (var db = new VelosipedEntities())
                {
                    _allProducts = db.Products
                        .Include(p => p.Categories)
                        .Include(p => p.Manufacturers)
                        .Include(p => p.Suppliers)
                        .ToList();
                }

                ApplyFiltersAndSort();
            }
            catch (Exception ex)
            {
                Debug.WriteLine($"[LoadProducts Error] {ex}");
                MessageBox.Show($"Не удалось загрузить список товаров:\n{ex.Message}",
                    "Ошибка базы данных", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        // Фильтрация, поиск и сортировка в реальном времени
        private void ApplyFiltersAndSort()
        {
            if (_allProducts == null || ProductsListBox == null)
                return;

            IEnumerable<Products> query = _allProducts;

            // 1. Поиск по всем текстовым полям (только для Менеджера и Администратора)
            if (FilterPanel.Visibility == Visibility.Visible && !string.IsNullOrWhiteSpace(SearchTextBox.Text))
            {
                string search = SearchTextBox.Text.Trim().ToLower();
                query = query.Where(p =>
                    (p.Article != null && p.Article.ToLower().Contains(search)) ||
                    (p.ProductName != null && p.ProductName.ToLower().Contains(search)) ||
                    (p.Description != null && p.Description.ToLower().Contains(search)) ||
                    (p.Categories != null && p.Categories.CategoryName.ToLower().Contains(search)) ||
                    (p.Manufacturers != null && p.Manufacturers.ManufacturerName.ToLower().Contains(search)) ||
                    (p.Suppliers != null && p.Suppliers.SupplierName.ToLower().Contains(search)));
            }

            // 2. Фильтрация по диапазонам скидки
            if (FilterPanel.Visibility == Visibility.Visible && DiscountFilterComboBox.SelectedIndex > 0)
            {
                switch (DiscountFilterComboBox.SelectedIndex)
                {
                    case 1: // 0-11,99%
                        query = query.Where(p => p.Discount >= 0 && p.Discount < 12);
                        break;
                    case 2: // 12-18,99%
                        query = query.Where(p => p.Discount >= 12 && p.Discount < 19);
                        break;
                    case 3: // 19% и более
                        query = query.Where(p => p.Discount >= 19);
                        break;
                }
            }

            // 3. Сортировка
            if (FilterPanel.Visibility == Visibility.Visible && SortComboBox.SelectedIndex > 0)
            {
                switch (SortComboBox.SelectedIndex)
                {
                    case 1: query = query.OrderBy(p => p.StockQuantity); break;
                    case 2: query = query.OrderByDescending(p => p.StockQuantity); break;
                    case 3: query = query.OrderBy(p => p.FinalPrice); break;
                    case 4: query = query.OrderByDescending(p => p.FinalPrice); break;
                    case 5: query = query.OrderBy(p => p.Discount); break;
                    case 6: query = query.OrderByDescending(p => p.Discount); break;
                }
            }

            var result = query.ToList();
            ProductsListBox.ItemsSource = result;
            CountTextBlock.Text = $"Показано: {result.Count} из {_allProducts.Count}";
        }

        private void FilterControls_Changed(object sender, EventArgs e)
        {
            ApplyFiltersAndSort();
        }

        // Выход на экран авторизации
        private void LogoutButton_Click(object sender, RoutedEventArgs e)
        {
            Session.CurrentUser = null;
            var loginWindow = new LoginWindow();
            loginWindow.Show();
            Close();
        }

        // Открытие окна заказов
        private void OrdersButton_Click(object sender, RoutedEventArgs e)
        {
            var ordersWindow = new OrdersWindow();
            ordersWindow.Show();
            Close();
        }

        // Добавление товара (только Администратор)
        private void AddProductButton_Click(object sender, RoutedEventArgs e)
        {
            ProductEditWindow.OpenSingleInstance(null, this);
        }

        // Редактирование товара (только Администратор)
        private void EditProductButton_Click(object sender, RoutedEventArgs e)
        {
            OpenEditForSelected();
        }

        private void ProductsListBox_MouseDoubleClick(object sender, MouseButtonEventArgs e)
        {
            if (Session.IsAdmin)
                OpenEditForSelected();
        }

        private void OpenEditForSelected()
        {
            if (ProductsListBox.SelectedItem is Products selected)
            {
                ProductEditWindow.OpenSingleInstance(selected.ProductId, this);
            }
            else
            {
                MessageBox.Show("Выберите товар из списка для редактирования.", "Предупреждение",
                    MessageBoxButton.OK, MessageBoxImage.Warning);
            }
        }

        // Удаление товара (запрещено, если товар есть в заказе)
        private void DeleteProductButton_Click(object sender, RoutedEventArgs e)
        {
            if (!(ProductsListBox.SelectedItem is Products selected))
            {
                MessageBox.Show("Выберите товар из списка для удаления.", "Предупреждение",
                    MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

            try
            {
                using (var db = new VelosipedEntities())
                {
                    // Проверка наличия товара в заказах
                    bool isInOrder = db.OrderItems.Any(oi => oi.ProductId == selected.ProductId);
                    if (isInOrder)
                    {
                        MessageBox.Show(
                            $"Товар «{selected.ProductName}» (артикул {selected.Article}) нельзя удалить, так как он присутствует в одном или нескольких заказах.",
                            "Удаление запрещено", MessageBoxButton.OK, MessageBoxImage.Error);
                        return;
                    }

                    var confirm = MessageBox.Show(
                        $"Вы действительно хотите удалить товар «{selected.ProductName}»?",
                        "Подтверждение удаления", MessageBoxButton.YesNo, MessageBoxImage.Question);

                    if (confirm != MessageBoxResult.Yes)
                        return;

                    var productToDelete = db.Products.Find(selected.ProductId);
                    if (productToDelete != null)
                    {
                        string oldPhoto = productToDelete.Photo;
                        db.Products.Remove(productToDelete);
                        db.SaveChanges();

                        // Удаляем файл фото из папки приложения, если он был загружен
                        if (!string.IsNullOrWhiteSpace(oldPhoto))
                        {
                            string photoPath = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "Images", oldPhoto);
                            if (File.Exists(photoPath))
                            {
                                try { File.Delete(photoPath); } catch { /* файл может быть занят кэшем WPF */ }
                            }
                        }
                    }
                }

                LoadProducts();
                MessageBox.Show("Товар успешно удалён.", "Информация", MessageBoxButton.OK, MessageBoxImage.Information);
            }
            catch (Exception ex)
            {
                Debug.WriteLine($"[DeleteProduct Error] {ex}");
                MessageBox.Show($"Ошибка при удалении товара:\n{ex.Message}",
                    "Ошибка", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }
    }
}