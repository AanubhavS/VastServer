using System;
using System.Collections.Generic;

namespace TrueCastMobileAPI.Data;

public partial class UsersOtp
{
    public int Id { get; set; }

    public string UserId { get; set; } = null!;

    public string Otp { get; set; } = null!;

    public DateTime GeneratedOn { get; set; }
	public int RoleId { get; set; }
}
