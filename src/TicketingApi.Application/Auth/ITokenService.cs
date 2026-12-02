using System;
using System.Collections.Generic;
using System.Text;
using TicketingApi.Domain.Entities;

namespace TicketingApi.Application.Auth
{
    public interface ITokenService
    {
        (string Token, DateTime ExpiresAt) CreateToken(User user);
    }

}
