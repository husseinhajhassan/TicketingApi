using Microsoft.AspNetCore.Mvc;
using TicketingApi.Application.Venues;
using FluentValidation;
using Microsoft.AspNetCore.Authorization;

namespace TicketingApi.Api.Controllers
{
    [ApiController]
    [Route("api/[controller]")]
    public class VenuesController : ControllerBase
    {
        private readonly IVenueService _venues;
        private readonly IValidator<CreateVenueRequest> _validator;

        public VenuesController(IVenueService venues, IValidator<CreateVenueRequest> validator)
        {
            _venues = venues;
            _validator = validator;
        }

        [HttpGet]
        public async Task<ActionResult<List<VenueDto>>> GetAll() =>
            Ok(await _venues.GetAllAsync());


        [Authorize(Roles = "Organizer,Admin")]
        [HttpPost]
        public async Task<ActionResult<VenueDto>> Create(CreateVenueRequest request)
        {
            var result = await _validator.ValidateAsync(request);
            if (!result.IsValid)
            {
                foreach (var error in result.Errors)
                    ModelState.AddModelError(error.PropertyName, error.ErrorMessage);

                return ValidationProblem(ModelState);
            }

            var created = await _venues.CreateAsync(request);
            return Created($"/api/venues/{created.Id}", created);
        }
    }
}
