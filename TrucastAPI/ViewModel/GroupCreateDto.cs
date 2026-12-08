namespace TrueCastMobileAPI.ViewModel
{
    public class GroupCreateDto
    {
        public string Name { get; set; } = null!;
        public string? Description { get; set; }
        public string UserId { get; set; } = null!;
    }
    public class GroupUpdateDto
    {
        public int Id { get; set; }  // <-- Add ID inside DTO
        public string Name { get; set; } = null!;
        public string? Description { get; set; }
        public string UserId { get; set; } = null!;
    }
    public class AddChannelToGroupDto
    {
        public int GroupId { get; set; }
        public List<ChannelStartupDto> Channels { get; set; }

    }
    public class ChannelStartupDto
    {
        public int ChannelId { get; set; }
    }
    public class SetStartupDto
    {
        public int GroupId { get; set; }
        public int ChannelId { get; set; }
    }
    public class GroupResponseDto
    {
        public int Id { get; set; }
        public string Name { get; set; }
        public string? Description { get; set; }
        public string? Icon { get; set; }
        public DateTime CreatedAt { get; set; }
    }
    public class GroupWithChannelsDto
    {
        public int Id { get; set; }
        public string Name { get; set; }
        public bool Is_Startup { get; set; }
        public List<int> ChannelIds { get; set; }
    }
    public class GroupDeleteDto
    {
        public int Id { get; set; }
        public string UserId { get; set; } = null!;
    }
    public class RemoveChannelDto
    {
        public int GroupId { get; set; }
        public int ChannelId { get; set; }
    }
}
