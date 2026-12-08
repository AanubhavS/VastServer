using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations.Schema;

namespace TrueCastMobileAPI.Data;

public partial class UserDetail
{
    public int Id { get; set; }

    public string UserId { get; set; } = null!;

    public string FirstName { get; set; } = null!;

    public string? UserEmail { get; set; }

    public string? PhoneNumber { get; set; }

    public string? Address { get; set; }

    public int UserRole { get; set; }

    public DateTime CreatedOn { get; set; }

    public string? CreatedBy { get; set; }

    public string? ProfilePic { get; set; }

    public bool IsActive { get; set; }

    public virtual LoginDetail User { get; set; } = null!;

    public virtual UserRole UserRoleNavigation { get; set; } = null!;

    [NotMapped]
    public bool? IsNotification { get; set; }
}
