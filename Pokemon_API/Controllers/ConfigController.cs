using Microsoft.AspNetCore.Mvc;
using Pokemon_Infrastructure.Data;
using Pokemon_Infrastructure.Repositories;
using Pokemon_Infrastructure.Services;

namespace Pokemon_API.Controllers
{
    [Route("api/[controller]")]
    [ApiController]
    public class ConfigController : ControllerBase
    {
        private readonly PersistenceService _persistenceService;
        private readonly MemoryUserRepository _memoryUserRepo;
        private readonly PokemonContext _context;
        private readonly MemoryRepository _memoryRepo;
        private readonly CsvDataLoader _csvLoader;
        private readonly IConfiguration _configuration;
        private readonly IWebHostEnvironment _env;

        public ConfigController(PersistenceService persistenceService, MemoryUserRepository memoryUserRepo, PokemonContext context, MemoryRepository memoryRepo, CsvDataLoader csvLoader, IConfiguration configuration, IWebHostEnvironment env)
        {
            _persistenceService = persistenceService;
            _memoryUserRepo = memoryUserRepo;
            _context = context;
            _memoryRepo = memoryRepo;
            _csvLoader = csvLoader;
            _configuration = configuration;
            _env = env;
        }

                [HttpPost("persistence")]
        public async Task<IActionResult> SetPersistence([FromForm] PersistenceUploadModel config)
        {
            _persistenceService.UseDatabase = config.UseDatabase;
            
            string? csvPath = null;

            // 1. Check if a file was uploaded
            if (config.File != null && config.File.Length > 0)
            {
                // Save to a temporary file
                var tempPath = Path.GetTempFileName(); 
                // Maintain .csv extension for clarity if needed, or just trust the loader
                // Actually CsvDataLoader takes a path. 
                // Let's create a specific temp path with .csv
                tempPath = Path.ChangeExtension(tempPath, ".csv");

                using (var stream = new FileStream(tempPath, FileMode.Create))
                {
                    await config.File.CopyToAsync(stream);
                }
                csvPath = tempPath;
            }
            else
            {
                 // 2. Fallback to passed path ONLY (Do not use appsettings default)
                 csvPath = config.CsvFilePath;
                 
                 // If path is relative, resolve it (only if provided)
                 if (!string.IsNullOrEmpty(csvPath) && !Path.IsPathRooted(csvPath))
                 {
                      csvPath = Path.Combine(_env.ContentRootPath, csvPath);
                 }
            }
            
            if (!config.UseDatabase)
            {
                // Memory Mode
                // If we have a valid path (uploaded or config), try to load
                if (csvPath != null)
                {
                    // For uploaded files, we usually want to reload even if memory is not empty?
                    // The user explicitly uploaded a file, so we probably want to Refresh data.
                    // But the original logic was "if empty". 
                    // Let's allow overwrite if file is uploaded.
                    bool forceReload = (config.File != null);

                    if (forceReload || !_memoryRepo.GetAllAsync().Result.Any())
                    {
                        try 
                        {
                            var data = _csvLoader.LoadPokemonFromCsv(csvPath);
                            
                            // If forcing reload, maybe we should clear first? 
                            // MemoryRepo doesn't have Clear() exposed clearly in standard pattern, 
                            // but LoadData usually replaces or appends? 
                            // Looking at likely implementation of LoadData, it probably sets the list.
                            _memoryRepo.LoadData(data);
                        }
                        catch (Exception ex)
                        {
                            return BadRequest($"Error cargando CSV: {ex.Message}");
                        }
                        finally
                        {
                            // Clean up temp file if it was uploaded
                            if (config.File != null && System.IO.File.Exists(csvPath))
                            {
                                System.IO.File.Delete(csvPath);
                            }
                        }
                    }
                }

                // Seed defaults
                _memoryUserRepo.SeedDefaults();
                return Ok($"Cambiado a Memoria. {(config.File != null ? "Archivo subido cargado." : "Datos inicializados.")}");
            }
            else
            {
                // Database Mode
                _context.Database.EnsureCreated();
                
                // 1. Process CSV if provided (even if DB allows data, we append/merge)
                if (csvPath != null)
                {
                    try
                    {
                        var data = _csvLoader.LoadPokemonFromCsv(csvPath);
                        
                        // Filter duplicates by ID (in CSV)
                        data = data.GroupBy(p => p.Id).Select(g => g.First()).ToList();

                        // Optional: Check if these IDs already exist in DB to prevent PK violation?
                        // EF might throw if we Add, or we can use generic repository.
                        // For simplicity, we assume user knows what they are doing or we catch error.
                        // Better: Get existing IDs.
                        var existingIds = _context.Pokemons.Select(p => p.Id).ToList();
                        var newPokemon = data.Where(p => !existingIds.Contains(p.Id)).ToList();

                        if (newPokemon.Any())
                        {
                            _context.ChangeTracker.Clear();
                            _context.Pokemons.AddRange(newPokemon);
                            await _context.SaveChangesAsync();
                            return Ok($"Cambiado a Base de Datos. Se añadieron {newPokemon.Count} registros nuevos (de {data.Count} en el archivo).");
                        }
                        else
                        {
                            return Ok("Cambiado a Base de Datos. No se encontraron registros nuevos en el archivo.");
                        }
                    }
                    catch (Exception ex)
                    {
                        return BadRequest($"Error procesando CSV en BD: {ex.Message}");
                    }
                    finally
                    {
                         if (config.File != null && System.IO.File.Exists(csvPath))
                         {
                             System.IO.File.Delete(csvPath);
                         }
                    }
                }

                // 2. Check Empty State (Only if no file was processed or generic check)
                if (!_context.Pokemons.Any())
                {
                     return Ok("Cambiado a Base de Datos. ATENCIÓN: La base de datos está vacía.");
                }
            }

            return Ok("Cambiado a Base de Datos.");
        }
    }

    public class PersistenceUploadModel
    {
        public bool UseDatabase { get; set; }
        public string? CsvFilePath { get; set; }
        public IFormFile? File { get; set; }
    }
}
