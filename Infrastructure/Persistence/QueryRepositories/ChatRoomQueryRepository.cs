using Application.Abstractions.QueryRepositories;
using Application.Features.ChatRooms.DTOs;
using Application.Shared.Pagination;
using AutoMapper;
using AutoMapper.QueryableExtensions;
using Domain.Enums;
using Infrastructure.Persistence.Context;
using Microsoft.EntityFrameworkCore;

namespace Infrastructure.Persistence.QueryRepositories
{
    public class ChatRoomQueryRepository : IChatRoomQueryRepository
    {
        private readonly ApplicationDbContext _context;
        private readonly IMapper _mapper;
        private readonly IBranchQueryRepository _branchQueryRepository;

        public ChatRoomQueryRepository(
            ApplicationDbContext context,
            IMapper mapper,
            IBranchQueryRepository branchQueryRepository)
        {
            _context = context;
            _mapper = mapper;
            _branchQueryRepository = branchQueryRepository;
        }

        public async Task<List<ChatRoomDto>> GetPublicRoomsByBranchIdAsync(
            Guid branchId,
            Guid currentUserId,
            string? searchTerm = null,
            CancellationToken cancellationToken = default)
        {
            var query = _context.ChatRooms
                .AsNoTracking()
                .Where(cr => cr.BranchId == branchId && cr.RoomType == RoomType.Public && !cr.IsDeleted);

            if (!string.IsNullOrWhiteSpace(searchTerm))
            {
                var pattern = $"%{searchTerm.Trim()}%";
                query = query.Where(cr => EF.Functions.ILike(cr.Name, pattern));
            }

            var rooms = await query
                .OrderBy(cr => cr.Name)
                .Select(cr => new
                {
                    Room = cr,
                    MemberCount = cr.ChatRoomUserMaps.Count,
                    MemberUserIds = cr.ChatRoomUserMaps.Select(m => m.UserId).ToList(),
                    LastMessage = cr.Messages
                        .Where(m => !m.IsDeleted && m.CreatedDate >= DateTime.UtcNow.AddHours(-2))
                        .OrderByDescending(m => m.CreatedDate)
                        .Select(m => new { m.Message, m.CreatedDate, m.SenderUserId })
                        .FirstOrDefault(),
                    LastReadAt = cr.ChatRoomUserMaps
                        .Where(m => m.UserId == currentUserId)
                        .Select(m => m.LastReadAt)
                        .FirstOrDefault(),
                    UnreadCount = cr.ChatRoomUserMaps.Any(m => m.UserId == currentUserId)
                        ? cr.Messages.Count(msg =>
                            !msg.IsDeleted
                            && msg.CreatedDate >= DateTime.UtcNow.AddHours(-2)
                            && msg.CreatedDate > (cr.ChatRoomUserMaps
                                .Where(m => m.UserId == currentUserId)
                                .Select(m => m.LastReadAt)
                                .FirstOrDefault() ?? DateTime.MinValue)
                            && msg.SenderUserId != currentUserId)
                        : cr.Messages.Count(msg =>
                            !msg.IsDeleted
                            && msg.CreatedDate >= DateTime.UtcNow.AddHours(-2)
                            && msg.SenderUserId != currentUserId)
                })
                .ToListAsync(cancellationToken);

            return rooms.Select(x =>
            {
                var lastAt = x.LastMessage?.CreatedDate;
                var lastRead = x.LastReadAt;
                var hasNew = lastAt.HasValue && (!lastRead.HasValue || lastAt > lastRead);

                return new ChatRoomDto
                {
                    Id = x.Room.Id,
                    Name = x.Room.Name,
                    RoomType = x.Room.RoomType.ToString(),
                    BranchId = x.Room.BranchId,
                    MemberCount = x.MemberCount,
                    LastMessagePreview = TruncatePreview(x.LastMessage?.Message),
                    LastMessageAt = lastAt,
                    LastMessageSenderUserId = x.LastMessage?.SenderUserId,
                    HasNew = hasNew,
                    UnreadCount = x.UnreadCount
                };
            }).ToList();
        }

