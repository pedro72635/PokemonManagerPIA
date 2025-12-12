using Pokemon_Core.Entities;
using System.Threading.Tasks;

namespace Pokemon_Core.Interfaces
{
    public interface IUserRepository
    {
        Task<User?> GetByUsernameAsync(string username);
        Task CreateUserAsync(User user);
    }
}
