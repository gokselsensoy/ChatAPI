using Domain.Exceptions;
using Domain.SeedWork;
using System;

namespace Domain.Entities
{
    public class BranchPollVote : Entity
    {
        public Guid PollId { get; private set; }
        public Guid OptionId { get; private set; }
        public Guid UserId { get; private set; }

        public BranchPoll? Poll { get; private set; }
        public BranchPollOption? Option { get; private set; }
        public User? User { get; private set; }

        private BranchPollVote() { }

        public static BranchPollVote Create(Guid pollId, Guid optionId, Guid userId)
        {
            if (pollId == Guid.Empty)
                throw new BranchPollDomainException("Oylama kimliği geçersiz.");

            if (optionId == Guid.Empty)
                throw new BranchPollDomainException("Seçenek kimliği geçersiz.");

            if (userId == Guid.Empty)
                throw new BranchPollDomainException("Kullanıcı kimliği geçersiz.");

            return new BranchPollVote
            {
                Id = Guid.NewGuid(),
                PollId = pollId,
                OptionId = optionId,
                UserId = userId,
                CreatedDate = DateTime.UtcNow,
                IsActive = true,
                IsDeleted = false
            };
        }

        public void ChangeOption(Guid newOptionId)
        {
            if (newOptionId == Guid.Empty)
                throw new BranchPollDomainException("Yeni seçenek kimliği geçersiz.");

            OptionId = newOptionId;
            UpdatedDate = DateTime.UtcNow;
        }
    }
}
