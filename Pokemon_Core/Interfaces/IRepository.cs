using System.Collections.Generic;
using System.Threading.Tasks;

namespace Pokemon_Core.Interfaces
{
    /// <summary>
    /// Interfaz Genérica para el patrón Repository.
    /// Define las operaciones CRUD básicas que deben implementar todos los repositorios.
    /// Facilita la Inyección de Dependencias y el desacoplamiento.
    /// </summary>
    public interface IRepository<T> where T : class
    {
        Task<IEnumerable<T>> GetAllAsync();
        Task<T?> GetByIdAsync(int id);
        Task AddAsync(T entity);
        Task UpdateAsync(T entity);
        Task DeleteAsync(int id);
    }
}
