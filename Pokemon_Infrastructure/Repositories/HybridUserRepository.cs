using Pokemon_Core.Entities;
using Pokemon_Core.Interfaces;
using Pokemon_Infrastructure.Services;
using System.Threading.Tasks;

namespace Pokemon_Infrastructure.Repositories
{
    public class HybridUserRepository : IUserRepository
    {
        private readonly MemoryUserRepository _memoryRepo;
        private readonly SqlUserRepository _sqlRepo;
        private readonly PersistenceService _persistenceService;

        public HybridUserRepository(MemoryUserRepository memoryRepo, SqlUserRepository sqlRepo, PersistenceService persistenceService)
        {
            _memoryRepo = memoryRepo;
            _sqlRepo = sqlRepo;
            _persistenceService = persistenceService;
        }

        public async Task<User?> GetByUsernameAsync(string username)
        {
            if (_persistenceService.UseDatabase)
            {
                try
                {
                    return await _sqlRepo.GetByUsernameAsync(username);
                }
                catch (Exception) // Capture connection errors (MySqlException) or others
                {
                    // Fallback to memory if DB is down
                    _persistenceService.IsDatabaseOnline = false;
                    return await _memoryRepo.GetByUsernameAsync(username);
                }
            }
            return await _memoryRepo.GetByUsernameAsync(username);
        }

        public Task CreateUserAsync(User user)
        {
            return _persistenceService.UseDatabase ? _sqlRepo.CreateUserAsync(user) : _memoryRepo.CreateUserAsync(user);
        }
    }
}