        public Task<List<ChatRoomDto>> GetPrivateInboxAsync(
            Guid userId,
            CancellationToken cancellationToken = default)
        {
            return GetMemberInboxAsync(userId, RoomType.Private, includePeer: true, cancellationToken);
        }

        public Task<List<ChatRoomDto>> GetGroupInboxAsync(
            Guid userId,
            CancellationToken cancellationToken = default)
        {
            return GetMemberInboxAsync(userId, RoomType.Group, includePeer: false, cancellationToken);
        }

        public async Task<Dictionary<Guid, List<Guid>>> GetMemberUserIdsByRoomIdsAsync(
            IEnumerable<Guid> roomIds,
            CancellationToken cancellationToken = default)
        {
            var ids = roomIds.Distinct().ToList();
            if (ids.Count == 0)
                return new Dictionary<Guid, List<Guid>>();

            var rows = await _context.Set<Domain.Entities.ChatRoomUserMap>()
                .AsNoTracking()
                .Where(m => ids.Contains(m.ChatRoomId))
                .Select(m => new { m.ChatRoomId, m.UserId })
                .ToListAsync(cancellationToken);

            return rows
                .GroupBy(r => r.ChatRoomId)
                .ToDictionary(g => g.Key, g => g.Select(x => x.UserId).ToList());
        }

        public async Task<List<ChatRoomMemberDto>> GetMembersForRoomAsync(
            Guid roomId,
            CancellationToken cancellationToken = default)
        {
            return await _context.Set<Domain.Entities.ChatRoomUserMap>()
                .AsNoTracking()
                .Where(m => m.ChatRoomId == roomId)
                .Select(m => new ChatRoomMemberDto
                {
                    UserId = m.UserId,
                    UserName = m.User!.UserName,
                    FileId = m.User.FileId,
                    LastSeenAt = m.User.LastSeenAt,
                    JoinedAt = m.JoinedAt,
                    IsMuted = m.IsMuted,
                    BranchName = m.ChatRoom != null && m.ChatRoom.Branch != null
                        ? m.ChatRoom.Branch.Name
                        : null
                })
                .ToListAsync(cancellationToken);
        }

        private async Task<List<ChatRoomDto>> GetMemberInboxAsync(
            Guid userId,
            RoomType roomType,
            bool includePeer,
            CancellationToken cancellationToken)
        {
            var rooms = await _context.ChatRooms
                .AsNoTracking()
                .Where(cr =>
                    !cr.IsDeleted
                    && cr.RoomType == roomType
                    && cr.ChatRoomUserMaps.Any(m => m.UserId == userId))
                .Select(cr => new
                {
                    Room = cr,
                    BranchName = cr.Branch != null ? cr.Branch.Name : null,
                    MemberCount = cr.ChatRoomUserMaps.Count,
                    IsMuted = cr.ChatRoomUserMaps
                        .Where(m => m.UserId == userId)
                        .Select(m => m.IsMuted)
                        .FirstOrDefault(),
                    ClearedAt = cr.ChatRoomUserMaps
                        .Where(m => m.UserId == userId)
                        .Select(m => m.ClearedAt)
                        .FirstOrDefault(),
                    LastMessage = cr.Messages
                        .Where(m => m.CreatedDate > (cr.ChatRoomUserMaps
                            .Where(map => map.UserId == userId)
                            .Select(map => map.ClearedAt)
                            .FirstOrDefault() ?? DateTime.MinValue))
                        .OrderByDescending(m => m.CreatedDate)
                        .Select(m => new { m.Message, m.CreatedDate, m.SenderUserId })
                        .FirstOrDefault(),
                    LastReadAt = cr.ChatRoomUserMaps
                        .Where(m => m.UserId == userId)
                        .Select(m => m.LastReadAt)
                        .FirstOrDefault(),
                    UnreadCount = cr.Messages.Count(msg =>
                        msg.SenderUserId != userId
                        && msg.CreatedDate > (cr.ChatRoomUserMaps
                            .Where(m => m.UserId == userId)
                            .Select(m => m.ClearedAt)
                            .FirstOrDefault() ?? DateTime.MinValue)
                        && msg.CreatedDate > (cr.ChatRoomUserMaps
                            .Where(m => m.UserId == userId)
                            .Select(m => m.LastReadAt)
                            .FirstOrDefault() ?? DateTime.MinValue)),
                    Peer = includePeer
                        ? cr.ChatRoomUserMaps
                            .Where(m => m.UserId != userId)
                            .Select(m => new
                            {
                                m.UserId,
                                m.User!.UserName,
                                m.User.FileId,
                                m.User.LastSeenAt
                            })
                            .FirstOrDefault()
                        : null
                })
                .ToListAsync(cancellationToken);

            return rooms
                .Select(x =>
                {
                    var lastAt = x.LastMessage?.CreatedDate;
                    var hasNew = x.UnreadCount > 0;

                    return new ChatRoomDto
                    {
                        Id = x.Room.Id,
                        Name = x.Room.Name,
                        RoomType = x.Room.RoomType.ToString(),
                        BranchId = x.Room.BranchId,
                        BranchName = x.BranchName,
                        MemberCount = x.MemberCount,
                        IsMuted = x.IsMuted,
                        LastMessagePreview = TruncatePreview(x.LastMessage?.Message),
                        LastMessageAt = lastAt,
                        LastMessageSenderUserId = x.LastMessage?.SenderUserId,
                        HasNew = hasNew,
                        UnreadCount = x.UnreadCount,
                        PeerUserId = x.Peer?.UserId,
                        PeerUserName = x.Peer?.UserName,
                        PeerFileId = x.Peer?.FileId,
                        LastSeenAt = x.Peer?.LastSeenAt
                    };
                })
                .OrderByDescending(r => r.LastMessageAt ?? DateTime.MinValue)
                .ToList();
        }

