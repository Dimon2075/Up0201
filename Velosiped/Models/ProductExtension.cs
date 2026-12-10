using System;
using System.IO;
using System.Linq;
using System.Windows.Media;
using System.Windows.Media.Imaging;

namespace Velosiped
{
    public partial class Products
    {
        public string CategoryAndName => $"{Categories?.CategoryName} | {ProductName}";

        public bool HasDiscount => Discount > 0;

        public decimal FinalPrice => HasDiscount
            ? Math.Round(Price * (100 - Discount) / 100m, 2)
            : Price;

        public string OldPriceText => HasDiscount ? $"{Price:N2} ₽" : string.Empty;

        public string FinalPriceText => $"{FinalPrice:N2} ₽";

        public string DiscountText => $"{Discount}%";

        // Готовый объект изображения для WPF Image.Source
        public ImageSource PhotoImage
        {
            get
            {
                string baseDir = AppDomain.CurrentDomain.BaseDirectory;
                string projectDir = Path.GetFullPath(Path.Combine(baseDir, @"..\..\"));

                string targetPath = FindExistingFile(
                    Path.Combine(baseDir, "Images"),
                    Path.Combine(projectDir, "Images"),
                    "picture.png");

                if (!string.IsNullOrWhiteSpace(Photo))
                {
                    string found = FindExistingFile(
                        Path.Combine(baseDir, "Images"),
                        Path.Combine(projectDir, "Images"),
                        Photo.Trim());

                    if (found != null)
                        targetPath = found;
                }

                if (targetPath == null || !File.Exists(targetPath))
                    return null;

                try
                {
                    var bitmap = new BitmapImage();
                    bitmap.BeginInit();
                    bitmap.CacheOption = BitmapCacheOption.OnLoad;
                    bitmap.UriSource = new Uri(targetPath, UriKind.Absolute);
                    bitmap.EndInit();
                    bitmap.Freeze();
                    return bitmap;
                }
                catch
                {
                    return null;
                }
            }
        }



        private static string FindExistingFile(string dir1, string dir2, string fileName)
        {
            string[] dirs = { dir1, dir2 };
            string[] extensions = { "", ".jpg", ".jpeg", ".png" };

            foreach (var dir in dirs)
            {
                if (!Directory.Exists(dir)) continue;
                foreach (var ext in extensions)
                {
                    string candidate = Path.Combine(dir, fileName + ext);
                    if (File.Exists(candidate))
                        return candidate;
                }
            }
            return null;
        }


        // Подсветка карточки по требованиям Варианта № 4:
        // остаток == 0 -> голубой (#ADD8E6); скидка > 17% -> #FFDEAD; иначе белый
        public Brush CardBackground
        {
            get
            {
                if (StockQuantity == 0)
                    return new SolidColorBrush((Color)ColorConverter.ConvertFromString("#ADD8E6"));
                if (Discount > 17)
                    return new SolidColorBrush((Color)ColorConverter.ConvertFromString("#FFDEAD"));
                return Brushes.White;
            }
        }

        public Brush CardForeground => Brushes.Black;

    }
}
