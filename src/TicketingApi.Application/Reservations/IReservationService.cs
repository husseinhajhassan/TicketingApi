using System;
using System.Collections.Generic;
using System.Text;
using TicketingApi.Application.Common;

namespace TicketingApi.Application.Reservations
{
    public interface IReservationService
    {
        Task<(ServiceResult Result, ReservationDto? Reservation)> ReserveAsync(
            CreateReservationRequest request, int userId);

        Task<List<ReservationDto>> GetMineAsync(int userId);

        Task<ServiceResult> CancelAsync(int reservationId, int userId);
    }
}
