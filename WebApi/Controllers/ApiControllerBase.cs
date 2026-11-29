using Application.Features.Users.Queries.GetUserByIdentityId;
using MediatR;
using Microsoft.AspNetCore.Mvc;
using System;
using System.Security.Claims;
using System.Threading;
using System.Threading.Tasks;

namespace WebApi.Controllers
{
    [ApiController]
    public abstract class ApiControllerBase : ControllerBase
    {
        protected readonly ISender _sender;

        protected ApiControllerBase(ISender sender)
        {
            _sender = sender;
        }

        protected async Task<Guid> GetCurrentUserIdAsync(CancellationToken cancellationToken = default)
        {
            var identityIdClaim = User.FindFirst("sub")?.Value
                ?? User.FindFirst(ClaimTypes.NameIdentifier)?.Value;

            if (string.IsNullOrWhiteSpace(identityIdClaim) || !Guid.TryParse(identityIdClaim, out var identityId))
                throw new UnauthorizedAccessException("Geçersiz veya eksik kimlik doğrulama token'ı.");

            var user = await _sender.Send(new GetUserByIdentityIdQuery
            {
                IdentityId = identityId
            }, cancellationToken);

            if (user == null)
                throw new UnauthorizedAccessException("Kullanıcı doğrulanamadı.");

            return user.Id;
        }
    }
}
