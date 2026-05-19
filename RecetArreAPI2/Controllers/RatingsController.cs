using AutoMapper;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using RecetArreAPI2.Context;
using RecetArreAPI2.DTOs.Ratings;
using RecetArreAPI2.Models;
using System.Globalization;

namespace RecetArreAPI2.Controllers
{
    [ApiController]
    [Route("api/[controller]")]
    public class RatingsController : ControllerBase
    {
        private readonly ApplicationDbContext context;
        private readonly IMapper mapper;
        private readonly UserManager<ApplicationUser> userManager;

        public RatingsController(ApplicationDbContext context, IMapper mapper, UserManager<ApplicationUser> userManager)
        {
            this.context = context;
            this.mapper = mapper;
            this.userManager = userManager;
        }

        private static string ObtenerSemanaActual()
        {
            var ahora = DateTime.UtcNow;
            var semana = ISOWeek.GetWeekOfYear(ahora);
            var ano = ISOWeek.GetYear(ahora);
            return $"{ano}-{semana:D2}";
        }

        [HttpPost]
        [Authorize(AuthenticationSchemes = JwtBearerDefaults.AuthenticationScheme)]
        public async Task<ActionResult<RatingDto>> Votar(RatingCreacionDto dto)
        {
            var usuarioId = userManager.GetUserId(User);
            if (string.IsNullOrEmpty(usuarioId))
                return Unauthorized(new { mensaje = "Usuario no autenticado" });

            var recetaExiste = await context.Recetas.AnyAsync(r => r.Id == dto.RecetaId);
            if (!recetaExiste)
                return NotFound(new { mensaje = "Receta no encontrada" });

            var semanaActual = ObtenerSemanaActual();

            var ratingExistente = await context.Ratings
                .FirstOrDefaultAsync(r => r.RecetaId == dto.RecetaId && r.UsuarioId == usuarioId && r.SemanaAno == semanaActual);

            if (ratingExistente != null)
            {
                ratingExistente.Estrellas = dto.Estrellas;
                ratingExistente.CreadoUtc = DateTime.UtcNow;
                context.Ratings.Update(ratingExistente);
                await context.SaveChangesAsync();
                return Ok(mapper.Map<RatingDto>(ratingExistente));
            }
            else
            {
                var rating = new Rating
                {
                    RecetaId = dto.RecetaId,
                    UsuarioId = usuarioId,
                    Estrellas = dto.Estrellas,
                    SemanaAno = semanaActual,
                    CreadoUtc = DateTime.UtcNow
                };
                context.Ratings.Add(rating);
                await context.SaveChangesAsync();
                return CreatedAtAction(nameof(ObtenerResumenReceta), new { recetaId = rating.RecetaId }, mapper.Map<RatingDto>(rating));
            }
        }

        [HttpGet("receta/{recetaId:int}")]
        public async Task<ActionResult<RatingResumenDto>> ObtenerResumenReceta(int recetaId)
        {
            var recetaExiste = await context.Recetas.AnyAsync(r => r.Id == recetaId);
            if (!recetaExiste)
                return NotFound(new { mensaje = "Receta no encontrada" });

            var semanaActual = ObtenerSemanaActual();

            var ratings = await context.Ratings
                .Where(r => r.RecetaId == recetaId && r.SemanaAno == semanaActual)
                .ToListAsync();

            var promedio = ratings.Any() ? Math.Round(ratings.Average(r => r.Estrellas), 1) : 0.0;

            int? votoUsuario = null;
            var usuarioId = userManager.GetUserId(User);
            if (!string.IsNullOrEmpty(usuarioId))
            {
                var miVoto = ratings.FirstOrDefault(r => r.UsuarioId == usuarioId);
                votoUsuario = miVoto?.Estrellas;
            }

            return Ok(new RatingResumenDto
            {
                RecetaId = recetaId,
                Promedio = promedio,
                TotalVotos = ratings.Count,
                SemanaAno = semanaActual,
                VotoUsuarioActual = votoUsuario
            });
        }

        [HttpGet("powerranking")]
        public async Task<ActionResult<IEnumerable<PowerRankingItemDto>>> ObtenerPowerRanking()
        {
            var semanaActual = ObtenerSemanaActual();

            var ranking = await context.Ratings
                .Where(r => r.SemanaAno == semanaActual)
                .GroupBy(r => r.RecetaId)
                .Select(g => new { RecetaId = g.Key, Promedio = g.Average(r => r.Estrellas), TotalVotos = g.Count() })
                .OrderByDescending(x => x.Promedio).ThenByDescending(x => x.TotalVotos)
                .Take(10)
                .ToListAsync();

            if (!ranking.Any())
                return Ok(new List<PowerRankingItemDto>());

            var recetaIds = ranking.Select(r => r.RecetaId).ToList();
            var recetas = await context.Recetas
                .Where(r => recetaIds.Contains(r.Id))
                .Select(r => new { r.Id, r.Titulo, r.Descripcion, r.AutorId })
                .ToListAsync();

            var resultado = ranking.Select((item, index) =>
            {
                var receta = recetas.FirstOrDefault(r => r.Id == item.RecetaId);
                return new PowerRankingItemDto
                {
                    Posicion = index + 1,
                    RecetaId = item.RecetaId,
                    Titulo = receta?.Titulo ?? "Receta eliminada",
                    Descripcion = receta?.Descripcion,
                    Promedio = Math.Round(item.Promedio, 1),
                    TotalVotos = item.TotalVotos,
                    AutorId = receta?.AutorId ?? ""
                };
            }).ToList();

            return Ok(resultado);
        }
    }
}