using System;
using System.Collections.Generic;

namespace GolfStore.Models;

public partial class Product
{
    public int ProductId { get; set; }

    public int UserId { get; set; }

    public string Title { get; set; } = null!;

    public string? Description { get; set; }

    public decimal Price { get; set; }

    public string? ImageUrl { get; set; }

    public DateTime ListingDate { get; set; }

    public int? BrandId { get; set; }

    public int? ModelId { get; set; }

    public int InventoryCount { get; set; }

    public virtual Brand? Brand { get; set; }

    public virtual Model? Model { get; set; }

    public virtual ICollection<OrderItem> OrderItems { get; set; } = new List<OrderItem>();

    public virtual User? User { get; set; } 
}
