using System;
using System.Collections.Generic;
using System.Text;
using FluentValidation;

namespace TicketingApi.Application.Events
{
    public class CreateEventRequestValidator : AbstractValidator<CreateEventRequest>
    {
        public CreateEventRequestValidator()
        {
            RuleFor(x => x.Title).NotEmpty().MaximumLength(200);
            RuleFor(x => x.StartsAt).GreaterThan(DateTime.UtcNow)
                .WithMessage("Event must start in the future.");
            RuleFor(x => x.TicketPrice).GreaterThanOrEqualTo(0);
            RuleFor(x => x.VenueId).GreaterThan(0);
        }
    }

}
