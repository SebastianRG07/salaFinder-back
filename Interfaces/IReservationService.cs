using SalaFinder.Models;

namespace SalaFinder.Interfaces
{
    public interface IReservationService
    {

        Task<List<Reservation>> GetAll();

        Task<Reservation?> GetById(Guid id);
        Task<List<Reservation>> GetByUser(string userId);
        Task<Reservation?> Create(Reservation reservation, string userProgram);

        Task<bool> Aprobado(Guid reservationId, string adminId);

        Task<bool> Rechazada(Guid reservationId, string adminId);

        Task<bool> Cancelado(Guid reservationId, string callerUserId);

        Task<bool> CheckConflict(Guid spaceId, DateTime date, TimeSpan start, TimeSpan end);
        Task<List<(TimeSpan start, TimeSpan end)>> GetAlternativeSlots(Guid spaceId, DateTime date, TimeSpan startTime, TimeSpan endTime);
    }
}