using IchigoPrinting.Models;
using Microsoft.EntityFrameworkCore;

namespace IchigoPrinting.Data;

internal static class ChatModelConfiguration
{
    internal static void ConfigureChat(this ModelBuilder model)
    {
        model.Entity<ChatConversation>(entity =>
        {
            entity.ToTable("ChatConversations", table =>
            {
                table.HasCheckConstraint("CK_ChatConversations_Owner", "(CustomerId IS NULL) <> (GuestKey IS NULL)");
                table.HasCheckConstraint("CK_ChatConversations_ReadCursor", "StaffReadThrough >= 0");
            });
            entity.HasIndex(item => item.CustomerId).IsUnique();
            entity.HasIndex(item => item.GuestKey).IsUnique();
            entity.HasIndex(item => new { item.IsResolved, item.UpdatedAt });
            entity.HasOne<ApplicationUser>().WithMany().HasForeignKey(item => item.CustomerId).OnDelete(DeleteBehavior.Restrict);
            entity.HasOne<ApplicationUser>().WithMany().HasForeignKey(item => item.AssignedStaffId).OnDelete(DeleteBehavior.Restrict);
        });

        model.Entity<ChatMessage>(entity =>
        {
            entity.ToTable("ChatMessages", table =>
            {
                table.HasCheckConstraint("CK_ChatMessages_Body", "length(trim(Body)) BETWEEN 1 AND 1000");
                table.HasCheckConstraint("CK_ChatMessages_Staff", "FromStaff = 0 OR SenderUserId IS NOT NULL");
            });
            entity.Property(item => item.Body).HasMaxLength(1000);
            entity.HasIndex(item => new { item.ConversationId, item.ClientMessageId }).IsUnique();
            entity.HasIndex(item => new { item.ConversationId, item.Id });
            entity.HasIndex(item => new { item.SenderUserId, item.SentAt });
            entity.HasOne(item => item.Conversation).WithMany(item => item.Messages).HasForeignKey(item => item.ConversationId);
            entity.HasOne<ApplicationUser>().WithMany().HasForeignKey(item => item.SenderUserId).OnDelete(DeleteBehavior.Restrict);
            entity.HasOne<Product>().WithMany().HasForeignKey(item => item.ProductId).OnDelete(DeleteBehavior.SetNull);
            entity.HasOne<ProductOption>().WithMany().HasForeignKey(item => item.ProductOptionId).OnDelete(DeleteBehavior.SetNull);
        });

        model.Entity<ChatMessageImage>(entity =>
        {
            entity.ToTable("ChatMessageImages", table => table.HasCheckConstraint("CK_ChatMessageImages_MediaType", "MediaType IN ('image/jpeg','image/png')"));
            entity.HasKey(item => item.MessageId);
            entity.HasOne<ChatMessage>().WithOne(item => item.Image).HasForeignKey<ChatMessageImage>(item => item.MessageId);
        });
    }
}
