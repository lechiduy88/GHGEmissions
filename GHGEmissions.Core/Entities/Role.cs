using System.Collections.Generic;

namespace GHGEmissions.Core.Entities;

/// <summary>
/// Role entity - represents roles (AspNetRoles)
/// Scaffolded from database GHGEmissions2
/// </summary>
public partial class Role
{
    public int Id { get; set; }

    public string? Name { get; set; }

    // Navigation properties
    public virtual ICollection<User> Users { get; set; } = new List<User>();
}
