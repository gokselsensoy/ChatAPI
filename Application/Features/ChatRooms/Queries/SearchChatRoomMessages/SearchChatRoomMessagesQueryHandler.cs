using Application.Abstractions.QueryRepositories;
using Application.Exceptions;
using Application.Features.ChatRooms.DTOs;
using Application.Shared.Pagination;
using Domain.Entities;
using Domain.Repositories;
using MediatR;

namespace Application.Features.ChatRooms.Queries.SearchChatRoomMessages
{
    public class SearchChatRoomMessagesQueryHandler : IRequestHandler<SearchChatRoomMessagesQuery, PaginatedResponse<ChatRoomMessageDto>>
    {
        private readonly IChatRoomRepository _chatRoomRepository;
        private readonly IChatRoomQueryRepository _chatRoomQueryRepository;
        private readonly IBranchQueryRepository _branchQueryRepository;

        public SearchChatRoomMessagesQueryHandler(
            IChatRoomRepository chatRoomRepository,
            IChatRoomQueryRepository chatRoomQueryRepository,
            IBranchQueryRepository branchQueryRepository)
        {
            _chatRoomRepository = chatRoomRepository;
            _chatRoomQueryRepository = chatRoomQueryRepository;
            _branchQueryRepository = branchQueryRepository;
        }

        public async Task<PaginatedResponse<ChatRoomMessageDto>> Handle(
            SearchChatRoomMessagesQuery request,
            CancellationToken cancellationToken)
        {
            var room = await _chatRoomRepository.GetByIdAsync(request.RoomId, cancellationToken);
            if (room == null || room.IsDeleted)
                throw new NotFoundException(nameof(ChatRoom), request.RoomId);

            var canManage = await _branchQueryRepository.CanUserManageBranchAsync(
                request.ActingUserId,
                room.BranchId,
                cancellationToken);

            if (!canManage)
                throw new UnauthorizedAccessException("Bu sohbet odasında arama yapma yetkiniz yok.");

            return await _chatRoomQueryRepository.SearchMessagesForAdminAsync(
                request.RoomId,
                room.BranchId,
                request.ActingUserId,
                request.SearchTerm,
                request.SenderUserId,
                request,
                cancellationToken);
        }
    }
}
