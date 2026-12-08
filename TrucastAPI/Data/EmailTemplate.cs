using System;
using System.Collections.Generic;

namespace TrueCastMobileAPI.Data;

public partial class EmailTemplate
{
    public int Id { get; set; }

    public string Subject { get; set; } = null!;

    public string Body { get; set; } = null!;
}
