using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Pokemon_Core.Entities;
using Pokemon_Core.Interfaces;
using System.IO;
using System.Collections.Generic;
using System.Linq;

namespace Pokemon_API.Controllers
{
    [Route("api/[controller]")]
    [ApiController]
    [Authorize] // Requisito: Autenticación requerida para acceder a los datos
    public class DataController : ControllerBase
    {
        private readonly IRepository<Pokemon> _repository;

        public DataController(IRepository<Pokemon> repository)
        {
            _repository = repository;
        }

        /// <summary>
        /// Obtiene lista paginada de Pokemon.
        /// Soporta búsqueda básica por término.
        /// </summary>
        [HttpGet]
        public async Task<ActionResult<IEnumerable<Pokemon>>> GetAll([FromQuery] int page = 1, [FromQuery] int pageSize = 30, [FromQuery] string? search = null)
        {
            var pokemons = await _repository.GetAllAsync();
            
            if (!string.IsNullOrWhiteSpace(search))
            {
                var term = search.Trim();
                bool isLegendarySearch = term.Equals("legendary", StringComparison.OrdinalIgnoreCase) || 
                                         term.Equals("legendario", StringComparison.OrdinalIgnoreCase) ||
                                         term.Equals("legendarios", StringComparison.OrdinalIgnoreCase);

                if (isLegendarySearch)
                {
                    pokemons = pokemons.Where(p => p.Legendary);
                }
                else
                {
                    pokemons = pokemons.Where(p => 
                        p.Name.Contains(term, StringComparison.OrdinalIgnoreCase) ||
                        p.Type1.Equals(term, StringComparison.OrdinalIgnoreCase) ||
                        p.Type2.Equals(term, StringComparison.OrdinalIgnoreCase) ||
                        p.Id.ToString() == term
                    );
                }
            }

            var pagedPokemons = pokemons.OrderBy(p => p.Id).Skip((page - 1) * pageSize).Take(pageSize).ToList();
            return Ok(pagedPokemons);
        }

        [HttpGet("{id}")]
        public async Task<ActionResult<Pokemon>> GetById(int id)
        {
            var pokemon = await _repository.GetByIdAsync(id);
            if (pokemon == null)
            {
                return NotFound();
            }
            return Ok(pokemon);
        }

        // Operaciones de Escritura (Protegidas por Rol Admin)

        [HttpPost]
        [Authorize(Roles = "Admin")]
        public async Task<ActionResult> Create(Pokemon pokemon)
        {
            await _repository.AddAsync(pokemon);
            return CreatedAtAction(nameof(GetById), new { id = pokemon.Id }, pokemon);
        }

        [HttpPut("{id}")]
        [Authorize(Roles = "Admin")]
        public async Task<IActionResult> Update(int id, Pokemon pokemon)
        {
            if (id != pokemon.Id)
            {
                return BadRequest();
            }
            await _repository.UpdateAsync(pokemon);
            return NoContent();
        }

        [HttpDelete("{id}")]
        [Authorize(Roles = "Admin")]
        public async Task<IActionResult> Delete(int id)
        {
            await _repository.DeleteAsync(id);
            return NoContent();
        }

        [HttpPost("upload")]
        [Authorize(Roles = "Admin")]
        public async Task<IActionResult> UploadCsv(IFormFile file)
        {
            if (file == null || file.Length == 0)
                return BadRequest("No file uploaded.");

            int count = 0;
            var newPokemons = new List<Pokemon>();

            using (var stream = new StreamReader(file.OpenReadStream()))
            {
                // Optimización: Cache de IDs existentes para evitar duplicados en importación masiva
                var allPokemon = await _repository.GetAllAsync();
                var existingIds = new HashSet<int>(allPokemon.Select(p => p.Id));

                string? line;
                bool isFirstLine = true;
                while ((line = await stream.ReadLineAsync()) != null)
                {
                    if (string.IsNullOrWhiteSpace(line)) continue;
                    if (isFirstLine) { isFirstLine = false; continue; } // Header

                    var parts = line.Split(',');
                    if (parts.Length < 12) continue;

                    try
                    {
                        int id = int.Parse(parts[0]);
                        if (existingIds.Contains(id)) continue;

                        var pokemon = new Pokemon
                        {
                            Id = id,
                            Name = parts[1].Trim(),
                            Type1 = parts[2].Trim(),
                            Type2 = parts[3].Trim(),
                            Total = int.Parse(parts[4]),
                            HP = int.Parse(parts[5]),
                            Attack = int.Parse(parts[6]),
                            Defense = int.Parse(parts[7]),
                            SpAtk = int.Parse(parts[8]),
                            SpDef = int.Parse(parts[9]),
                            Speed = int.Parse(parts[10]),
                            Generation = int.Parse(parts[11]),
                            Legendary = bool.Parse(parts[12])
                        };
                        newPokemons.Add(pokemon);
                        existingIds.Add(id);
                    }
                    catch { }
                }
            }

            foreach (var p in newPokemons)
            {
                await _repository.AddAsync(p);
                count++;
            }

            return Ok(new { Message = $"Imported {count} new items.", Count = count });
        }
    }
}
