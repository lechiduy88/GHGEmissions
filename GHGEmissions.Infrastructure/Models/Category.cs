using System;
using System.Collections.Generic;

namespace GHGEmissions.Infrastructure.Models;

public partial class Category
{
    public int CategoryId { get; set; }

    public int ScopeId { get; set; }

    public string CategoryName { get; set; } = null!;

    public string? Description { get; set; }

    public string? Icon { get; set; }

    public int DisplayOrder { get; set; }

    public bool IsActive { get; set; }

    public DateTime CreatedAt { get; set; }

    public DateTime UpdatedAt { get; set; }

    public virtual ICollection<EmissionSource> EmissionSources { get; set; } = new List<EmissionSource>();

    public virtual Scope Scope { get; set; } = null!;
}
