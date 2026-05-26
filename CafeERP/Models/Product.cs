using System;
using System.Collections.Generic;

namespace CafeERP.Models;

public partial class Product
{
    public int ProductId { get; set; }

    public int? CategoryId { get; set; }

    public int? SupplierId { get; set; }

    public string ProductName { get; set; } = null!;

    public decimal Price { get; set; }

    public decimal Cost { get; set; }

    public int StockQuantity { get; set; }

    public bool? IsActive { get; set; }

    public virtual Category? Category { get; set; }

    public virtual ICollection<OrderDetail> OrderDetails { get; set; } = new List<OrderDetail>();

    public virtual Supplier? Supplier { get; set; }

    public string? ProductImageUrl { get; set; } 
    public string DefaultImageUrl
    {
        get
        {
            if (string.IsNullOrEmpty(ProductImageUrl))
            {
               
                int randomIndex = new Random().Next(1, 6); 
                return $"/Images/icons/coffee-icon-{randomIndex}.png";
            }
            return $"/Images/{ProductImageUrl}";
        }
    }
}
