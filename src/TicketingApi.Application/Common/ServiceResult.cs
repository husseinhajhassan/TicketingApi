using System;
using System.Collections.Generic;
using System.Text;

namespace TicketingApi.Application.Common
{
    public enum ServiceResult { Success, NotFound, Forbidden, Conflict, Invalid, Expired, PaymentFailed }
}
