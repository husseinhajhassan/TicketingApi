using System.Security.Claims;
using FluentValidation;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using TicketingApi.Application.Common;
using TicketingApi.Application.Payments;
using Microsoft.AspNetCore.RateLimiting;

namespace TicketingApi.Api.Controllers
{
    [ApiController]
    [Authorize]
    [Route("api/reservations/{reservationId:int}/pay")]
    public class PaymentsController : ControllerBase
    {
        private readonly IPaymentService _payments;
        private readonly IValidator<PayRequest> _validator;

        public PaymentsController(IPaymentService payments, IValidator<PayRequest> validator)
        {
            _payments = payments;
            _validator = validator;
        }

        private int CurrentUserId => int.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier)!);

        [EnableRateLimiting("booking")]
        [HttpPost]
        public async Task<IActionResult> Pay(int reservationId, PayRequest request)
        {
            var validation = await _validator.ValidateAsync(request);
            if (!validation.IsValid)
            {
                foreach (var error in validation.Errors)
                    ModelState.AddModelError(error.PropertyName, error.ErrorMessage);
                return ValidationProblem(ModelState);
            }

            var (result, payment) = await _payments.PayAsync(reservationId, request, CurrentUserId);
            return result switch
            {
                ServiceResult.NotFound => NotFound(),
                ServiceResult.Expired => Conflict(new ProblemDetails
                { Title = "The hold has expired. Please reserve the seat again." }),
                ServiceResult.Conflict => Conflict(new ProblemDetails
                { Title = "This reservation can no longer be paid." }),
                ServiceResult.PaymentFailed => StatusCode(StatusCodes.Status402PaymentRequired, payment),
                _ => Ok(payment)
            };
        }
    }
}
