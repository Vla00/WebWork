using Deduction.Web.Models;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using MyPrograms.Data.Database.Deduction;

namespace Deduction.Web.Controllers
{
    public class DocumentsController : Controller
    {
        private const byte ObligatedDirectionId = 1;

        private readonly DeductionDbContext _context;

        public DocumentsController(DeductionDbContext context)
        {
            _context = context;
        }

        public async Task<IActionResult> Index(string? search)
        {
            var people = await _context.People
                .AsNoTracking()
                .Where(p => p.Documents.Any(d =>
                    d.DirectionId == ObligatedDirectionId))
                .Select(p => new
                {
                    p.PersonId,
                    p.LastName,
                    p.FirstName,
                    p.MiddleName,
                    p.DateBirth,
                    p.LIK,
                    p.DateDeath,

                    DocumentsCount = p.Documents.Count(d =>
                        d.DirectionId == ObligatedDirectionId),

                    Country = p.Address != null
                        ? p.Address.Country.country
                        : null,

                    Selsovet = p.Address != null
                        ? p.Address.Country.fk_selsovetNavigation.selsovet
                        : null,

                    Street = p.Address != null
                        ? p.Address.Street
                        : null,

                    House = p.Address != null
                        ? p.Address.House
                        : null,

                    Building = p.Address != null
                        ? p.Address.Building
                        : null,

                    Apartment = p.Address != null
                        ? p.Address.Apartment
                        : null
                })
                .ToListAsync();

            var result = people.Select(p => new ObligatedPersonViewModel
            {
                PersonId = p.PersonId,

                FullName = string.Join(" ",
                    new[] { p.LastName, p.FirstName, p.MiddleName }
                        .Where(x => !string.IsNullOrWhiteSpace(x))),

                DateBirth = p.DateBirth,
                LIK = p.LIK,
                DateDeath = p.DateDeath,
                DocumentsCount = p.DocumentsCount,

                Address = string.Join(", ",
                    new[]
                    {
                    p.Selsovet,
                    p.Country,
                    p.Street,
                    p.House == null ? null : $"д. {p.House}",
                    p.Building == null ? null : $"корп. {p.Building}",
                    p.Apartment == null ? null : $"кв. {p.Apartment}"
                    }.Where(x => !string.IsNullOrWhiteSpace(x)))
            }).ToList();

            if (!string.IsNullOrWhiteSpace(search))
            {
                var term = search.Trim();

                result = result
                    .Where(p =>
                        p.FullName.Contains(term, StringComparison.OrdinalIgnoreCase) ||
                        (p.LIK?.Contains(term, StringComparison.OrdinalIgnoreCase) ?? false) ||
                        p.Address.Contains(term, StringComparison.OrdinalIgnoreCase))
                    .ToList();
            }

            ViewBag.Search = search;

            return View(result
                .OrderBy(p => p.FullName)
                .ToList());
        }
    }
}
