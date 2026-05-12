using System.ComponentModel.DataAnnotations;

namespace SalaFinder.Models
{
    public class Space
    {
        [Key]
        public Guid id_space { get; set; }

        public string name { get; set; } = null!;

        public string type { get; set; } = null!;

        public int capacity { get; set; }

        public string building { get; set; } = null!;

        public string resources { get; set; } = null!;

        public string allowedPrograms { get; set; } = null!;

        public bool requiresApproval { get; set; }
        public bool isActive { get; set; }
    }
}
