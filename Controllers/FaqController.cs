using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using SqmsApp.Data;
using SqmsApp.Services;
using SqmsApp.ViewModels;

namespace SqmsApp.Controllers;

/// <summary>Bonus feature: the FAQ page and the "suggest answers while typing" endpoint. Both are public.</summary>
[AllowAnonymous]
public class FaqController : Controller
{
    private readonly ApplicationDbContext _db;

    public FaqController(ApplicationDbContext db)
    {
        _db = db;
    }

    // The full FAQ page, with an optional search box.
    public async Task<IActionResult> Index(string? q)
    {
        var all = await _db.Faqs.AsNoTracking().OrderBy(f => f.Id).ToListAsync();
        var shown = string.IsNullOrWhiteSpace(q) ? all : FaqSearch.Rank(all, q, 20);

        return View(new FaqPageViewModel
        {
            Search = q,
            Items = shown.Select(f => new FaqItemViewModel { Id = f.Id, Question = f.Question, Answer = f.Answer }).ToList()
        });
    }

    // Called by the "New query" form while the student types the title. Returns at most 4 matching answers as JSON.
    [HttpGet]
    public async Task<IActionResult> Suggest(string? q)
    {
        if (string.IsNullOrWhiteSpace(q) || q.Length < 3)
        {
            return Json(Array.Empty<object>());
        }

        var all = await _db.Faqs.AsNoTracking().ToListAsync();
        var matches = FaqSearch.Rank(all, q.Length > 150 ? q[..150] : q, 4);

        return Json(matches.Select(f => new
        {
            id = f.Id,
            question = f.Question,
            answer = f.Answer
        }));
    }
}
