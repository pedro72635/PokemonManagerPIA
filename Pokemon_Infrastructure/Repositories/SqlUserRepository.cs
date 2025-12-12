using Microsoft.EntityFrameworkCore;
using Pokemon_Core.Entities;
using Pokemon_Core.Interfaces;
using Pokemon_Infrastructure.Data;
using System.Threading.Tasks;

namespace Pokemon_Infrastructure.Repositories
{
    public class SqlUserRepository : IUserRepository
    {
        private readonly PokemonContext _context;

        public SqlUserRepository(PokemonContext context)
        {
            _context = context;
        }

        public async Task<User?> GetByUsernameAsync(string username)
        {
            return await _context.Users.FirstOrDefaultAsync(u => u.Username == username);
        }

        public async Task CreateUserAsync(User user)
        {
            _context.Users.Add(user);
            await _context.SaveChangesAsync();
        }
    }
}
