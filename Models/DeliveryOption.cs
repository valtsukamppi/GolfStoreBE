using System;
using System.Collections.Generic;

namespace GolfStore.Models;

public partial class DeliveryOption
{
    public int DeliveryOptionId { get; set; }

    public string Name { get; set; } = null!;

    public decimal Cost { get; set; }

    public virtual ICollection<Order> Orders { get; set; } = new List<Order>();
}
