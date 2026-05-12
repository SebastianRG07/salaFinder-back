using Microsoft.AspNetCore.Http;
using Microsoft.EntityFrameworkCore;
using SalaFinder.DAO;
using SalaFinder.Interfaces;
using SalaFinder.Models;

namespace SalaFinder.Services;

public class ReservationService : IReservationService
{
    private readonly ApplicationDbContext _db;
    private readonly INoShowService _noShows;
    private readonly IAuditService _audit;
    private readonly IHttpContextAccessor _http;

    public ReservationService(
        ApplicationDbContext db,
        INoShowService noShows,
        IAuditService audit,
        IHttpContextAccessor http)
    {
        _db = db;
        _noShows = noShows;
        _audit = audit;
        _http = http;
    }

    public async Task<List<Reservation>> GetAll()
    {
        return await _db.Reservations
            .AsNoTracking()
            .Include(r => r.Space)
            .OrderByDescending(r => r.date)
            .ThenBy(r => r.startTime)
            .ToListAsync();
    }

    public async Task<Reservation?> GetById(Guid id)
    {
        return await _db.Reservations
            .AsNoTracking()
            .Include(r => r.Space)
            .FirstOrDefaultAsync(r => r.id_reservation == id);
    }

    public async Task<List<Reservation>> GetByUser(string userId)
    {
        return await _db.Reservations
            .AsNoTracking()
            .Include(r => r.Space)
            .Where(r => r.userId == userId)
            .OrderByDescending(r => r.date)
            .ToListAsync();
    }

    public async Task<Reservation?> Create(Reservation reservation, string userProgram)
    {
        if (string.IsNullOrWhiteSpace(reservation.userId))
            return null;

        if (reservation.endTime <= reservation.startTime)
            return null;

        if (await _noShows.IsUserBlocked(reservation.userId))
            return null;

        var space = await _db.Spaces.FirstOrDefaultAsync(s => s.id_space == reservation.spaceId);
        if (space == null || !space.isActive)
            return null;

        if (reservation.attendeeCount > space.capacity)
            return null;

        if (!IsProgramAllowed(space.allowedPrograms, userProgram))
            return null;

        if (await CheckConflict(reservation.spaceId, reservation.date, reservation.startTime, reservation.endTime))
            return null;

        reservation.id_reservation = Guid.NewGuid();
        reservation.status = space.requiresApproval
            ? ReservationStatuses.Pendiente
            : ReservationStatuses.Confirmada;

        _db.Reservations.Add(reservation);
        await _db.SaveChangesAsync();

        await _audit.LogAction(
            reservation.userId,
            $"CREATE reservation {reservation.id_reservation} space {reservation.spaceId}",
            nameof(Reservation));

        return reservation;
    }

    public async Task<bool> Aprobado(Guid reservationId, string adminId)
    {
        var r = await _db.Reservations.FirstOrDefaultAsync(x => x.id_reservation == reservationId);
        if (r == null || r.status != ReservationStatuses.Pendiente)
            return false;

        if (await CheckConflict(r.spaceId, r.date, r.startTime, r.endTime, excludeReservationId: reservationId))
            return false;

        r.status = ReservationStatuses.Aprobada;
        await _db.SaveChangesAsync();

        await _audit.LogAction(adminId, $"APPROVE reservation {reservationId}", nameof(Reservation));
        return true;
    }

    public async Task<bool> Rechazada(Guid reservationId, string adminId)
    {
        var r = await _db.Reservations.FirstOrDefaultAsync(x => x.id_reservation == reservationId);
        if (r == null || r.status != ReservationStatuses.Pendiente)
            return false;

        r.status = ReservationStatuses.Rechazada;
        await _db.SaveChangesAsync();

        await _audit.LogAction(adminId, $"REJECT reservation {reservationId}", nameof(Reservation));
        return true;
    }

    public async Task<bool> Cancelado(Guid reservationId, string callerUserId)
    {
        var r = await _db.Reservations.FirstOrDefaultAsync(x => x.id_reservation == reservationId);
        if (r == null)
            return false;

        if (r.status is ReservationStatuses.Cancelada or ReservationStatuses.Rechazada)
            return false;

        var user = _http.HttpContext?.User;
        var privileged = user?.IsInRole("Admin") == true || user?.IsInRole("Staff") == true;
        if (!privileged && r.userId != callerUserId)
            return false;

        r.status = ReservationStatuses.Cancelada;
        await _db.SaveChangesAsync();

        await _audit.LogAction(callerUserId, $"CANCEL reservation {reservationId}", nameof(Reservation));
        return true;
    }

    public async Task<bool> CheckConflict(Guid spaceId, DateTime date, TimeSpan start, TimeSpan end)
    {
        return await CheckConflict(spaceId, date, start, end, excludeReservationId: null);
    }

    private async Task<bool> CheckConflict(
        Guid spaceId,
        DateTime date,
        TimeSpan start,
        TimeSpan end,
        Guid? excludeReservationId)
    {
        var dayStart = date.Date;
        var dayEnd = dayStart.AddDays(1);

        var q = _db.Reservations.Where(r =>
            r.spaceId == spaceId
            && r.date >= dayStart && r.date < dayEnd
            && r.status != ReservationStatuses.Cancelada
            && r.status != ReservationStatuses.Rechazada
            && r.startTime < end
            && start < r.endTime);

        if (excludeReservationId.HasValue)
            q = q.Where(r => r.id_reservation != excludeReservationId.Value);

        return await q.AnyAsync();
    }

    public async Task<List<(TimeSpan start, TimeSpan end)>> GetAlternativeSlots(
        Guid spaceId,
        DateTime date,
        TimeSpan startTime,
        TimeSpan endTime)
    {
        var duration = endTime - startTime;
        if (duration <= TimeSpan.Zero)
            return new List<(TimeSpan, TimeSpan)>();

        var list = new List<(TimeSpan, TimeSpan)>();
        var step = TimeSpan.FromMinutes(30);
        var dayEnd = TimeSpan.FromHours(22);

        for (var t = TimeSpan.FromHours(8); t + duration <= dayEnd; t += step)
        {
            var end = t + duration;
            if (await CheckConflict(spaceId, date, t, end))
                continue;

            list.Add((t, end));
            if (list.Count >= 8)
                break;
        }

        return list;
    }

    private static bool IsProgramAllowed(string? allowedPrograms, string userProgram)
    {
        if (string.IsNullOrWhiteSpace(allowedPrograms))
            return true;

        if (string.IsNullOrWhiteSpace(userProgram))
            return false;

        var allowed = allowedPrograms
            .Split(new[] { ',', ';', '|' }, StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
            .Select(s => s.ToLowerInvariant())
            .ToHashSet();

        return allowed.Contains(userProgram.Trim().ToLowerInvariant());
    }
}
