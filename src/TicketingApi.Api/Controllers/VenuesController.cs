using Microsoft.AspNetCore.Mvc;
using TicketingApi.Application.Venues;

namespace TicketingApi.Api.Controllers
{
    [ApiController]
    [Route("api/[controller]")]
    public class VenuesController : ControllerBase
    {
        private readonly IVenueService _venues;

        public VenuesController(IVenueService venues) => _venues = venues;

        [HttpGet]
        public async Task<ActionResult<List<VenueDto>>> GetAll() =>
            Ok(await _venues.GetAllAsync());

        [HttpPost]
        public async Task<ActionResult<VenueDto>> Create(CreateVenueRequest request)
        {
            var created = await _venues.CreateAsync(request);
            return Created($"/api/venues/{created.Id}", created);
        }
    }
}
