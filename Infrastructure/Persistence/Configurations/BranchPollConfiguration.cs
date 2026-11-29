using Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Infrastructure.Persistence.Configurations
{
    public class BranchPollConfiguration : IEntityTypeConfiguration<BranchPoll>
    {
        public void Configure(EntityTypeBuilder<BranchPoll> builder)
        {
            builder.ToTable("BranchPolls");
            builder.HasKey(p => p.Id);
            builder.Property(p => p.Id).ValueGeneratedNever();

            builder.Property(p => p.CategoryLabel).IsRequired().HasMaxLength(100);
            builder.Property(p => p.Question).IsRequired().HasMaxLength(300);
            builder.Property(p => p.Subtitle).HasMaxLength(500);
            builder.Property(p => p.ClosesAt).IsRequired();

            builder.HasOne(p => p.Branch)
                .WithMany()
                .HasForeignKey(p => p.BranchId)
                .OnDelete(DeleteBehavior.Cascade);

            builder.HasMany(p => p.Options)
                .WithOne(o => o.Poll)
                .HasForeignKey(o => o.PollId)
                .IsRequired()
                .OnDelete(DeleteBehavior.Cascade);

            builder.Metadata.FindNavigation(nameof(BranchPoll.Options))
                ?.SetPropertyAccessMode(PropertyAccessMode.Field);

            builder.HasMany(p => p.Votes)
                .WithOne(v => v.Poll)
                .HasForeignKey(v => v.PollId)
                .IsRequired()
                .OnDelete(DeleteBehavior.Cascade);

            builder.Metadata.FindNavigation(nameof(BranchPoll.Votes))
                ?.SetPropertyAccessMode(PropertyAccessMode.Field);
        }
    }
}
