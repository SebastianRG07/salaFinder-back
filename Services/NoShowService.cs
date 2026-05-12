using Microsoft.EntityFrameworkCore;
using SalaFinder.DAO;
using SalaFinder.Interfaces;
using SalaFinder.Models;

namespace SalaFinder.Services;

public class NoShowService : INoShowService
{
    private const int BlockThreshold = 3;
    private static readonly TimeSpan BlockDuration = TimeSpan.FromDays(14);

    private readonly ApplicationDbContext _db;

    public NoShowService(ApplicationDbContext db)
    {
        _db = db;
    }

    public async Task<bool> IsUserBlocked(string userId)
    {
        var row = await _db.NoShows.AsNoTracking().FirstOrDefaultAsync(n => n.userId == userId);
        if (row == null)
            return false;

        return row.blockedUntil > DateTime.UtcNow;
    }

    public async Task<NoShow> RegisterNoShow(string userId)
    {
        var row = await _db.NoShows.FirstOrDefaultAsync(n => n.userId == userId);
        if (row == null)
        {
            row = new NoShow
            {
                id = Guid.NewGuid(),
                userId = userId,
                count = 1,
                blockedUntil = DateTime.MinValue
            };
            _db.NoShows.Add(row);
        }
        else
        {
            row.count += 1;
            if (row.count >= BlockThreshold)
                row.blockedUntil = DateTime.UtcNow.Add(BlockDuration);
        }

        await _db.SaveChangesAsync();
        return row;
    }

    public async Task ResetNoShows(string userId)
    {
        var row = await _db.NoShows.FirstOrDefaultAsync(n => n.userId == userId);
        if (row == null)
            return;

        row.count = 0;
        row.blockedUntil = DateTime.MinValue;
        await _db.SaveChangesAsync();
    }
}
