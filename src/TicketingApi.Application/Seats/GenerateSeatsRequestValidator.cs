using System;
using System.Collections.Generic;
using System.Text;
using FluentValidation;

namespace TicketingApi.Application.Seats
{
    public class GenerateSeatsRequestValidator : AbstractValidator<GenerateSeatsRequest>
    {
        public GenerateSeatsRequestValidator()
        {
            RuleFor(x => x.Rows).InclusiveBetween(1, 26);          // rows A to Z
            RuleFor(x => x.SeatsPerRow).InclusiveBetween(1, 100);
        }
    }
}
