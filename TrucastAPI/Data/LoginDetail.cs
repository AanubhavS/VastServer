using System;
using System.Collections.Generic;

namespace TrueCastMobileAPI.Data;

public partial class LoginDetail
{
    public string UserId { get; set; } = null!;

    public string? UserEmail { get; set; }

    public string Password { get; set; } = null!;

    public int UserRole { get; set; }

    public bool IsActive { get; set; }

    public bool IsTempLock { get; set; }

    public bool IsLock { get; set; }

    public bool IsDeleted { get; set; }

    public bool? IsVerified { get; set; }

    public virtual ICollection<UserDetail> UserDetails { get; set; } = new List<UserDetail>();

    public virtual UserRole UserRoleNavigation { get; set; } = null!;
}
