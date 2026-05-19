using System.ComponentModel.DataAnnotations;

namespace RecetArreAPI2.DTOs.Ratings
{
    public class RatingDto
    {
        public int Id { get; set; }
        public int Estrellas { get; set; }
        public DateTime CreadoUtc { get; set; }
        public string SemanaAno { get; set; } = default!;
        public int RecetaId { get; set; }
        public string UsuarioId { get; set; } = default!;
    }

    public class RatingCreacionDto
    {
        [Required]
        public int RecetaId { get; set; }

        [Required]
        [Range(0, 5, ErrorMessage = "Las estrellas deben estar entre 0 y 5")]
        public int Estrellas { get; set; }
    }

    public class RatingResumenDto
    {
        public int RecetaId { get; set; }
        public double Promedio { get; set; }
        public int TotalVotos { get; set; }
        public string SemanaAno { get; set; } = default!;
        public int? VotoUsuarioActual { get; set; }
    }

    public class PowerRankingItemDto
    {
        public int Posicion { get; set; }
        public int RecetaId { get; set; }
        public string Titulo { get; set; } = default!;
        public string? Descripcion { get; set; }
        public double Promedio { get; set; }
        public int TotalVotos { get; set; }
        public string AutorId { get; set; } = default!;
    }
}