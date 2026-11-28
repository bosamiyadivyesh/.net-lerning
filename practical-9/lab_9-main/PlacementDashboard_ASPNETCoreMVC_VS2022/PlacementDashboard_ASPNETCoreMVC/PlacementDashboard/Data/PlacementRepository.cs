using Microsoft.EntityFrameworkCore;
using PlacementDashboard.Models;

namespace PlacementDashboard.Data;

public class PlacementRepository
{
    private readonly PlacementDb _db;

    public PlacementRepository(PlacementDb db) => _db = db;

    public async Task<List<Placement>> GetAllAsync(string? search = null)
    {
        var query = _db.Placements.AsNoTracking().AsQueryable();

        if (!string.IsNullOrWhiteSpace(search))
        {
            search = search.Trim();
            query = query.Where(p =>
                p.StudentName.Contains(search) ||
                p.EnrollmentNo.Contains(search) ||
                p.Department.Contains(search) ||
                (p.CompanyName != null && p.CompanyName.Contains(search)));
        }

        return await query.OrderBy(p => p.StudentName).ToListAsync();
    }

    public Task<Placement?> GetByIdAsync(int id) =>
        _db.Placements.FirstOrDefaultAsync(p => p.Id == id);

    public async Task AddAsync(Placement placement)
    {
        _db.Placements.Add(placement);
        await _db.SaveChangesAsync();
    }

    public async Task UpdateAsync(Placement placement)
    {
        _db.Placements.Update(placement);
        await _db.SaveChangesAsync();
    }

    public async Task DeleteAsync(Placement placement)
    {
        _db.Placements.Remove(placement);
        await _db.SaveChangesAsync();
    }
}
