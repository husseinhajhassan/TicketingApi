using FluentValidation;
using Microsoft.AspNetCore.Mvc;
using TicketingApi.Application.Common;
using TicketingApi.Application.Events;
using Microsoft.AspNetCore.Authorization;
using System.Security.Claims;

namespace TicketingApi.Api.Controllers
{
    [ApiController]
    [Route("api/[controller]")]
    public class EventsController : ControllerBase
    {
        private readonly IEventService _events;
        private readonly IValidator<CreateEventRequest> _createValidator;
        private readonly IValidator<UpdateEventRequest> _updateValidator;

        public EventsController(
            IEventService events,
            IValidator<CreateEventRequest> createValidator,
            IValidator<UpdateEventRequest> updateValidator)
        {
            _events = events;
            _createValidator = createValidator;
            _updateValidator = updateValidator;
        }

        private int CurrentUserId => int.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier)!);
        private bool IsAdmin => User.IsInRole("Admin");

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
            var result = await _createValidator.ValidateAsync(request);
            if (!result.IsValid)
            {
                foreach (var error in result.Errors)
                    ModelState.AddModelError(error.PropertyName, error.ErrorMessage);
                return ValidationProblem(ModelState);
            }

            var created = await _events.CreateAsync(request, CurrentUserId);
            if (created is null)
                return NotFound(new ProblemDetails { Title = "Venue does not exist." });

            return CreatedAtAction(nameof(GetById), new { id = created.Id }, created);
        }

        [Authorize(Roles = "Organizer,Admin")]
        [HttpPut("{id:int}")]
        public async Task<IActionResult> Update(int id, UpdateEventRequest request)
        {
            var result = await _updateValidator.ValidateAsync(request);
            if (!result.IsValid)
            {
                foreach (var error in result.Errors)
                    ModelState.AddModelError(error.PropertyName, error.ErrorMessage);
                return ValidationProblem(ModelState);
            }

            var outcome = await _events.UpdateAsync(id, request, CurrentUserId, IsAdmin);
            return outcome switch
            {
                ServiceResult.NotFound => NotFound(),
                ServiceResult.Forbidden => Forbid(),
                _ => NoContent()
            };
        }

        [Authorize(Roles = "Organizer,Admin")]
        [HttpDelete("{id:int}")]
        public async Task<IActionResult> Delete(int id)
        {
            var outcome = await _events.DeleteAsync(id, CurrentUserId, IsAdmin);
            return outcome switch
            {
                ServiceResult.NotFound => NotFound(),
                ServiceResult.Forbidden => Forbid(),
                _ => NoContent()
            };
        }
    }
}
