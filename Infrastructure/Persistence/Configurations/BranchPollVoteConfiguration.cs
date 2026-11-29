using Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Infrastructure.Persistence.Configurations
{
    public class BranchPollVoteConfiguration : IEntityTypeConfiguration<BranchPollVote>
    {
        public void Configure(EntityTypeBuilder<BranchPollVote> builder)
        {
            builder.ToTable("BranchPollVotes");
            builder.HasKey(v => v.Id);
            builder.Property(v => v.Id).ValueGeneratedNever();

            builder.HasIndex(v => new { v.PollId, v.UserId }).IsUnique();

            builder.HasOne(v => v.Option)
                .WithMany()
                .HasForeignKey(v => v.OptionId)
                .OnDelete(DeleteBehavior.Cascade);

            builder.HasOne(v => v.User)
                .WithMany()
                .HasForeignKey(v => v.UserId)
                .OnDelete(DeleteBehavior.Cascade);
        }
    }
}
