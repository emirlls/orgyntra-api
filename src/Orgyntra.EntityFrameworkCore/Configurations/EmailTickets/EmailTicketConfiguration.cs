using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Orgyntra.Constants.Accounts;
using Orgyntra.Entities.EmailTickets;
using Volo.Abp.EntityFrameworkCore.Modeling;

namespace Orgyntra.Configurations.EmailTickets;

public class EmailTicketConfiguration : IEntityTypeConfiguration<EmailTicket>
{
    public void Configure(EntityTypeBuilder<EmailTicket> builder)
    {
        builder.ToTable("EmailTickets");
        builder.ConfigureByConvention();
        builder.Property(x => x.Email).HasMaxLength(AccountConstants.EmailMaxLength);
        builder.Property(x => x.NormalizedEmail).HasMaxLength(AccountConstants.EmailMaxLength);
        builder.Property(x => x.TokenHash).HasMaxLength(64);
        builder.HasIndex(x => x.TokenHash).IsUnique();
        builder.HasIndex(x => new { x.Purpose, x.NormalizedEmail }).IsUnique();
    }
}
