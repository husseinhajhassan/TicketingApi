using FluentValidation;
using Microsoft.AspNetCore.Mvc;
using TicketingApi.Application.Auth;
using Microsoft.AspNetCore.RateLimiting;

namespace TicketingApi.Api.Controllers
{
    [ApiController]
    [Route("api/[controller]")]
    public class AuthController : ControllerBase
    {
        private readonly IAuthService _auth;
        private readonly IValidator<RegisterRequest> _validator;

        public AuthController(IAuthService auth, IValidator<RegisterRequest> validator)
        {
            _auth = auth;
            _validator = validator;
        }

        [EnableRateLimiting("auth")]
        [HttpPost("register")]
        public async Task<ActionResult<AuthResponse>> Register(RegisterRequest request)
        {
            var result = await _validator.ValidateAsync(request);
            if (!result.IsValid)
            {
                foreach (var error in result.Errors)
                    ModelState.AddModelError(error.PropertyName, error.ErrorMessage);
                return ValidationProblem(ModelState);
            }

            var response = await _auth.RegisterAsync(request);
            if (response is null)
                return Conflict(new ProblemDetails { Title = "Email is already registered." });

            return Ok(response);
        }

        [EnableRateLimiting("auth")]
        [HttpPost("login")]
        public async Task<ActionResult<AuthResponse>> Login(LoginRequest request)
        {
            var response = await _auth.LoginAsync(request);
            if (response is null)
                return Unauthorized(new ProblemDetails { Title = "Invalid email or password." });

            return Ok(response);
        }

        [EnableRateLimiting("auth")]
        [HttpPost("refresh")]
        public async Task<ActionResult<AuthResponse>> Refresh(RefreshRequest request)
        {
            var response = await _auth.RefreshAsync(request.RefreshToken);
            if (response is null)
                return Unauthorized(new ProblemDetails { Title = "Invalid or expired refresh token." });

            return Ok(response);
        }

        [HttpPost("logout")]
        public async Task<IActionResult> Logout(RefreshRequest request)
        {
            await _auth.LogoutAsync(request.RefreshToken);
            return NoContent();
        }

    }

}
