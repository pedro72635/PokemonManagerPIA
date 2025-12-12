namespace Pokemon_Core.Entities
{
    /// <summary>
    /// Entidad Principal que representa un Pokémon.
    /// Contiene todas las propiedades requeridas para el análisis de datos y la aplicación.
    /// </summary>
    public class Pokemon
    {
        public int Id { get; set; }
        public string Name { get; set; } = string.Empty;
        public string Type1 { get; set; } = string.Empty;
        public string? Type2 { get; set; }
        public int Total { get; set; }
        public int HP { get; set; }
        public int Attack { get; set; }
        public int Defense { get; set; } // Requisito: Campo Defensa incluido
        public int SpAtk { get; set; }
        public int SpDef { get; set; }
        public int Speed { get; set; }
        public int Generation { get; set; }
        public bool Legendary { get; set; }
    }
}
