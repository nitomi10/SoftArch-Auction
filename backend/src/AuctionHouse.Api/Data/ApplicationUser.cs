using Microsoft.AspNetCore.Identity;

namespace AuctionHouse.Api.Data;

public class ApplicationUser : IdentityUser
{
    public string FullName { get; set; } = string.Empty;
}
