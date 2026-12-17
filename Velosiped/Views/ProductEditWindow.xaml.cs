using Microsoft.Win32;
using System;
using System.Diagnostics;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.IO;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media.Imaging;
using Velosiped;

namespace Velosiped.Views
{
    public partial class ProductEditWindow : Window
    {
        // Гарантия открытия не более одного окна редактирования/добавления одновременно
        private static ProductEditWindow _instance;

        private readonly int? _productId;
        private readonly CatalogWindow _ownerCatalog;
        private string _selectedSourceImagePath;
        private string _currentSavedPhotoName;

        private ProductEditWindow(int? productId, CatalogWindow ownerCatalog)
        {
            InitializeComponent();
            _productId = productId;
            _ownerCatalog = ownerCatalog;

            LoadDictionaries();
            LoadProductData();
        }

        // Единственная точка входа для открытия окна
        public static void OpenSingleInstance(int? productId, CatalogWindow ownerCatalog)
        {
            if (_instance != null)
            {
                MessageBox.Show("Окно добавления или редактирования товара уже открыто.",
                    "Внимание", MessageBoxButton.OK, MessageBoxImage.Information);
                if (_instance.WindowState == WindowState.Minimized)
                    _instance.WindowState = WindowState.Normal;
                _instance.Activate();
                return;
            }

            _instance = new ProductEditWindow(productId, ownerCatalog);
            _instance.Closed += (s, e) => _instance = null;
            _instance.Show();
        }

