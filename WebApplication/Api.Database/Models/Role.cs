namespace Api.Database.Models
{
    public sealed class Role
    {
        public string Id { get; set; }
        public string Name { get; set; }
        public string NormalizedName { get; set; }
    }

    public sealed class UserRole
    {
        public string UserId { get; set; }
        public string RoleId { get; set; }
        public Role Role { get; set; }
    }
}
