using FluentValidation;
using Microsoft.AspNetCore.Mvc;
using TicketingApi.Application.Common;
using TicketingApi.Application.Events;
using Microsoft.AspNetCore.Authorization;

namespace TicketingApi.Api.Controllers
{
    [ApiController]
    [Route("api/[controller]")]
    public class EventsController : ControllerBase
    {
        private readonly IEventService _events;
        private readonly IValidator<CreateEventRequest> _validator;

        public EventsController(IEventService events, IValidator<CreateEventRequest> validator)
        {
            _events = events;
            _validator = validator;
        }

        [HttpGet]
        public async Task<ActionResult<PagedResult<EventDto>>> GetAll([FromQuery] EventQuery query) =>
            Ok(await _events.GetAsync(query));

        [HttpGet("{id:int}")]
        public async Task<ActionResult<EventDto>> GetById(int id)
        {
            var ev = await _events.GetByIdAsync(id);
            return ev is null ? NotFound() : Ok(ev);
        }

        [Authorize(Roles = "Organizer,Admin")]
        [HttpPost]
        public async Task<ActionResult<EventDto>> Create(CreateEventRequest request)
        {
            var result = await _validator.ValidateAsync(request);
            if (!result.IsValid)
            {
                foreach (var error in result.Errors)
                    ModelState.AddModelError(error.PropertyName, error.ErrorMessage);
                return ValidationProblem(ModelState);
            }

            var created = await _events.CreateAsync(request);
            if (created is null)
                return NotFound(new ProblemDetails { Title = "Venue does not exist." });

            return CreatedAtAction(nameof(GetById), new { id = created.Id }, created);
        }
    }
}
