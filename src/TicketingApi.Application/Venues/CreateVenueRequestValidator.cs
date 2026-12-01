using System;
using System.Collections.Generic;
using System.Text;
using FluentValidation;

namespace TicketingApi.Application.Venues
{
    public class CreateVenueRequestValidator : AbstractValidator<CreateVenueRequest>
    {
        public CreateVenueRequestValidator()
        {
            RuleFor(x => x.Name)
                .NotEmpty()
                .MaximumLength(100);

            RuleFor(x => x.City)
                .NotEmpty()
                .MaximumLength(100);
        }
    }
}
