using Application.Features.ChatRooms.Commands.ClearChatHistory;
using Application.Features.ChatRooms.Commands.CreateBranchPublicChatRoom;
using Application.Features.ChatRooms.Commands.CreateChatRoom;
using Application.Features.ChatRooms.Commands.CreateGroupRoom;
using Application.Features.ChatRooms.Commands.DeleteChatMessage;
using Application.Features.ChatRooms.Commands.DeleteChatRoom;
using Application.Features.ChatRooms.Commands.DeleteUserChatMessages;
using Application.Features.ChatRooms.Commands.JoinChatRoom;
using Application.Features.ChatRooms.Commands.LeaveChatRoom;
using Application.Features.ChatRooms.Commands.SendMessage;
using Application.Features.ChatRooms.Commands.ToggleChatMute;
using Application.Features.ChatRooms.Commands.UpdateChatRoom;
using Application.Features.ChatRooms.DTOs;
using Application.Features.ChatRooms.Queries.GetBranchPublicRoomsForAdmin;
using Application.Features.ChatRooms.Queries.GetChatRoomMembers;
using Application.Features.ChatRooms.Queries.GetChatRoomMessages;
using Application.Features.ChatRooms.Queries.GetGroupInbox;
using Application.Features.ChatRooms.Queries.GetPrivateInbox;
using Application.Features.ChatRooms.Queries.GetPublicRoomsByBranch;
using Application.Features.ChatRooms.Queries.SearchChatRoomMessages;
using Application.Features.ChatRooms.Queries.SearchChatRoomUsers;
using Application.Features.Users.DTOs;
using Application.Features.Users.Queries.GetMyProfile;
using Application.Shared.Pagination;
using Application.Shared.Results;
using Domain.Enums;
using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using OpenIddict.Abstractions;
using OpenIddict.Validation.AspNetCore;
using System.Security.Claims;

namespace WebApi.Controllers
{
    [Authorize(AuthenticationSchemes = OpenIddictValidationAspNetCoreDefaults.AuthenticationScheme)]
    [Route("api/chatrooms")]
    public class ChatRoomController : ApiControllerBase
    {
        public ChatRoomController(ISender sender) : base(sender)
        {
        }

        [HttpGet("public")]
        [ProducesResponseType(typeof(List<ChatRoomDto>), StatusCodes.Status200OK)]
        public async Task<IActionResult> GetPublicRoomsForMyBranch(CancellationToken cancellationToken)
        {
            var user = await GetMyProfileDto();
            if (user == null) return Unauthorized();

            var rooms = await _sender.Send(new GetPublicRoomsByBranchQuery { UserId = user.Id }, cancellationToken);
            return Ok(rooms);
        }

        /// <summary>
        /// Şube yöneticisi / marka sahibi için check-in zorunluluğu olmadan seçili şubedeki public odaları listeler.
        /// </summary>
        [HttpGet("branch/{branchId:guid}/public")]
        [ProducesResponseType(typeof(Result<List<ChatRoomDto>>), StatusCodes.Status200OK)]
        public async Task<IActionResult> GetPublicRoomsByBranchForAdmin(
            Guid branchId,
            [FromQuery] string? searchTerm,
            CancellationToken cancellationToken)
        {
            var actingUserId = await GetCurrentUserIdAsync(cancellationToken);

            var rooms = await _sender.Send(new GetBranchPublicRoomsForAdminQuery
            {
                BranchId = branchId,
                ActingUserId = actingUserId,
                SearchTerm = searchTerm
            }, cancellationToken);

            return Ok(Result<List<ChatRoomDto>>.Ok(rooms));
        }

        /// <summary>
        /// Şube yöneticisi / marka sahibi için check-in zorunluluğu olmadan seçili şubeye yeni public sohbet odası oluşturur.
        /// </summary>
        [HttpPost("branch/{branchId:guid}/public")]
        [ProducesResponseType(typeof(Result<Guid>), StatusCodes.Status200OK)]
        public async Task<IActionResult> CreatePublicRoomForBranchAsAdmin(
            Guid branchId,
            [FromBody] CreateBranchPublicChatRoomRequest request,
            CancellationToken cancellationToken)
        {
            var actingUserId = await GetCurrentUserIdAsync(cancellationToken);

            var roomId = await _sender.Send(new CreateBranchPublicChatRoomCommand
            {
                BranchId = branchId,
                ActingUserId = actingUserId,
                Name = request.Name
            }, cancellationToken);

            return Ok(Result<Guid>.Ok(roomId));
        }

