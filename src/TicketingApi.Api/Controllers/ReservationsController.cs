using System.Security.Claims;
using FluentValidation;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using TicketingApi.Application.Common;
using TicketingApi.Application.Reservations;
using Microsoft.AspNetCore.RateLimiting;

namespace TicketingApi.Api.Controllers
{
    [ApiController]
    [Authorize]
    [Route("api/[controller]")]
    public class ReservationsController : ControllerBase
    {
        private readonly IReservationService _reservations;
        private readonly IValidator<CreateReservationRequest> _validator;

        public ReservationsController(
            IReservationService reservations, IValidator<CreateReservationRequest> validator)
        {
            _reservations = reservations;
            _validator = validator;
        }

        private int CurrentUserId => int.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier)!);

        [EnableRateLimiting("booking")]
        [HttpPost]
        public async Task<IActionResult> Reserve(CreateReservationRequest request)
        {
            var validation = await _validator.ValidateAsync(request);
            if (!validation.IsValid)
            {
                foreach (var error in validation.Errors)
                    ModelState.AddModelError(error.PropertyName, error.ErrorMessage);
                return ValidationProblem(ModelState);
            }

            var (result, reservation) = await _reservations.ReserveAsync(request, CurrentUserId);
            return result switch
            {
                ServiceResult.NotFound => NotFound(new ProblemDetails
                { Title = "Event not found, or the seat does not belong to this event's venue." }),
                ServiceResult.Invalid => BadRequest(new ProblemDetails
                { Title = "This event has already started." }),
                ServiceResult.Conflict => Conflict(new ProblemDetails
                { Title = "This seat is already taken." }),
                _ => StatusCode(StatusCodes.Status201Created, reservation)
            };
        }

        [HttpGet("my")]
        public async Task<ActionResult<List<ReservationDto>>> GetMine() =>
            Ok(await _reservations.GetMineAsync(CurrentUserId));

        [HttpDelete("{id:int}")]
        public async Task<IActionResult> Cancel(int id)
        {
            var result = await _reservations.CancelAsync(id, CurrentUserId);
            return result switch
            {
                ServiceResult.NotFound => NotFound(),
                ServiceResult.Conflict => Conflict(new ProblemDetails
                { Title = "Only a held reservation can be cancelled." }),
                _ => NoContent()
            };
        }
    }
}
