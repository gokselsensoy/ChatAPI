using Domain.Exceptions;
using Domain.SeedWork;
using System;

namespace Domain.Entities
{
    public class BranchPollOption : Entity
    {
        public Guid PollId { get; private set; }
        public string Label { get; private set; }
        public int SortOrder { get; private set; }

        public BranchPoll? Poll { get; private set; }

        private BranchPollOption() { }

        public static BranchPollOption Create(Guid pollId, string label, int sortOrder)
        {
            if (pollId == Guid.Empty)
                throw new BranchPollDomainException("Seçenek bir oylamaya bağlı olmalıdır.");

            if (string.IsNullOrWhiteSpace(label))
                throw new BranchPollDomainException("Seçenek metni boş olamaz.");

            return new BranchPollOption
            {
                Id = Guid.NewGuid(),
                PollId = pollId,
                Label = label.Trim(),
                SortOrder = sortOrder,
                CreatedDate = DateTime.UtcNow,
                IsActive = true,
                IsDeleted = false
            };
        }
    }
}
