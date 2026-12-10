using System.Linq;
using Velosiped;

namespace Velosiped
{
    public partial class Orders
    {
        // Формирует строку состава заказа вида: "А112Т4 (2 шт.), G843H5 (2 шт.)"
        public string OrderArticlesSummary
        {
            get
            {
                if (OrderItems == null || OrderItems.Count == 0)
                    return $"Заказ №{OrderId} (нет позиций)";

                var items = OrderItems.Select(oi =>
                oi.Products != null
                ? $"{oi.Products.Article} ({oi.Quantity} шт.)"
                : $"ID:{oi.ProductId} ({oi.Quantity} шт.)");

                return string.Join(", ", items);
            }
        }

        public string OrderDateFormatted => OrderDate.ToString("dd.MM.yyyy");
        public string DeliveryDateFormatted => DeliveryDate.ToString("dd.MM.yyyy");
    }
}
