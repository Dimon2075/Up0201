using System;
using System.Data.Entity;
using System.Diagnostics;
using System.Linq;
using System.Windows;
using System.Windows.Input;
using Velosiped;

namespace Velosiped.Views
{
    public partial class OrdersWindow : Window
    {
        public OrdersWindow()
        {
            InitializeComponent();
            UserFullNameText.Text = Session.DisplayName;
            UserRoleText.Text = $"Роль: {Session.RoleName}";
            AdminOrderButtonsPanel.Visibility = Session.IsAdmin ? Visibility.Visible : Visibility.Collapsed;

            LoadOrders();
        }

        public void LoadOrders()
        {
            try
            {
                using (var db = new StroyMaterialyEntities())
                {
                    var orders = db.Orders
                        .Include(o => o.OrderStatuses)
                        .Include(o => o.PickupPoints)
                        .Include(o => o.Users)
                        .Include(o => o.OrderItems.Select(oi => oi.Products))
                        .OrderByDescending(o => o.OrderId)
                        .ToList();

                    OrdersListBox.ItemsSource = orders;
                }
            }
            catch (Exception ex)
            {
                Debug.WriteLine($"[LoadOrders Error] {ex}");
                MessageBox.Show($"Ошибка загрузки списка заказов:\n{ex.Message}",
                    "Ошибка базы данных", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        private void BackButton_Click(object sender, RoutedEventArgs e)
        {
            var catalog = new CatalogWindow();
            catalog.Show();
            Close();
        }

        private void LogoutButton_Click(object sender, RoutedEventArgs e)
        {
            Session.CurrentUser = null;
            var login = new LoginWindow();
            login.Show();
            Close();
        }

        private void AddOrderButton_Click(object sender, RoutedEventArgs e)
        {
            OrderEditWindow.OpenSingleInstance(null, this);
        }

        private void EditOrderButton_Click(object sender, RoutedEventArgs e)
        {
            OpenEditSelected();
        }

        private void OrdersListBox_MouseDoubleClick(object sender, MouseButtonEventArgs e)
        {
            if (Session.IsAdmin)
                OpenEditSelected();
        }

        private void OpenEditSelected()
        {
            if (OrdersListBox.SelectedItem is Orders selected)
            {
                OrderEditWindow.OpenSingleInstance(selected.OrderId, this);
            }
            else
            {
                MessageBox.Show("Выберите заказ из списка для редактирования.", "Предупреждение",
                    MessageBoxButton.OK, MessageBoxImage.Warning);
            }
        }

        private void DeleteOrderButton_Click(object sender, RoutedEventArgs e)
        {
            if (!(OrdersListBox.SelectedItem is Orders selected))
            {
                MessageBox.Show("Выберите заказ для удаления.", "Предупреждение",
                    MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

            var confirm = MessageBox.Show($"Удалить заказ №{selected.OrderId}?",
                "Подтверждение удаления", MessageBoxButton.YesNo, MessageBoxImage.Question);

            if (confirm != MessageBoxResult.Yes)
                return;

            try
            {
                using (var db = new StroyMaterialyEntities())
                {
                    var order = db.Orders.Find(selected.OrderId);
                    if (order != null)
                    {
                        db.Orders.Remove(order);
                        db.SaveChanges();
                    }
                }

                LoadOrders();
                MessageBox.Show("Заказ успешно удалён.", "Информация", MessageBoxButton.OK, MessageBoxImage.Information);
            }
            catch (Exception ex)
            {
                Debug.WriteLine($"[DeleteOrder Error] {ex}");
                MessageBox.Show($"Ошибка при удалении заказа:\n{ex.Message}",
                    "Ошибка", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }
    }
}
