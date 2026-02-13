using System;
using System.Collections.Generic;

namespace GHGEmissions.Infrastructure.Models;

public partial class Scope
{
    public int ScopeId { get; set; }

    public string ScopeName { get; set; } = null!;

    public string? Description { get; set; }

    public string? Icon { get; set; }

    public int DisplayOrder { get; set; }

    public DateTime CreatedAt { get; set; }

    public virtual ICollection<Category> Categories { get; set; } = new List<Category>();
}