        /// <summary>
        /// Şube yöneticisi / marka sahibi için sohbet odasının adını günceller.
        /// </summary>
        [HttpPut("{roomId:guid}")]
        [ProducesResponseType(typeof(Result<UpdateChatRoomResult>), StatusCodes.Status200OK)]
        public async Task<IActionResult> UpdateRoom(
            Guid roomId,
            [FromBody] UpdateChatRoomRequest request,
            CancellationToken cancellationToken)
        {
            var actingUserId = await GetCurrentUserIdAsync(cancellationToken);

            var result = await _sender.Send(new UpdateChatRoomCommand
            {
                RoomId = roomId,
                ActingUserId = actingUserId,
                Name = request.Name
            }, cancellationToken);

            return Ok(Result<UpdateChatRoomResult>.Ok(result));
        }

        /// <summary>
        /// Şube yöneticisi / marka sahibi için herkese açık sohbet odasını siler (soft-delete).
        /// Şubede en az bir aktif herkese açık sohbet odası kalması zorunludur.
        /// </summary>
        [HttpDelete("{roomId:guid}")]
        [ProducesResponseType(typeof(Result<DeleteChatRoomResult>), StatusCodes.Status200OK)]
        public async Task<IActionResult> DeleteRoom(
            Guid roomId,
            CancellationToken cancellationToken)
        {
            var actingUserId = await GetCurrentUserIdAsync(cancellationToken);

            var result = await _sender.Send(new DeleteChatRoomCommand
            {
                RoomId = roomId,
                ActingUserId = actingUserId
            }, cancellationToken);

            return Ok(Result<DeleteChatRoomResult>.Ok(result));
        }

        /// <summary>
        /// Private 1:1 inbox (geo'suz) — peer + isOnline + unread.
        /// </summary>
        [HttpGet("private-inbox")]
        [ProducesResponseType(typeof(List<ChatRoomDto>), StatusCodes.Status200OK)]
        public async Task<IActionResult> GetPrivateInbox(CancellationToken cancellationToken)
        {
            var user = await GetMyProfileDto();
            if (user == null) return Unauthorized();

            var rooms = await _sender.Send(new GetPrivateInboxQuery { UserId = user.Id }, cancellationToken);
            return Ok(rooms);
        }

        /// <summary>
        /// Group inbox (geo'lu masa / özel) — unread + onlineMemberCount.
        /// </summary>
        [HttpGet("group-inbox")]
        [ProducesResponseType(typeof(List<ChatRoomDto>), StatusCodes.Status200OK)]
        public async Task<IActionResult> GetGroupInbox(CancellationToken cancellationToken)
        {
            var user = await GetMyProfileDto();
            if (user == null) return Unauthorized();

            var rooms = await _sender.Send(new GetGroupInboxQuery { UserId = user.Id }, cancellationToken);
            return Ok(rooms);
        }

        /// <summary>Eski premium-inbox yolu — private-inbox ile aynı.</summary>
        [HttpGet("premium-inbox")]
        [Obsolete("Use GET /api/chatrooms/private-inbox")]
        [ProducesResponseType(typeof(List<ChatRoomDto>), StatusCodes.Status200OK)]
        public Task<IActionResult> GetPremiumInboxAlias(CancellationToken cancellationToken) =>
            GetPrivateInbox(cancellationToken);

        [HttpPost]
        [ProducesResponseType(typeof(Guid), StatusCodes.Status201Created)]
        public async Task<IActionResult> CreateRoom([FromBody] CreateChatRoomCommand command)
        {
            var user = await GetMyProfileDto();
            if (user?.BranchId == null)
                return BadRequest("Oda oluşturmak için bir şubeye check-in yapmalısınız.");

            command.BranchId = user.BranchId.Value;
            command.RoomType = RoomType.Public;

            var roomId = await _sender.Send(command);
            return CreatedAtAction(nameof(GetMessages), new { roomId = roomId }, new { id = roomId });
        }

        /// <summary>
        /// Oda üyeleri — isOnline (hub) + lastSeenAt. Private / Group / Public.
        /// </summary>
        [HttpGet("{roomId:guid}/members")]
        [ProducesResponseType(typeof(List<ChatRoomMemberDto>), StatusCodes.Status200OK)]
        public async Task<IActionResult> GetMembers(Guid roomId, CancellationToken cancellationToken)
        {
            var user = await GetMyProfileDto();
            if (user == null) return Unauthorized();

            var members = await _sender.Send(new GetChatRoomMembersQuery
            {
                RoomId = roomId,
                RequestingUserId = user.Id
            }, cancellationToken);

            return Ok(members);
        }

        [HttpPost("join/{roomId:guid}")]
        [ProducesResponseType(StatusCodes.Status204NoContent)]
        public async Task<IActionResult> JoinRoom(Guid roomId)
        {
            var user = await GetMyProfileDto();
            if (user == null) return Unauthorized();

            await _sender.Send(new JoinChatRoomCommand { RoomId = roomId, UserId = user.Id });
            return NoContent();
        }

