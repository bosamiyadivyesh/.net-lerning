using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using PlacementDashboard.Data;
using PlacementDashboard.Models;

namespace PlacementDashboard.Controllers;

public class PlacementController : Controller
{
    private readonly PlacementRepository _repository;
    private readonly PlacementDb _db;

    public PlacementController(PlacementRepository repository, PlacementDb db)
    {
        _repository = repository;
        _db = db;
    }

    public async Task<IActionResult> Index(string? search)
    {
        ViewBag.Search = search;
        var all = await _repository.GetAllAsync(search);
        ViewBag.Total = await _db.Placements.CountAsync();
        ViewBag.Placed = await _db.Placements.CountAsync(p => p.Status == "Placed");
        ViewBag.NotPlaced = await _db.Placements.CountAsync(p => p.Status == "Not Placed");
        ViewBag.AveragePackage = await _db.Placements.Where(p => p.Status == "Placed")
            .Select(p => (decimal?)p.PackageLpa).AverageAsync() ?? 0;
        return View(all);
    }

    public async Task<IActionResult> Details(int id)
    {
        var item = await _repository.GetByIdAsync(id);
        return item == null ? NotFound() : View(item);
    }

    public IActionResult Create() => View(new Placement());

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(Placement placement)
    {
        if (!ModelState.IsValid) return View(placement);
        try
        {
            await _repository.AddAsync(placement);
            TempData["Message"] = "Student record added successfully.";
            return RedirectToAction(nameof(Index));
        }
        catch (DbUpdateException)
        {
            ModelState.AddModelError(nameof(placement.EnrollmentNo), "This enrollment number already exists.");
            return View(placement);
        }
    }

    public async Task<IActionResult> Edit(int id)
    {
        var item = await _repository.GetByIdAsync(id);
        return item == null ? NotFound() : View(item);
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(int id, Placement placement)
    {
        if (id != placement.Id) return BadRequest();
        if (!ModelState.IsValid) return View(placement);
        try
        {
            await _repository.UpdateAsync(placement);
            TempData["Message"] = "Student record updated successfully.";
            return RedirectToAction(nameof(Index));
        }
        catch (DbUpdateException)
        {
            ModelState.AddModelError(nameof(placement.EnrollmentNo), "This enrollment number is already in use.");
            return View(placement);
        }
    }

    public async Task<IActionResult> Delete(int id)
    {
        var item = await _repository.GetByIdAsync(id);
        return item == null ? NotFound() : View(item);
    }

    [HttpPost, ActionName("Delete"), ValidateAntiForgeryToken]
    public async Task<IActionResult> DeleteConfirmed(int id)
    {
        var item = await _repository.GetByIdAsync(id);
        if (item != null) await _repository.DeleteAsync(item);
        TempData["Message"] = "Student record deleted.";
        return RedirectToAction(nameof(Index));
    }

    public async Task<IActionResult> Report()
    {
        var rows = await _repository.GetAllAsync();
        return View(rows);
    }

    public async Task<IActionResult> ExportCsv()
    {
        var rows = await _repository.GetAllAsync();
        var lines = new List<string> { "EnrollmentNo,StudentName,Department,Email,CompanyName,PackageLpa,Status,PlacementDate" };
        foreach (var p in rows)
        {
            string Q(string? value) => "\"" + (value ?? "").Replace("\"", "\"\"") + "\"";
            lines.Add(string.Join(",", Q(p.EnrollmentNo), Q(p.StudentName), Q(p.Department), Q(p.Email),
                Q(p.CompanyName), p.PackageLpa.ToString(System.Globalization.CultureInfo.InvariantCulture),
                Q(p.Status), Q(p.PlacementDate?.ToString("yyyy-MM-dd"))));
        }
        return File(System.Text.Encoding.UTF8.GetBytes(string.Join(Environment.NewLine, lines)),
            "text/csv", "PlacementReport.csv");
    }
}
