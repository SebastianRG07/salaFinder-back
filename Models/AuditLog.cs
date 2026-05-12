using System.ComponentModel.DataAnnotations;

namespace SalaFinder.Models
{
    /// <summary>
    /// userId es solo texto de auditoría (sin FK) para no fallar si el usuario ya no existe o el id es sintético.
    /// </summary>
    public class AuditLog
    {
        [Key]
        public Guid id_log { get; set; }

        [Required]
        [MaxLength(450)]
        public string userId { get; set; } = null!;

        [Required]
        public string action { get; set; } = null!;

        [Required]
        public string entity { get; set; } = null!;

        public DateTime timestamp { get; set; }
    }
}
