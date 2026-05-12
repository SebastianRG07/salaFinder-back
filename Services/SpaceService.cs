using Microsoft.EntityFrameworkCore;
using SalaFinder.DAO;
using SalaFinder.Interfaces;
using SalaFinder.Models;

namespace SalaFinder.Services;

public class SpaceService : ISpaceService
{
    private readonly ApplicationDbContext _db;

    public SpaceService(ApplicationDbContext db)
    {
        _db = db;
    }

    public async Task<List<Space>> GetAll()
    {
        return await _db.Spaces.AsNoTracking().OrderBy(s => s.building).ThenBy(s => s.name).ToListAsync();
    }

    public async Task<Space?> GetById(Guid id)
    {
        return await _db.Spaces.AsNoTracking().FirstOrDefaultAsync(s => s.id_space == id);
    }

    public async Task<Space> Create(Space space)
    {
        space.id_space = space.id_space == Guid.Empty ? Guid.NewGuid() : space.id_space;
        space.isActive = true;
        _db.Spaces.Add(space);
        await _db.SaveChangesAsync();
        return space;
    }

    public async Task<Space?> Actualizado(Guid id, Space space)
    {
        var existing = await _db.Spaces.FirstOrDefaultAsync(s => s.id_space == id);
        if (existing == null)
            return null;

        existing.name = space.name;
        existing.type = space.type;
        existing.capacity = space.capacity;
        existing.building = space.building;
        existing.resources = space.resources;
        existing.allowedPrograms = space.allowedPrograms;
        existing.requiresApproval = space.requiresApproval;
        await _db.SaveChangesAsync();
        return existing;
    }

    public async Task<bool> ChangeStatus(Guid id, bool isActive)
    {
        var existing = await _db.Spaces.FirstOrDefaultAsync(s => s.id_space == id);
        if (existing == null)
            return false;

        existing.isActive = isActive;
        await _db.SaveChangesAsync();
        return true;
    }

    public async Task<List<Space>> Filter(string type, int capacity, string building, string resource)
    {
        var q = _db.Spaces.AsNoTracking().Where(s => s.isActive);

        if (!string.IsNullOrWhiteSpace(type))
            q = q.Where(s => s.type == type);

        if (capacity > 0)
            q = q.Where(s => s.capacity >= capacity);

        if (!string.IsNullOrWhiteSpace(building))
            q = q.Where(s => s.building == building);

        if (!string.IsNullOrWhiteSpace(resource))
            q = q.Where(s => s.resources != null && s.resources.Contains(resource));

        return await q.OrderBy(s => s.name).ToListAsync();
    }
}
