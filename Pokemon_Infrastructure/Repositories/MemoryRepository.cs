using Pokemon_Core.Entities;
using Pokemon_Core.Interfaces;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;

namespace Pokemon_Infrastructure.Repositories
{
    public class MemoryRepository : IRepository<Pokemon>
    {
        // Static list to simulate persistence across requests if the service is transient/scoped 
        // but ideally this should be a Singleton service or the list should be in a Singleton wrapper.
        // For simplicity, we'll use a static list here.
        private static List<Pokemon> _pokemons = new List<Pokemon>();

        public Task<IEnumerable<Pokemon>> GetAllAsync()
        {
            return Task.FromResult((IEnumerable<Pokemon>)_pokemons);
        }

        public Task<Pokemon?> GetByIdAsync(int id)
        {
            var pokemon = _pokemons.FirstOrDefault(p => p.Id == id);
            return Task.FromResult(pokemon);
        }

        public Task AddAsync(Pokemon entity)
        {
            if (!_pokemons.Any(p => p.Id == entity.Id))
            {
                _pokemons.Add(entity);
            }
            return Task.CompletedTask;
        }

        public Task UpdateAsync(Pokemon entity)
        {
            var index = _pokemons.FindIndex(p => p.Id == entity.Id);
            if (index != -1)
            {
                _pokemons[index] = entity;
            }
            return Task.CompletedTask;
        }

        public Task DeleteAsync(int id)
        {
            var pokemon = _pokemons.FirstOrDefault(p => p.Id == id);
            if (pokemon != null)
            {
                _pokemons.Remove(pokemon);
            }
            return Task.CompletedTask;
        }
        
        // Helper to load initial data
        public void LoadData(IEnumerable<Pokemon> data)
        {
            _pokemons = data.ToList();
        }
    }
}
