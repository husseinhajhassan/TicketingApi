using System;
using System.Collections.Generic;
using System.Text;
using FluentValidation;

namespace TicketingApi.Application.Payments
{
    public class PayRequestValidator : AbstractValidator<PayRequest>
    {
        public PayRequestValidator()
        {
            RuleFor(x => x.PaymentToken).NotEmpty().MaximumLength(100);
        }
    }
}
