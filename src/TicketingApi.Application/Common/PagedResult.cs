using System;
using System.Collections.Generic;
using System.Text;

namespace TicketingApi.Application.Common
{
    public record PagedResult<T>(List<T> Items, int Page, int PageSize, int TotalCount)
    {
        public int TotalPages => (int)Math.Ceiling(TotalCount / (double)PageSize);
    }

}
