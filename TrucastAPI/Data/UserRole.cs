using System;
using System.Collections.Generic;

namespace TrueCastMobileAPI.Data;

public partial class UserRole
{
    public int Id { get; set; }

    public string Role { get; set; } = null!;

    public DateTime CreatedOn { get; set; }

    public virtual ICollection<LoginDetail> LoginDetails { get; set; } = new List<LoginDetail>();

    public virtual ICollection<UserDetail> UserDetails { get; set; } = new List<UserDetail>();
}
