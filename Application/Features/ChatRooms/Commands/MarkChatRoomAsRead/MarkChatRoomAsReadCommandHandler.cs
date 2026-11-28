using Domain.Repositories;
using Domain.SeedWork;
using MediatR;

namespace Application.Features.ChatRooms.Commands.MarkChatRoomAsRead
{
    public class MarkChatRoomAsReadCommandHandler : IRequestHandler<MarkChatRoomAsReadCommand>
    {
        private readonly IChatRoomRepository _chatRoomRepository;
        private readonly IUnitOfWork _unitOfWork;

        public MarkChatRoomAsReadCommandHandler(
            IChatRoomRepository chatRoomRepository,
            IUnitOfWork unitOfWork)
        {
            _chatRoomRepository = chatRoomRepository;
            _unitOfWork = unitOfWork;
        }

        public async Task Handle(MarkChatRoomAsReadCommand request, CancellationToken cancellationToken)
        {
            await _chatRoomRepository.MarkAsReadAsync(request.RoomId, request.UserId, cancellationToken);
            await _unitOfWork.SaveChangesAsync(cancellationToken);
        }
    }
}