        [HttpPost("leave/{roomId:guid}")]
        [ProducesResponseType(StatusCodes.Status204NoContent)]
        public async Task<IActionResult> LeaveRoom(Guid roomId)
        {
            var user = await GetMyProfileDto();
            if (user == null) return Unauthorized();

            await _sender.Send(new LeaveChatRoomCommand { RoomId = roomId, UserId = user.Id });
            return NoContent();
        }

        [HttpPost("{roomId:guid}/clear")]
        [ProducesResponseType(StatusCodes.Status204NoContent)]
        public async Task<IActionResult> ClearChatHistory(Guid roomId, CancellationToken cancellationToken)
        {
            var user = await GetMyProfileDto();
            if (user == null) return Unauthorized();

            await _sender.Send(new ClearChatHistoryCommand
            {
                RoomId = roomId,
                UserId = user.Id
            }, cancellationToken);

            return NoContent();
        }

        [HttpPut("{roomId:guid}/mute")]
        [ProducesResponseType(typeof(ToggleChatMuteResponse), StatusCodes.Status200OK)]
        public async Task<IActionResult> ToggleMute(
            Guid roomId,
            [FromBody] ToggleChatMuteRequest request,
            CancellationToken cancellationToken)
        {
            var user = await GetMyProfileDto();
            if (user == null) return Unauthorized();

            var isMuted = await _sender.Send(new ToggleChatMuteCommand
            {
                RoomId = roomId,
                UserId = user.Id,
                IsMuted = request.IsMuted
            }, cancellationToken);

            return Ok(new ToggleChatMuteResponse { IsMuted = isMuted });
        }

        [HttpGet("messages/{roomId:guid}")]
        [ProducesResponseType(typeof(PaginatedResponse<ChatRoomMessageDto>), StatusCodes.Status200OK)]
        public async Task<IActionResult> GetMessages(Guid roomId, [FromQuery] PaginatedRequest pagination)
        {
            var messages = await _sender.Send(new GetChatMessagesQuery
            {
                RoomId = roomId,
                PageNumber = pagination.PageNumber,
                PageSize = pagination.PageSize
            });
            return Ok(messages);
        }

        /// <summary>
        /// Şube yöneticisi / marka sahibi için oda içi mesaj arama veya belirli kullanıcının mesajlarını listeleme.
        /// </summary>
        [HttpGet("{roomId:guid}/messages/search")]
        [ProducesResponseType(typeof(Result<PaginatedResponse<ChatRoomMessageDto>>), StatusCodes.Status200OK)]
        public async Task<IActionResult> SearchMessagesForAdmin(
            Guid roomId,
            [FromQuery] PaginatedRequest pagination,
            [FromQuery] string? searchTerm = null,
            [FromQuery] Guid? senderUserId = null,
            CancellationToken cancellationToken = default)
        {
            var actingUserId = await GetCurrentUserIdAsync(cancellationToken);

            var result = await _sender.Send(new SearchChatRoomMessagesQuery
            {
                RoomId = roomId,
                ActingUserId = actingUserId,
                SearchTerm = searchTerm,
                SenderUserId = senderUserId,
                PageNumber = pagination.PageNumber,
                PageSize = pagination.PageSize
            }, cancellationToken);

            return Ok(Result<PaginatedResponse<ChatRoomMessageDto>>.Ok(result));
        }

        /// <summary>
        /// Şube yöneticisi / marka sahibi için odada mesaj yazmış kullanıcıları arar.
        /// </summary>
        [HttpGet("{roomId:guid}/users/search")]
        [ProducesResponseType(typeof(Result<List<ChatRoomSearchUserDto>>), StatusCodes.Status200OK)]
        public async Task<IActionResult> SearchUsersInRoomForAdmin(
            Guid roomId,
            [FromQuery] string? query = null,
            CancellationToken cancellationToken = default)
        {
            var actingUserId = await GetCurrentUserIdAsync(cancellationToken);

            var users = await _sender.Send(new SearchChatRoomUsersQuery
            {
                RoomId = roomId,
                ActingUserId = actingUserId,
                Query = query
            }, cancellationToken);

            return Ok(Result<List<ChatRoomSearchUserDto>>.Ok(users));
        }

