using Application.Abstractions.QueryRepositories;
using Application.Abstractions.Services;
using Application.Exceptions;
using Domain.Entities;
using Domain.Enums;
using Domain.Repositories;
using Domain.SeedWork;
using MediatR;

namespace Application.Features.ChatRoomInvites.Commands.AcceptChatRoomInvite
{
    public class AcceptChatRoomInviteCommandHandler : IRequestHandler<AcceptChatRoomInviteCommand, Guid>
    {
        private readonly IChatRoomInviteRepository _inviteRepository;
        private readonly IChatRoomRepository _chatRoomRepository;
        private readonly IUserQueryRepository _userQueryRepository;
        private readonly IUserBlockRepository _userBlockRepository;
        private readonly IUnitOfWork _unitOfWork;
        private readonly INotificationService _notificationService;

        public AcceptChatRoomInviteCommandHandler(
            IChatRoomInviteRepository inviteRepository,
            IChatRoomRepository chatRoomRepository,
            IUserQueryRepository userQueryRepository,
            IUserBlockRepository userBlockRepository,
            IUnitOfWork unitOfWork,
            INotificationService notificationService)
        {
            _inviteRepository = inviteRepository;
            _chatRoomRepository = chatRoomRepository;
            _userQueryRepository = userQueryRepository;
            _userBlockRepository = userBlockRepository;
            _unitOfWork = unitOfWork;
            _notificationService = notificationService;
        }

        public async Task<Guid> Handle(AcceptChatRoomInviteCommand request, CancellationToken cancellationToken)
        {
            var invite = await _inviteRepository.GetByIdWithRoomAsync(request.InviteId, cancellationToken);
            if (invite == null)
                throw new NotFoundException(nameof(ChatRoomInvite), request.InviteId);

            if (invite.InviteeUserId != request.InviteeUserId)
                throw new Exception("Bu daveti kabul etme yetkiniz yok.");

            if (await _userBlockRepository.IsBlockedEitherWayAsync(invite.InviterUserId, invite.InviteeUserId, cancellationToken))
                throw new UnauthorizedAccessException("Engellenmiş bir kullanıcıyla sohbet başlatılamaz.");

            var targetType = invite.TargetRoomType is RoomType.Private or RoomType.Group
                ? invite.TargetRoomType
                : RoomType.Private;

            Guid roomId;

            if (targetType == RoomType.Private)
            {
                var existing = await _chatRoomRepository.FindDirectRoomBetweenUsersAsync(
                    invite.InviterUserId,
                    invite.InviteeUserId,
                    RoomType.Private,
                    cancellationToken);

                if (existing != null)
                {
                    invite.Accept(existing.Id);
                    await _unitOfWork.SaveChangesAsync(cancellationToken);
                    roomId = existing.Id;
                }
                else
                {
                    roomId = await CreateRoomAndJoinAsync(invite, targetType, cancellationToken);
                }
            }
            else
            {
                roomId = await CreateRoomAndJoinAsync(invite, targetType, cancellationToken);
            }

            var inviter = await _userQueryRepository.GetByIdAsync(invite.InviterUserId, cancellationToken);
            var invitee = await _userQueryRepository.GetByIdAsync(invite.InviteeUserId, cancellationToken);

            if (inviter != null)
            {
                await _notificationService.SendNotificationToUserAsync(
                    inviter.IdentityId.ToString(),
                    "InviteAccepted",
                    new
                    {
                        InviteId = invite.Id,
                        NewRoomId = roomId,
                        RoomType = targetType.ToString(),
                        InviteeUserId = invite.InviteeUserId
                    });
            }

            var recipientIdentityIds = new[] { inviter?.IdentityId.ToString(), invitee?.IdentityId.ToString() }
                .Where(id => !string.IsNullOrWhiteSpace(id))
                .Select(id => id!)
                .Distinct()
                .ToList();

            if (recipientIdentityIds.Count > 0)
            {
                await _notificationService.SendNotificationToUsersAsync(
                    recipientIdentityIds,
                    "PrivateInboxUpdated",
                    new
                    {
                        RoomId = roomId,
                        RoomType = targetType.ToString(),
                        BranchId = invite.ChatRoom?.BranchId
                    });
            }

            return roomId;
        }

        private async Task<Guid> CreateRoomAndJoinAsync(
            ChatRoomInvite invite,
            RoomType targetType,
            CancellationToken cancellationToken)
        {
            if (invite.ChatRoom == null)
                throw new Exception("Davetin bağlı olduğu public oda yüklenemedi.");

            var roomName = targetType == RoomType.Private ? "Özel Sohbet" : "Grup Sohbeti";
            var newRoom = ChatRoom.Create(
                roomName,
                invite.ChatRoom.BranchId,
                targetType);

            _chatRoomRepository.Add(newRoom);
            invite.Accept(newRoom.Id);

            if (targetType == RoomType.Group)
            {
                var branchMap = await _userQueryRepository.GetUserBranchMapAsync(
                    new[] { invite.InviterUserId, invite.InviteeUserId },
                    cancellationToken);

                var inviterBranchId = branchMap.GetValueOrDefault(invite.InviterUserId);
                var inviteeBranchId = branchMap.GetValueOrDefault(invite.InviteeUserId);

                if (inviterBranchId != newRoom.BranchId || inviteeBranchId != newRoom.BranchId)
                    throw new Exception("Grup odasına katılmak için her iki kullanıcı da şubede check-in olmalıdır.");

                newRoom.JoinViaInvite(invite.InviterUserId, inviterBranchId.Value);
                newRoom.JoinViaInvite(invite.InviteeUserId, inviteeBranchId.Value);
            }
            else
            {
                // Private geo'suz: check-in şart değil.
                newRoom.JoinViaInvite(invite.InviterUserId, newRoom.BranchId);
                newRoom.JoinViaInvite(invite.InviteeUserId, newRoom.BranchId);
            }

            await _unitOfWork.SaveChangesAsync(cancellationToken);
            return newRoom.Id;
        }
    }
}