        public async Task<PaginatedResponse<ChatRoomMessageDto>> GetMessagesForRoomAsync(
            Guid roomId,
            Guid branchId,
            RoomType roomType,
            PaginatedRequest pagination,
            Guid currentUserId,
            DateTime? previousLastReadAt = null,
            CancellationToken cancellationToken = default)
        {
            var query = _context.ChatRoomMessages
                            .AsNoTracking()
                            .Where(m => m.ChatRoomId == roomId && !m.IsDeleted);

            if (roomType == RoomType.Public)
            {
                query = query.Where(m => m.CreatedDate >= DateTime.UtcNow.AddHours(-2));
            }
            else
            {
                var clearedAt = await _context.Set<Domain.Entities.ChatRoomUserMap>()
                    .AsNoTracking()
                    .Where(m => m.ChatRoomId == roomId && m.UserId == currentUserId)
                    .Select(m => m.ClearedAt)
                    .FirstOrDefaultAsync(cancellationToken);

                if (clearedAt.HasValue)
                {
                    query = query.Where(m => m.CreatedDate > clearedAt.Value);
                }
            }

            var count = await query.CountAsync(cancellationToken);
            var items = await query
                .OrderByDescending(m => m.CreatedDate)
                .ProjectTo<ChatRoomMessageDto>(_mapper.ConfigurationProvider, cancellationToken)
                .Skip((pagination.PageNumber - 1) * pagination.PageSize)
                .Take(pagination.PageSize)
                .ToListAsync(cancellationToken);

            var adminTagUserIds = await _branchQueryRepository.GetBranchPrivilegedUserIdsAsync(branchId, cancellationToken);

            foreach (var item in items)
            {
                item.IsMine = item.SenderUserId == currentUserId;
                item.IsUnread = !item.IsMine
                    && (!previousLastReadAt.HasValue || item.CreatedDate > previousLastReadAt.Value);
                item.ReplyToIsMine = item.ReplyToSenderUserId.HasValue
                    && item.ReplyToSenderUserId.Value == currentUserId;
                item.SenderRole = adminTagUserIds.Contains(item.SenderUserId) ? "Admin" : "Müşteri";

                item.Reactions = item.RawReactions
                    .GroupBy(r => r.Emoji)
                    .Select(g => new MessageReactionDto
                    {
                        Emoji = g.Key,
                        Count = g.Count(),
                        HasReacted = g.Any(r => r.UserId == currentUserId)
                    })
                    .ToList();
            }

            return new PaginatedResponse<ChatRoomMessageDto>(items, count, pagination.PageNumber, pagination.PageSize);
        }

