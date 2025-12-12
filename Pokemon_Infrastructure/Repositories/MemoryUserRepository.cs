using Pokemon_Core.Entities;
using Pokemon_Core.Interfaces;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using BCrypt.Net;

namespace Pokemon_Infrastructure.Repositories
{
    public class MemoryUserRepository : IUserRepository
    {
        private List<User> _users = new List<User>();

        public Task<User?> GetByUsernameAsync(string username)
        {
            var user = _users.FirstOrDefault(u => u.Username.ToLower() == username.ToLower());
            return Task.FromResult(user);
        }

        public Task CreateUserAsync(User user)
        {
            if (!_users.Any(u => u.Username.ToLower() == user.Username.ToLower()))
            {
                user.Id = _users.Count + 1;
                _users.Add(user);
            }
            return Task.CompletedTask;
        }

        public void SeedDefaults()
        {
            _users.Clear();
            // Semilla con Hashed Passwords (para que Login funcione con BCrypt)
            // Admin: "admin"
            // User: "user"
            _users.Add(new User { Id = 1, Username = "admin", Password = BCrypt.Net.BCrypt.HashPassword("admin"), Role = "Admin" });
            _users.Add(new User { Id = 2, Username = "user", Password = BCrypt.Net.BCrypt.HashPassword("user"), Role = "User" });
        }
    }
}
