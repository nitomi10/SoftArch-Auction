using AuctionHouse.Business.Dtos;
using AuctionHouse.Business.Entities;

namespace AuctionHouse.Business.Mapping;

public static class UserMappingExtensions
{
    public static UserDto ToUserDto(this ApplicationUser user) => new(user.Id, user.FullName, user.Email!);
}
