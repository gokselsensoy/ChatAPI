using Application.Abstractions.QueryRepositories;
using Application.Abstractions.Services;
using Application.Features.ChatRooms.DTOs;
using MediatR;

namespace Application.Features.ChatRooms.Queries.GetBranchPublicRoomsForAdmin
{
    public class GetBranchPublicRoomsForAdminQueryHandler : IRequestHandler<GetBranchPublicRoomsForAdminQuery, List<ChatRoomDto>>
    {
        private readonly IBranchQueryRepository _branchQueryRepository;
        private readonly IChatRoomQueryRepository _chatRoomQueryRepository;
        private readonly IPresenceService _presenceService;

        public GetBranchPublicRoomsForAdminQueryHandler(
            IBranchQueryRepository branchQueryRepository,
            IChatRoomQueryRepository chatRoomQueryRepository,
            IPresenceService presenceService)
        {
            _branchQueryRepository = branchQueryRepository;
            _chatRoomQueryRepository = chatRoomQueryRepository;
            _presenceService = presenceService;
        }

        public async Task<List<ChatRoomDto>> Handle(
            GetBranchPublicRoomsForAdminQuery request,
            CancellationToken cancellationToken)
        {
            var canManage = await _branchQueryRepository.CanUserManageBranchAsync(
                request.ActingUserId,
                request.BranchId,
                cancellationToken);

            if (!canManage)
                throw new UnauthorizedAccessException("Bu şubenin sohbet odalarını görüntüleme yetkiniz yok.");

            var rooms = await _chatRoomQueryRepository.GetPublicRoomsByBranchIdAsync(
                request.BranchId,
                request.ActingUserId,
                request.SearchTerm,
                cancellationToken);

            await PresenceEnrichment.ApplyOnlineMemberCountsAsync(
                rooms,
                _chatRoomQueryRepository,
                _presenceService,
                cancellationToken);

            return rooms;
        }
    }
}
