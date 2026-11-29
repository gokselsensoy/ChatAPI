using Application.Features.BranchPolls.Commands.CreateBranchPoll;
using Application.Features.BranchPolls.Commands.DeleteBranchPoll;
using Application.Features.BranchPolls.Commands.VoteBranchPoll;
using Application.Features.BranchPolls.DTOs;
using Application.Features.BranchPolls.Queries.GetBranchPolls;
using Application.Shared.Results;
using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using OpenIddict.Validation.AspNetCore;
using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;

namespace WebApi.Controllers
{
    [Authorize(AuthenticationSchemes = OpenIddictValidationAspNetCoreDefaults.AuthenticationScheme)]
    [Route("api/branchpolls")]
    public class BranchPollController : ApiControllerBase
    {
        public BranchPollController(ISender sender) : base(sender)
        {
        }

        [HttpGet("branch/{branchId:guid}")]
        [ProducesResponseType(typeof(Result<List<BranchPollDto>>), StatusCodes.Status200OK)]
        [ProducesResponseType(StatusCodes.Status401Unauthorized)]
        public async Task<IActionResult> GetPollsByBranch(Guid branchId, CancellationToken cancellationToken)
        {
            var userId = await GetCurrentUserIdAsync(cancellationToken);
            var polls = await _sender.Send(new GetBranchPollsQuery
            {
                BranchId = branchId,
                UserId = userId
            }, cancellationToken);

            return Ok(Result<List<BranchPollDto>>.Ok(polls));
        }

        [HttpPost("branch/{branchId:guid}")]
        [ProducesResponseType(typeof(Result<Guid>), StatusCodes.Status200OK)]
        [ProducesResponseType(StatusCodes.Status400BadRequest)]
        [ProducesResponseType(StatusCodes.Status401Unauthorized)]
        public async Task<IActionResult> CreatePoll(
            Guid branchId,
            [FromBody] CreateBranchPollCommand command,
            CancellationToken cancellationToken)
        {
            command.BranchId = branchId;
            command.ActingUserId = await GetCurrentUserIdAsync(cancellationToken);

            var pollId = await _sender.Send(command, cancellationToken);
            return Ok(Result<Guid>.Ok(pollId));
        }

        [HttpPost("{pollId:guid}/vote")]
        [ProducesResponseType(typeof(Result<VoteBranchPollResponseDto>), StatusCodes.Status200OK)]
        [ProducesResponseType(StatusCodes.Status400BadRequest)]
        [ProducesResponseType(StatusCodes.Status401Unauthorized)]
        public async Task<IActionResult> Vote(
            Guid pollId,
            [FromBody] VoteBranchPollCommand command,
            CancellationToken cancellationToken)
        {
            command.PollId = pollId;
            command.UserId = await GetCurrentUserIdAsync(cancellationToken);

            var result = await _sender.Send(command, cancellationToken);
            return Ok(Result<VoteBranchPollResponseDto>.Ok(result));
        }

        [HttpDelete("{pollId:guid}")]
        [ProducesResponseType(typeof(Result<bool>), StatusCodes.Status200OK)]
        [ProducesResponseType(StatusCodes.Status401Unauthorized)]
        [ProducesResponseType(StatusCodes.Status404NotFound)]
        public async Task<IActionResult> DeletePoll(Guid pollId, CancellationToken cancellationToken)
        {
            var actingUserId = await GetCurrentUserIdAsync(cancellationToken);
            var deleted = await _sender.Send(new DeleteBranchPollCommand
            {
                PollId = pollId,
                ActingUserId = actingUserId
            }, cancellationToken);

            return Ok(Result<bool>.Ok(deleted));
        }
    }
}
