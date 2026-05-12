using Microsoft.EntityFrameworkCore;
using SalaFinder.DAO;
using SalaFinder.Interfaces;
using SalaFinder.Models;

namespace SalaFinder.Services;

public class AuditService : IAuditService
{
    private readonly ApplicationDbContext _db;

    public AuditService(ApplicationDbContext db)
    {
        _db = db;
    }

    public async Task<List<AuditLog>> GetAll()
    {
        return await _db.AuditLogs
            .AsNoTracking()
            .OrderByDescending(a => a.timestamp)
            .ToListAsync();
    }

    public async Task<AuditLog> LogAction(string userId, string action, string entity)
    {
        if (string.IsNullOrWhiteSpace(userId))
            throw new ArgumentException("userId es obligatorio para auditoría.", nameof(userId));
        if (string.IsNullOrWhiteSpace(action))
            throw new ArgumentException("action es obligatorio.", nameof(action));
        if (string.IsNullOrWhiteSpace(entity))
            throw new ArgumentException("entity es obligatorio.", nameof(entity));

        var log = new AuditLog
        {
            id_log = Guid.NewGuid(),
            userId = userId.Trim(),
            action = action.Trim(),
            entity = entity.Trim(),
            timestamp = DateTime.UtcNow
        };
        _db.AuditLogs.Add(log);
        await _db.SaveChangesAsync();
        return log;
    }
}
