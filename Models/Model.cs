using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations.Schema;

namespace GolfStore.Models
{
    [Table("Model")]
    public class Model
    {
        public int ModelID { get; set; }
        public int BrandID { get; set; }
        public string Name { get; set; } = null!;
        public virtual Brand? Brand { get; set; }
        public virtual ICollection<Product> Products { get; set; } = new List<Product>();
    }
}