        public async Task<PaginatedResponse<ChatRoomMessageDto>> SearchMessagesForAdminAsync(
            Guid roomId,
            Guid branchId,
            Guid currentUserId,
            string? searchTerm,
            Guid? senderUserId,
            PaginatedRequest pagination,
            CancellationToken cancellationToken = default)
        {
            var query = _context.ChatRoomMessages
                .AsNoTracking()
                .Where(m => m.ChatRoomId == roomId && !m.IsDeleted);

            if (senderUserId.HasValue && senderUserId.Value != Guid.Empty)
            {
                query = query.Where(m => m.SenderUserId == senderUserId.Value);
            }

            if (!string.IsNullOrWhiteSpace(searchTerm))
            {
                var pattern = $"%{searchTerm.Trim()}%";
                query = query.Where(m => EF.Functions.ILike(m.Message, pattern));
            }

            var count = await query.CountAsync(cancellationToken);
            var items = await query
                .OrderByDescending(m => m.CreatedDate)
                .ProjectTo<ChatRoomMessageDto>(_mapper.ConfigurationProvider, cancellationToken)
                .Skip((pagination.PageNumber - 1) * pagination.PageSize)
                .Take(pagination.PageSize)
                .ToListAsync(cancellationToken);

            var adminTagUserIds = await _branchQueryRepository.GetBranchPrivilegedUserIdsAsync(branchId, cancellationToken);

            foreach (var item in items)
            {
                item.IsMine = item.SenderUserId == currentUserId;
                item.IsUnread = false;
                item.ReplyToIsMine = item.ReplyToSenderUserId.HasValue
                    && item.ReplyToSenderUserId.Value == currentUserId;
                item.SenderRole = adminTagUserIds.Contains(item.SenderUserId) ? "Admin" : "Müşteri";

                item.Reactions = item.RawReactions
                    .GroupBy(r => r.Emoji)
                    .Select(g => new MessageReactionDto
                    {
                        Emoji = g.Key,
                        Count = g.Count(),
                        HasReacted = g.Any(r => r.UserId == currentUserId)
                    })
                    .ToList();
            }

            return new PaginatedResponse<ChatRoomMessageDto>(items, count, pagination.PageNumber, pagination.PageSize);
        }

        public async Task<List<ChatRoomSearchUserDto>> SearchUsersInRoomForAdminAsync(
            Guid roomId,
            string? query,
            CancellationToken cancellationToken = default)
        {
            var messagesQuery = _context.ChatRoomMessages
                .AsNoTracking()
                .Where(m => m.ChatRoomId == roomId && !m.IsDeleted && m.SenderUser != null);

            if (!string.IsNullOrWhiteSpace(query))
            {
                var pattern = $"%{query.Trim()}%";
                messagesQuery = messagesQuery.Where(m =>
                    EF.Functions.ILike(m.SenderUser!.UserName, pattern) ||
                    EF.Functions.ILike(m.SenderUser.FirstName, pattern) ||
                    EF.Functions.ILike(m.SenderUser.LastName, pattern));
            }

            return await messagesQuery
                .GroupBy(m => new
                {
                    m.SenderUserId,
                    m.SenderUser!.UserName,
                    m.SenderUser.FileId
                })
                .Select(g => new ChatRoomSearchUserDto
                {
                    UserId = g.Key.SenderUserId,
                    UserName = g.Key.UserName,
                    FileId = g.Key.FileId,
                    MessageCount = g.Count(),
                    LastMessageAt = g.Max(x => x.CreatedDate)
                })
                .OrderByDescending(u => u.LastMessageAt)
                .Take(30)
                .ToListAsync(cancellationToken);
        }

        private static string? TruncatePreview(string? message)
        {
            if (string.IsNullOrWhiteSpace(message))
                return null;

            const int maxLen = 120;
            return message.Length <= maxLen ? message : message[..maxLen] + "...";
        }
    }
}
