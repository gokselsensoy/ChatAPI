using Application.Features.Branchs.Commands.UpdateBranchUserRole;
using Application.Features.Branchs.DTOs;
using Application.Features.Branchs.Queries.GetBranchUserDetail;
using Application.Features.Branchs.Queries.GetBranchUsers;
using Application.Shared.Pagination;
using Application.Shared.Results;
using Domain.Enums;
using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using OpenIddict.Validation.AspNetCore;
using WebApi.Contracts;

namespace WebApi.Controllers
{
    [Authorize(AuthenticationSchemes = OpenIddictValidationAspNetCoreDefaults.AuthenticationScheme)]
    [Route("api/branches/{branchId:guid}/users")]
    public class BranchUsersController : ApiControllerBase
    {
        public BranchUsersController(ISender sender) : base(sender)
        {
        }

        /// <summary>
        /// Şube yöneticisi / marka sahibi için aktif şubedeki kullanıcıları (kadro, aktif check-in müşterileri ve yasaklılar)
        /// rol grubuna ve arama metnine göre sayfalı olarak listeler.
        /// </summary>
        [HttpGet]
        [ProducesResponseType(typeof(Result<PaginatedResponse<BranchUserListItemDto>>), StatusCodes.Status200OK)]
        public async Task<IActionResult> GetBranchUsers(
            Guid branchId,
            [FromQuery] PaginatedRequest pagination,
            [FromQuery] BranchUserFilterGroup filter = BranchUserFilterGroup.All,
            [FromQuery] string? searchTerm = null,
            CancellationToken cancellationToken = default)
        {
            var actingUserId = await GetCurrentUserIdAsync(cancellationToken);

            var result = await _sender.Send(new GetBranchUsersQuery
            {
                BranchId = branchId,
                ActingUserId = actingUserId,
                Filter = filter,
                SearchTerm = searchTerm,
                PageNumber = pagination.PageNumber,
                PageSize = pagination.PageSize
            }, cancellationToken);

            return Ok(Result<PaginatedResponse<BranchUserListItemDto>>.Ok(result));
        }

        /// <summary>
        /// Şube yöneticisi / marka sahibi için seçilen kullanıcının şube bazlı rol, check-in, aktif yasak ve yetki bilgilerini döner.
        /// </summary>
        [HttpGet("{userId:guid}")]
        [ProducesResponseType(typeof(Result<BranchUserDetailDto>), StatusCodes.Status200OK)]
        [ProducesResponseType(StatusCodes.Status404NotFound)]
        public async Task<IActionResult> GetBranchUserDetail(
            Guid branchId,
            Guid userId,
            CancellationToken cancellationToken = default)
        {
            var actingUserId = await GetCurrentUserIdAsync(cancellationToken);

            var detail = await _sender.Send(new GetBranchUserDetailQuery
            {
                BranchId = branchId,
                TargetUserId = userId,
                ActingUserId = actingUserId
            }, cancellationToken);

            return Ok(Result<BranchUserDetailDto>.Ok(detail));
        }

        /// <summary>
        /// Kullanıcının ilgili şubedeki rolünü (Customer, Staff, Manager) yetki hiyerarşisine uygun şekilde günceller.
        /// </summary>
        [HttpPut("{userId:guid}/role")]
        [ProducesResponseType(typeof(Result<BranchUserDetailDto>), StatusCodes.Status200OK)]
        [ProducesResponseType(StatusCodes.Status400BadRequest)]
        [ProducesResponseType(StatusCodes.Status404NotFound)]
        public async Task<IActionResult> UpdateBranchUserRole(
            Guid branchId,
            Guid userId,
            [FromBody] UpdateBranchUserRoleRequest request,
            CancellationToken cancellationToken = default)
        {
            var actingUserId = await GetCurrentUserIdAsync(cancellationToken);

            var updated = await _sender.Send(new UpdateBranchUserRoleCommand
            {
                BranchId = branchId,
                TargetUserId = userId,
                ActingUserId = actingUserId,
                Role = request.Role
            }, cancellationToken);

            return Ok(Result<BranchUserDetailDto>.Ok(updated));
        }
    }
}
