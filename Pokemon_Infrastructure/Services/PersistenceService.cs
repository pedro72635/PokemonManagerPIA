namespace Pokemon_Infrastructure.Services
{
    public class PersistenceService
    {
        public bool UseDatabase { get; set; } = false; // Default to Memory
        public bool IsDatabaseOnline { get; set; } = true;
    }
}
