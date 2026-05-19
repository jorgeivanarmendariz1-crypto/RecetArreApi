using System.ComponentModel.DataAnnotations;

namespace RecetArreAPI2.Models
{
    public class Rating
    {
        public int Id { get; set; }

        [Range(0, 5)]
        public int Estrellas { get; set; }

        public DateTime CreadoUtc { get; set; } = DateTime.UtcNow;

        [Required]
        [StringLength(10)]
        public string SemanaAno { get; set; } = default!;

        public int RecetaId { get; set; }
        public Receta Receta { get; set; } = default!;

        [Required]
        public string UsuarioId { get; set; } = default!;
        public ApplicationUser Usuario { get; set; } = default!;
    }
}   