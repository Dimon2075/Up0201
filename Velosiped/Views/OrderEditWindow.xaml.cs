using System;
using System.Collections.ObjectModel;
using System.Data.Entity;
using System.Diagnostics;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using Velosiped;

namespace Velosiped.Views
{
    public partial class OrderEditWindow : Window
    {
        private static OrderEditWindow _instance;
        private readonly int? _orderId;
        private readonly OrdersWindow _ownerOrders;
        private readonly ObservableCollection<OrderItemRow> _items = new ObservableCollection<OrderItemRow>();

        public class OrderItemRow
        {
            public int ProductId { get; set; }
            public string Article { get; set; }
            public string ProductName { get; set; }
            public int Quantity { get; set; }
            public string DisplayText => $"{Article} — {ProductName} ({Quantity} шт.)";
        }

        private OrderEditWindow(int? orderId, OrdersWindow ownerOrders)
        {
            InitializeComponent();
            _orderId = orderId;
            _ownerOrders = ownerOrders;
            OrderItemsListBox.ItemsSource = _items;

            LoadDictionaries();
            LoadOrderData();
        }

        public static void OpenSingleInstance(int? orderId, OrdersWindow ownerOrders)
        {
            if (_instance != null)
            {
                MessageBox.Show("Окно редактирования заказа уже открыто.", "Внимание",
                    MessageBoxButton.OK, MessageBoxImage.Information);
                _instance.Activate();
                return;
            }

            _instance = new OrderEditWindow(orderId, ownerOrders);
            _instance.Closed += (s, e) => _instance = null;
            _instance.Show();
        }