        private void LoadDictionaries()
        {
            try
            {
                using (var db = new StroyMaterialyEntities())
                {
                    CategoryComboBox.ItemsSource = db.Categories.OrderBy(c => c.CategoryName).ToList();
                    ManufacturerComboBox.ItemsSource = db.Manufacturers.OrderBy(m => m.ManufacturerName).ToList();
                    SupplierComboBox.ItemsSource = db.Suppliers.OrderBy(s => s.SupplierName).ToList();
                }
            }
            catch (Exception ex)
            {
                Debug.WriteLine($"[LoadDictionaries Error] {ex}");
                MessageBox.Show($"Ошибка загрузки справочников:\n{ex.Message}",
                    "Ошибка", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        private void LoadProductData()
        {
            if (_productId == null)
            {
                // Режим добавления: поле ID скрыто
                Title = "Добавление товара — СтройМатериалы";
                HeaderTextBlock.Text = "Добавление нового товара";
                IdPanel.Visibility = Visibility.Collapsed;
                SetPreviewImage(Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "picture.png"));
                return;
            }

            // Режим редактирования: ID отображается только для чтения
            Title = "Редактирование товара — СтройМатериалы";
            HeaderTextBlock.Text = "Редактирование товара";
            IdPanel.Visibility = Visibility.Visible;

            try
            {
                using (var db = new StroyMaterialyEntities())
                {
                    var product = db.Products.Find(_productId.Value);
                    if (product == null)
                    {
                        MessageBox.Show("Товар не найден в базе данных.", "Ошибка", MessageBoxButton.OK, MessageBoxImage.Error);
                        Close();
                        return;
                    }

                    IdTextBox.Text = product.ProductId.ToString();
                    ArticleTextBox.Text = product.Article;
                    NameTextBox.Text = product.ProductName;
                    CategoryComboBox.SelectedValue = product.CategoryId;
                    ManufacturerComboBox.SelectedValue = product.ManufacturerId;
                    SupplierComboBox.SelectedValue = product.SupplierId;
                    PriceTextBox.Text = product.Price.ToString("0.##");
                    StockTextBox.Text = product.StockQuantity.ToString();
                    DiscountTextBox.Text = product.Discount.ToString();
                    DescriptionTextBox.Text = product.Description;

                    _currentSavedPhotoName = product.Photo;
                    ProductImage.Source = product.PhotoImage;

                }
            }
            catch (Exception ex)
            {
                Debug.WriteLine($"[LoadProductData Error] {ex}");
                MessageBox.Show($"Ошибка загрузки данных товара:\n{ex.Message}",
                    "Ошибка", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        // Загрузка изображения без блокировки файла на диске
        private void SetPreviewImage(string path)
        {
            try
            {
                if (!File.Exists(path))
                    return;

                var bitmap = new BitmapImage();
                bitmap.BeginInit();
                bitmap.CacheOption = BitmapCacheOption.OnLoad;
                bitmap.UriSource = new Uri(path, UriKind.Absolute);
                bitmap.EndInit();
                ProductImage.Source = bitmap;
            }
            catch (Exception ex)
            {
                Debug.WriteLine($"[Image Preview Error] {ex}");
            }
        }

        private void SelectPhotoButton_Click(object sender, RoutedEventArgs e)
        {
            var dialog = new OpenFileDialog
            {
                Title = "Выберите изображение товара",
                Filter = "Изображения (*.jpg;*.jpeg;*.png)|*.jpg;*.jpeg;*.png"
            };

            if (dialog.ShowDialog() == true)
            {
                _selectedSourceImagePath = dialog.FileName;
                SetPreviewImage(_selectedSourceImagePath);
            }
        }

        // Изменение размера изображения (макс. 300x200 px) и сохранение в папку приложения
        private string SaveResizedImage(string sourcePath)
        {
            string imagesFolder = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "Images");
            if (!Directory.Exists(imagesFolder))
                Directory.CreateDirectory(imagesFolder);

            string newFileName = $"{Guid.NewGuid():N}.jpg";
            string destPath = Path.Combine(imagesFolder, newFileName);

            using (var srcImage = System.Drawing.Image.FromFile(sourcePath))
            {
                int maxW = 300;
                int maxH = 200;
                double ratio = Math.Min((double)maxW / srcImage.Width, (double)maxH / srcImage.Height);
                if (ratio > 1.0) ratio = 1.0; // Не растягиваем мелкие картинки

                int newW = Math.Max(1, (int)(srcImage.Width * ratio));
                int newH = Math.Max(1, (int)(srcImage.Height * ratio));

                using (var destBitmap = new Bitmap(newW, newH))
                using (var graphics = Graphics.FromImage(destBitmap))
                {
                    graphics.CompositingQuality = CompositingQuality.HighQuality;
                    graphics.InterpolationMode = InterpolationMode.HighQualityBicubic;
                    graphics.SmoothingMode = SmoothingMode.HighQuality;
                    graphics.DrawImage(srcImage, 0, 0, newW, newH);
                    destBitmap.Save(destPath, ImageFormat.Jpeg);
                }
            }

            return newFileName;
        }

        private void SaveButton_Click(object sender, RoutedEventArgs e)
        {
            // 1. Валидация введённых данных
            string article = ArticleTextBox.Text.Trim();
            string name = NameTextBox.Text.Trim();

            if (string.IsNullOrEmpty(article) || string.IsNullOrEmpty(name))
            {
                MessageBox.Show("Заполните все обязательные поля (Артикул, Наименование).",
                    "Ошибка валидации", MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

            if (CategoryComboBox.SelectedValue == null ||
                ManufacturerComboBox.SelectedValue == null ||
                SupplierComboBox.SelectedValue == null)
            {
                MessageBox.Show("Выберите категорию, производителя и поставщика из списка.",
                    "Ошибка валидации", MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

            if (!decimal.TryParse(PriceTextBox.Text.Replace('.', ','), out decimal price) || price < 0)
            {
                MessageBox.Show("Цена должна быть неотрицательным числом.",
                    "Ошибка валидации", MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

            if (!int.TryParse(StockTextBox.Text, out int stock) || stock < 0)
            {
                MessageBox.Show("Количество на складе не может быть отрицательным.",
                    "Ошибка валидации", MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

            if (!int.TryParse(DiscountTextBox.Text, out int discount) || discount < 0 || discount > 100)
            {
                MessageBox.Show("Скидка должна быть целым числом от 0 до 100%.",
                    "Ошибка валидации", MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

            try
            {
                using (var db = new StroyMaterialyEntities())
                {
                    // Проверка уникальности артикула
                    bool duplicateArticle = db.Products.Any(p => p.Article == article && p.ProductId != (_productId ?? 0));
                    if (duplicateArticle)
                    {
                        MessageBox.Show("Товар с таким артикулом уже существует в базе данных.",
                        "Ошибка валидации", MessageBoxButton.OK, MessageBoxImage.Warning);
                        return;
                    }
                    Products product;
                    if (_productId == null)
                    {
                        product = new Products();
                        db.Products.Add(product);
                    }
                    else
                    {
                        product = db.Products.Find(_productId.Value);
                        if (product == null) return;
                    }
                    product.Article = article;
                    product.ProductName = name;
                    product.CategoryId = (int)CategoryComboBox.SelectedValue;
                    product.ManufacturerId = (int)ManufacturerComboBox.SelectedValue;
                    product.SupplierId = (int)SupplierComboBox.SelectedValue;
                    product.Price = price;
                    product.StockQuantity = stock;
                    product.Discount = discount;
                    product.Description = string.IsNullOrWhiteSpace(DescriptionTextBox.Text)
                    ? null
                    : DescriptionTextBox.Text.Trim();
                    // Если выбрано новое фото — сохраняем его (300x200) и удаляем старое
                    if (!string.IsNullOrEmpty(_selectedSourceImagePath))
                    {
                        string oldPhotoName = _currentSavedPhotoName;
                        string newPhotoName = SaveResizedImage(_selectedSourceImagePath);
                        product.Photo = newPhotoName;
                        if (!string.IsNullOrWhiteSpace(oldPhotoName))
                        {
                            string oldPath = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "Images", oldPhotoName);
                            if (File.Exists(oldPath))
                            {
                                try { File.Delete(oldPath); } catch { }
                            }
                        }
                    }
                    db.SaveChanges();
                }
                _ownerCatalog?.LoadProducts();
                MessageBox.Show("Данные товара успешно сохранены.", "Успех", MessageBoxButton.OK, MessageBoxImage.Information);
                Close();
            }
            catch (Exception ex)
            {
                Debug.WriteLine($"[SaveProduct Error] {ex}");
                MessageBox.Show($"Ошибка при сохранении товара:\n{ex.Message}",
                "Ошибка базы данных", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }
        private void BackButton_Click(object sender, RoutedEventArgs e)
        {
            Close();
        }
    }
}