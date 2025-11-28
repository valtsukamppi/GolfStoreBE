using System;
using System.Collections.Generic;

namespace GolfStore.Models;

public partial class Order
{
    public int OrderId { get; set; }

    public int BuyerId { get; set; }

    public DateTime OrderDate { get; set; }

    public string Status { get; set; } = null!;

    public int DeliveryOptionId { get; set; }

    public int PaymentMethodId { get; set; }

    public decimal TotalAmount { get; set; }

    public int? AddressId { get; set; }

    public virtual Address? Address { get; set; }

    public virtual User? Buyer { get; set; } 

    public virtual DeliveryOption? DeliveryOption { get; set; } 

    public virtual ICollection<OrderItem> OrderItems { get; set; } = new List<OrderItem>();

    public virtual PaymentMethod? PaymentMethod { get; set; } 
}
