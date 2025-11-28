using System;
using System.Collections.Generic;

using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations.Schema;

namespace GolfStore.Models
{
    [Table("Brand")]
    public class Brand
    {
        public int BrandID { get; set; }
        public string Name { get; set; }

        public virtual ICollection<Model> Models { get; set; } = new List<Model>();
        public virtual ICollection<Product> Products { get; set; } = new List<Product>();
    }
}