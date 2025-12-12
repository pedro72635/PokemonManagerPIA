namespace Pokemon_Core.Entities
{
    public class User
    {
        public int Id { get; set; }
        public string Username { get; set; } = string.Empty;
        public string Password { get; set; } = string.Empty; // In real app, store Hash
        public string Role { get; set; } = "User"; // "Admin" or "User"
    }
}
