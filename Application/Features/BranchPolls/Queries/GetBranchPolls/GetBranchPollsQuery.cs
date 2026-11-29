using Application.Features.BranchPolls.DTOs;
using MediatR;
using System;
using System.Collections.Generic;

namespace Application.Features.BranchPolls.Queries.GetBranchPolls
{
    public class GetBranchPollsQuery : IRequest<List<BranchPollDto>>
    {
        public Guid BranchId { get; set; }
        public Guid UserId { get; set; }
    }
}