        /// <summary>
        /// Public / Group / Private odaya mesaj gönderir.
        /// WhatsApp tarzı yanıt için body'de replyToMessageId verin (aynı oda, kendi mesajı dahil).
        /// SignalR ReceiveMessage: gönderene isMine=true, diğerlerine isMine=false.
        /// </summary>
        [HttpPost("messages/{roomId:guid}")]
        [ProducesResponseType(typeof(ChatRoomMessageDto), StatusCodes.Status201Created)]
        public async Task<IActionResult> SendMessage(Guid roomId, [FromBody] SendMessageRequest request)
        {
            var user = await GetMyProfileDto();
            if (user == null) return Unauthorized();

            var messageDto = await _sender.Send(new SendMessageCommand
            {
                RoomId = roomId,
                Message = request.Message,
                ReplyToMessageId = request.ReplyToMessageId,
                SenderUserId = user.Id,
                SenderUserName = user.UserName
            });

            return CreatedAtAction(nameof(GetMessages), new { roomId = roomId }, messageDto);
        }

        /// <summary>
        /// Şube yöneticisi / marka sahibi için odadaki tek bir mesajı siler (soft-delete) ve SignalR MessageDeleted yayınlar.
        /// </summary>
        [HttpDelete("{roomId:guid}/messages/{messageId:guid}")]
        [ProducesResponseType(typeof(Result<bool>), StatusCodes.Status200OK)]
        public async Task<IActionResult> DeleteMessage(
            Guid roomId,
            Guid messageId,
            CancellationToken cancellationToken)
        {
            var actingUserId = await GetCurrentUserIdAsync(cancellationToken);

            var deleted = await _sender.Send(new DeleteChatMessageCommand
            {
                RoomId = roomId,
                MessageId = messageId,
                ActingUserId = actingUserId
            }, cancellationToken);

            return Ok(Result<bool>.Ok(deleted));
        }

        /// <summary>
        /// Şube yöneticisi / marka sahibi için belirtilen kullanıcının yalnızca bu odadaki tüm mesajlarını siler ve SignalR UserMessagesDeleted yayınlar.
        /// </summary>
        [HttpDelete("{roomId:guid}/users/{userId:guid}/messages")]
        [ProducesResponseType(typeof(Result<DeleteUserChatMessagesResponse>), StatusCodes.Status200OK)]
        public async Task<IActionResult> DeleteUserMessagesInRoom(
            Guid roomId,
            Guid userId,
            CancellationToken cancellationToken)
        {
            var actingUserId = await GetCurrentUserIdAsync(cancellationToken);

            var deletedCount = await _sender.Send(new DeleteUserChatMessagesCommand
            {
                RoomId = roomId,
                TargetUserId = userId,
                ActingUserId = actingUserId
            }, cancellationToken);

            return Ok(Result<DeleteUserChatMessagesResponse>.Ok(new DeleteUserChatMessagesResponse
            {
                DeletedCount = deletedCount
            }));
        }

        /// <summary>Çok kişilik Group (geo'lu) odası.</summary>
        [HttpPost("create-group-room")]
        [ProducesResponseType(typeof(Guid), StatusCodes.Status201Created)]
        public async Task<IActionResult> CreateGroupRoom([FromBody] CreateGroupRoomCommand command)
        {
            var user = await GetMyProfileDto();
            if (user?.BranchId == null)
                return BadRequest("Grup oluşturmak için önce bir şubeye check-in yapmalısınız.");

            command.CreatorUserId = user.Id;
            command.BranchId = user.BranchId.Value;

            var roomId = await _sender.Send(command);
            return CreatedAtAction(nameof(GetMessages), new { roomId = roomId }, new { id = roomId });
        }

        private async Task<UserDto?> GetMyProfileDto()
        {
            var identityIdString = User.FindFirstValue(OpenIddictConstants.Claims.Subject)
                                ?? User.FindFirstValue(ClaimTypes.NameIdentifier)
                                ?? User.FindFirstValue("sub");

            if (string.IsNullOrEmpty(identityIdString) || !Guid.TryParse(identityIdString, out var identityId))
                return null;

            try
            {
                return await _sender.Send(new GetMyProfileQuery { IdentityId = identityId });
            }
            catch (Exception)
            {
                return null;
            }
        }
    }

    public class SendMessageRequest
    {
        public string Message { get; set; } = string.Empty;

        /// <summary>
        /// WhatsApp tarzı yanıt: bu odadaki mesajın id'si. Normal mesaj için null/omit.
        /// Kendi mesajına da yanıt verilebilir.
        /// </summary>
        public Guid? ReplyToMessageId { get; set; }
    }

    public class ToggleChatMuteRequest
    {
        public bool IsMuted { get; set; }
    }

    public class ToggleChatMuteResponse
    {
        public bool IsMuted { get; set; }
    }

    public class CreateBranchPublicChatRoomRequest
    {
        public string Name { get; set; } = string.Empty;
    }

    public class UpdateChatRoomRequest
    {
        public string Name { get; set; } = string.Empty;
    }

    public class DeleteUserChatMessagesResponse
    {
        public int DeletedCount { get; set; }
    }
}
