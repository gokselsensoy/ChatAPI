using Application.Abstractions.QueryRepositories;
using Application.Abstractions.Services;
using Domain.Entities;
using Domain.Enums;
using Domain.Exceptions;
using Domain.Repositories;
using Domain.SeedWork;
using MediatR;

namespace Application.Features.Blacklists.Commands.BanUser
{
    public class BanUserCommandHandler : IRequestHandler<BanUserCommand, bool>
    {
        private readonly IRepository<Blacklist> _blacklistRepo;
        private readonly IRepository<UserLocation> _locationRepo;
        private readonly IChatRoomRepository _chatRoomRepo;
        private readonly IBranchRepository _branchRepository;
        private readonly IUnitOfWork _unitOfWork;
        private readonly INotificationService _notificationService;
        private readonly IUserQueryRepository _userQueryRepo;
        private readonly IBranchQueryRepository _branchQueryRepository;

        public BanUserCommandHandler(
            IRepository<Blacklist> blacklistRepo,
            IRepository<UserLocation> locationRepo,
            IChatRoomRepository chatRoomRepo,
            IBranchRepository branchRepository,
            IUnitOfWork unitOfWork,
            INotificationService notificationService,
            IUserQueryRepository userQueryRepo,
            IBranchQueryRepository branchQueryRepository)
        {
            _blacklistRepo = blacklistRepo;
            _locationRepo = locationRepo;
            _chatRoomRepo = chatRoomRepo;
            _branchRepository = branchRepository;
            _unitOfWork = unitOfWork;
            _notificationService = notificationService;
            _userQueryRepo = userQueryRepo;
            _branchQueryRepository = branchQueryRepository;
        }

        public async Task<bool> Handle(BanUserCommand request, CancellationToken cancellationToken)
        {
            var actingRole = await _branchQueryRepository.GetUserBranchRoleAsync(
                request.BranchId,
                request.ActingUserId,
                cancellationToken);

            if ((int)actingRole < (int)BranchUserRole.Manager)
                throw new UnauthorizedAccessException("Bu şube için kullanıcıyı uzaklaştırma yetkiniz yok.");

            if (request.UserId == request.ActingUserId)
                throw new BranchDomainException("Kendinizi şubeden yasaklayamaz veya uzaklaştıramazsınız.");

            var targetRole = await _branchQueryRepository.GetUserBranchRoleAsync(
                request.BranchId,
                request.UserId,
                cancellationToken);

            if ((int)actingRole <= (int)targetRole)
                throw new BranchDomainException("Marka sahibi veya kendi yetki seviyenizdeki/üstünüzdeki kullanıcılar yasaklanamaz.");

            if (targetRole is BranchUserRole.Manager or BranchUserRole.Staff)
            {
                var branch = await _branchRepository.GetByIdWithAdminMapsAsync(request.BranchId, cancellationToken);
                if (branch != null)
                {
                    branch.ClearStaffRole(request.UserId);
                    _branchRepository.Update(branch);
                }
            }

            var existingActiveBan = await _blacklistRepo.GetAsync(
                b => b.UserId == request.UserId
                    && b.BranchId == request.BranchId
                    && !b.IsDeleted
                    && (b.FinishTime == null || b.FinishTime > DateTime.UtcNow),
                cancellationToken);

            if (existingActiveBan != null)
            {
                existingActiveBan.UpdateBan(request.Reason, request.FinishTime);
                _blacklistRepo.Update(existingActiveBan);
            }
            else
            {
                var blacklist = Blacklist.Create(request.UserId, request.BranchId, request.Reason, request.FinishTime);
                _blacklistRepo.Add(blacklist);
            }

            var location = await _locationRepo.GetAsync(l => l.UserId == request.UserId && l.BranchId == request.BranchId, cancellationToken);
            if (location != null)
            {
                _locationRepo.Delete(location);
            }

            var activeRooms = await _chatRoomRepo.GetRoomsByUserAndBranchAsync(request.UserId, request.BranchId, cancellationToken);

            var user = await _userQueryRepo.GetByIdAsync(request.UserId, cancellationToken);
            string userName = user?.UserName ?? "Bir kullanıcı";

            foreach (var room in activeRooms)
            {
                room.RemoveUser(request.UserId);

                if (room.IsMemberOnlyRoom && !room.ChatRoomUserMaps.Any())
                    room.SetDeleted();

                await _notificationService.SendNotificationToGroupAsync(
                    $"chatroom:{room.Id}",
                    "UserLeft",
                    new { UserId = request.UserId, UserName = userName, RoomId = room.Id, Message = $"{userName} odadan ayrıldı." }
                );
            }

            await _unitOfWork.SaveChangesAsync(cancellationToken);

            if (user != null)
            {
                await _notificationService.SendNotificationToUserAsync(
                    user.IdentityId.ToString(),
                    "BannedFromBranch",
                    new { BranchId = request.BranchId, Reason = request.Reason });
            }

            return true;
        }
    }
}
