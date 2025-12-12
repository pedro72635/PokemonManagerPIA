using Pokemon_Core.Entities;
using Pokemon_Core.Interfaces;
using Pokemon_Infrastructure.Services;
using System.Collections.Generic;
using System.Threading.Tasks;

namespace Pokemon_Infrastructure.Repositories
{
    /// <summary>
    /// Implementación del patrón Repository Híbrido.
    /// - CUMPLE REQUISITO: Principio Open/Close (Abierto a extensión, cerrado a modificación).
    /// - Permite alternar dinámicamente entre Almacenamiento en Memoria y SQL Database 
    ///   sin que el cliente (API/UI) necesite cambiar su código.
    /// </summary>
    public class HybridPokemonRepository : IRepository<Pokemon>
    {
        private readonly MemoryRepository _memoryRepo;
        private readonly SqlRepository _sqlRepo;
        private readonly PersistenceService _persistenceService;

        public HybridPokemonRepository(MemoryRepository memoryRepo, SqlRepository sqlRepo, PersistenceService persistenceService)
        {
            _memoryRepo = memoryRepo;
            _sqlRepo = sqlRepo;
            _persistenceService = persistenceService;
        }

        // Delega la operación al repositorio activo según la configuración global
        public Task<IEnumerable<Pokemon>> GetAllAsync()
        {
            return _persistenceService.UseDatabase ? _sqlRepo.GetAllAsync() : _memoryRepo.GetAllAsync();
        }

        public Task<Pokemon?> GetByIdAsync(int id)
        {
            return _persistenceService.UseDatabase ? _sqlRepo.GetByIdAsync(id) : _memoryRepo.GetByIdAsync(id);
        }

        public Task AddAsync(Pokemon entity)
        {
            return _persistenceService.UseDatabase ? _sqlRepo.AddAsync(entity) : _memoryRepo.AddAsync(entity);
        }

        public Task UpdateAsync(Pokemon entity)
        {
            return _persistenceService.UseDatabase ? _sqlRepo.UpdateAsync(entity) : _memoryRepo.UpdateAsync(entity);
        }

        public Task DeleteAsync(int id)
        {
            return _persistenceService.UseDatabase ? _sqlRepo.DeleteAsync(id) : _memoryRepo.DeleteAsync(id);
        }
    }
}
