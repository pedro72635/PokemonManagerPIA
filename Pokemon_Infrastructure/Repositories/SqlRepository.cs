using Microsoft.EntityFrameworkCore;
using Pokemon_Core.Entities;
using Pokemon_Core.Interfaces;
using Pokemon_Infrastructure.Data;
using System.Collections.Generic;
using System.Threading.Tasks;

namespace Pokemon_Infrastructure.Repositories
{
    public class SqlRepository : IRepository<Pokemon>
    {
        private readonly PokemonContext _context;

        public SqlRepository(PokemonContext context)
        {
            _context = context;
        }

        public async Task<IEnumerable<Pokemon>> GetAllAsync()
        {
            return await _context.Pokemons.ToListAsync();
        }

        public async Task<Pokemon?> GetByIdAsync(int id)
        {
            return await _context.Pokemons.FindAsync(id);
        }

        public async Task AddAsync(Pokemon entity)
        {
            await _context.Pokemons.AddAsync(entity);
            await _context.SaveChangesAsync();
        }

        public async Task UpdateAsync(Pokemon entity)
        {
            _context.Pokemons.Update(entity);
            await _context.SaveChangesAsync();
        }

        public async Task DeleteAsync(int id)
        {
            var entity = await _context.Pokemons.FindAsync(id);
            if (entity != null)
            {
                _context.Pokemons.Remove(entity);
                await _context.SaveChangesAsync();
            }
        }
    }
}
