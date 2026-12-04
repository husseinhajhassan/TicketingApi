using FluentValidation;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using TicketingApi.Application.Common;
using TicketingApi.Application.Seats;

namespace TicketingApi.Api.Controllers
{
    [ApiController]
    [Route("api/venues/{venueId:int}/seats")]
    public class SeatsController : ControllerBase
    {
        private readonly ISeatService _seats;
        private readonly IValidator<GenerateSeatsRequest> _validator;

        public SeatsController(ISeatService seats, IValidator<GenerateSeatsRequest> validator)
        {
            _seats = seats;
            _validator = validator;
        }

        [HttpGet]
        public async Task<ActionResult<List<SeatDto>>> GetAll(int venueId)
        {
            var seats = await _seats.GetByVenueAsync(venueId);
            return seats is null ? NotFound() : Ok(seats);
        }

        [Authorize(Roles = "Organizer,Admin")]
        [HttpPost("generate")]
        public async Task<IActionResult> Generate(int venueId, GenerateSeatsRequest request)
        {
            var validation = await _validator.ValidateAsync(request);
            if (!validation.IsValid)
            {
                foreach (var error in validation.Errors)
                    ModelState.AddModelError(error.PropertyName, error.ErrorMessage);
                return ValidationProblem(ModelState);
            }

            var (result, count) = await _seats.GenerateAsync(venueId, request);
            return result switch
            {
                ServiceResult.NotFound => NotFound(new ProblemDetails { Title = "Venue does not exist." }),
                ServiceResult.Conflict => Conflict(new ProblemDetails { Title = "This venue already has seats." }),
                _ => Created($"/api/venues/{venueId}/seats", new { venueId, seatsCreated = count })
            };
        }
    }
}