        private void LoadDictionaries()
        {
            try
            {
                using (var db = new StroyMaterialyEntities())
                {
                    StatusComboBox.ItemsSource = db.OrderStatuses.ToList();
                    PickupPointComboBox.ItemsSource = db.PickupPoints.ToList();
                    ClientComboBox.ItemsSource = db.Users.OrderBy(u => u.FullName).ToList();
                    ProductComboBox.ItemsSource = db.Products.OrderBy(p => p.ProductName).ToList();
                }
            }
            catch (Exception ex)
            {
                Debug.WriteLine($"[OrderDictionaries Error] {ex}");
                MessageBox.Show($"Ошибка загрузки справочников:\n{ex.Message}", "Ошибка", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        private void LoadOrderData()
        {
            if (_orderId == null)
            {
                Title = "Добавление заказа — СтройМатериалы";
                HeaderTextBlock.Text = "Добавление нового заказа";
                IdPanel.Visibility = Visibility.Collapsed;
                OrderDatePicker.SelectedDate = DateTime.Today;
                DeliveryDatePicker.SelectedDate = DateTime.Today.AddDays(3);
                PickupCodeTextBox.Text = new Random().Next(100, 999).ToString();
                return;
            }

            Title = "Редактирование заказа — СтройМатериалы";
            HeaderTextBlock.Text = "Редактирование заказа";
            IdPanel.Visibility = Visibility.Visible;

            try
            {
                using (var db = new StroyMaterialyEntities())
                {
                    var order = db.Orders
                        .Include(o => o.OrderItems.Select(oi => oi.Products))
                        .FirstOrDefault(o => o.OrderId == _orderId.Value);

                    if (order == null) return;

                    IdTextBox.Text = order.OrderId.ToString();
                    StatusComboBox.SelectedValue = order.OrderStatusId;
                    PickupPointComboBox.SelectedValue = order.PickupPointId;
                    ClientComboBox.SelectedValue = order.UserId;
                    OrderDatePicker.SelectedDate = order.OrderDate;
                    DeliveryDatePicker.SelectedDate = order.DeliveryDate;
                    PickupCodeTextBox.Text = order.PickupCode.ToString();

                    _items.Clear();
                    foreach (var oi in order.OrderItems)
                    {
                        _items.Add(new OrderItemRow
                        {
                            ProductId = oi.ProductId,
                            Article = oi.Products.Article,
                            ProductName = oi.Products.ProductName,
                            Quantity = oi.Quantity
                        });
                    }
                }
            }
            catch (Exception ex)
            {
                Debug.WriteLine($"[LoadOrderData Error] {ex}");
                MessageBox.Show($"Ошибка загрузки заказа:\n{ex.Message}", "Ошибка", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        private void AddItemButton_Click(object sender, RoutedEventArgs e)
        {
            if (!(ProductComboBox.SelectedItem is Products selectedProduct))
            {
                MessageBox.Show("Выберите товар из списка.", "Предупреждение", MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

            if (!int.TryParse(ItemQuantityTextBox.Text, out int qty) || qty <= 0)
            {
                MessageBox.Show("Количество товара должно быть целым положительным числом.",
                    "Ошибка валидации", MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

            var existing = _items.FirstOrDefault(i => i.ProductId == selectedProduct.ProductId);
            if (existing != null)
            {
                existing.Quantity += qty;
                OrderItemsListBox.Items.Refresh();
            }
            else
            {
                _items.Add(new OrderItemRow
                {
                    ProductId = selectedProduct.ProductId,
                    Article = selectedProduct.Article,
                    ProductName = selectedProduct.ProductName,
                    Quantity = qty
                });
            }
        }

        private void RemoveItemButton_Click(object sender, RoutedEventArgs e)
        {
            if (sender is Button btn && btn.Tag is OrderItemRow row)
                _items.Remove(row);
        }

        private void SaveButton_Click(object sender, RoutedEventArgs e)
        {
            if (StatusComboBox.SelectedValue == null || PickupPointComboBox.SelectedValue == null || ClientComboBox.SelectedValue == null)
            {
                MessageBox.Show("Выберите статус, пункт выдачи и клиента.", "Ошибка валидации", MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

            if (OrderDatePicker.SelectedDate == null || DeliveryDatePicker.SelectedDate == null)
            {
                MessageBox.Show("Укажите дату заказа и дату доставки.", "Ошибка валидации", MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

            if (DeliveryDatePicker.SelectedDate < OrderDatePicker.SelectedDate)
            {
                MessageBox.Show("Дата доставки не может быть раньше даты заказа.", "Ошибка валидации", MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

            if (!int.TryParse(PickupCodeTextBox.Text, out int pickupCode) || pickupCode <= 0)
            {
                MessageBox.Show("Код получения должен быть положительным целым числом.", "Ошибка валидации", MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

            if (_items.Count == 0)
            {
                MessageBox.Show("Добавьте хотя бы один товар в состав заказа.", "Ошибка валидации", MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

            try
            {
                using (var db = new StroyMaterialyEntities())
                {
                    Orders order;
                    if (_orderId == null)
                    {
                        order = new Orders();
                        db.Orders.Add(order);
                    }
                    else
                    {
                        order = db.Orders.Include(o => o.OrderItems).FirstOrDefault(o => o.OrderId == _orderId.Value);
                        if (order == null) return;
                        db.OrderItems.RemoveRange(order.OrderItems);
                    }

                    order.OrderStatusId = (int)StatusComboBox.SelectedValue;
                    order.PickupPointId = (int)PickupPointComboBox.SelectedValue;
                    order.UserId = (int)ClientComboBox.SelectedValue;
                    order.OrderDate = OrderDatePicker.SelectedDate.Value;
                    order.DeliveryDate = DeliveryDatePicker.SelectedDate.Value;
                    order.PickupCode = pickupCode;

                    foreach (var row in _items)
                    {
                        order.OrderItems.Add(new OrderItems
                        {
                            ProductId = row.ProductId,
                            Quantity = row.Quantity
                        });
                    }

                    db.SaveChanges();
                }

                _ownerOrders?.LoadOrders();
                MessageBox.Show("Заказ успешно сохранён.", "Успех", MessageBoxButton.OK, MessageBoxImage.Information);
                Close();
            }
            catch (Exception ex)
            {
                Debug.WriteLine($"[SaveOrder Error] {ex}");
                MessageBox.Show($"Ошибка при сохранении заказа:\n{ex.Message}", "Ошибка базы данных", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        private void BackButton_Click(object sender, RoutedEventArgs e)
        {
            Close();
        }
    }
}
