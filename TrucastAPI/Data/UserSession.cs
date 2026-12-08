using System;
using System.Collections.Generic;

namespace TrueCastMobileAPI.Data;

public partial class UserSession
{
    public int Id { get; set; }

    public string Email { get; set; } = null!;

    public string Username { get; set; } = null!;

    public DateTime LoginTime { get; set; }

    public DateTime? LogoutTime { get; set; }

    public string? Token { get; set; }
}
