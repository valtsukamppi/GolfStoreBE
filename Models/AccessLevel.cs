using System;
using System.Collections.Generic;

namespace GolfStore.Models;

public partial class AccessLevel
{
    public int AccessLevelId { get; set; }

    public string AccessLevelName { get; set; } = null!;

    public string? Description { get; set; }

    public virtual ICollection<User> Users { get; set; } = new List<User>();
}
