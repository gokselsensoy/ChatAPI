using Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Infrastructure.Persistence.Configurations
{
    public class BranchPollOptionConfiguration : IEntityTypeConfiguration<BranchPollOption>
    {
        public void Configure(EntityTypeBuilder<BranchPollOption> builder)
        {
            builder.ToTable("BranchPollOptions");
            builder.HasKey(o => o.Id);
            builder.Property(o => o.Id).ValueGeneratedNever();

            builder.Property(o => o.Label).IsRequired().HasMaxLength(200);
            builder.Property(o => o.SortOrder).IsRequired();
        }
    }
}
