using Microsoft.EntityFrameworkCore;
using MinXEnterpriseCommunications.Domain.Models;

namespace MinXEnterpriseCommunications.Infrastructure;

public partial class MinXDbContext : DbContext
{

    public MinXDbContext(DbContextOptions<MinXDbContext> options)
        : base(options)
    {
    }

    public virtual DbSet<Chat> Chats { get; set; }

    public virtual DbSet<ChatMember> ChatMembers { get; set; }

    public virtual DbSet<Contact> Contacts { get; set; }

    public virtual DbSet<Message> Messages { get; set; }

    public virtual DbSet<User> Users { get; set; }

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<Chat>(entity =>
        {
            entity.HasKey(e => e.ChatUuid).HasName("chat_pkey");

            entity.ToTable("chat");

            entity.Property(e => e.ChatUuid)
                .ValueGeneratedNever()
                .HasColumnName("chat_uuid");
            entity.Property(e => e.CreationTime).HasColumnName("creation_time");
            entity.Property(e => e.Name)
                .HasMaxLength(256)
                .HasColumnName("name");
            entity.Property(e => e.MediaUrl)
                .HasMaxLength(512)
                .HasColumnName("media_url");
            entity.Property(e => e.Type)
                .HasColumnName("type");
        });

        modelBuilder.Entity<ChatMember>(entity =>
        {
            entity.HasKey(e => e.ChatMemberUuid).HasName("chat_member_pkey");

            entity.ToTable("chat_member");

            entity.HasIndex(e => new { e.UserUuid, e.ChatUuid }, "idx_uniq_chat_members").IsUnique();

            entity.Property(e => e.ChatMemberUuid)
                .ValueGeneratedNever()
                .HasColumnName("chat_member_uuid");
            entity.Property(e => e.ChatUuid).HasColumnName("chat_uuid");
            entity.Property(e => e.UserUuid).HasColumnName("user_uuid");

            entity.HasOne(d => d.Chat).WithMany(p => p.ChatMembers)
                .HasForeignKey(d => d.ChatUuid)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("fk_chat_member_chat");

            entity.HasOne(d => d.User).WithMany(p => p.ChatMembers)
                .HasForeignKey(d => d.UserUuid)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("fk_chat_member_user");
        });

        modelBuilder.Entity<Contact>(entity =>
        {
            entity.HasKey(e => e.ContactUuid).HasName("contact_pkey");

            entity.ToTable("contact");

            entity.HasIndex(e => e.UserUuid, "fki_fk_contact_user");
            entity.HasIndex(e => new { e.OwnerUuid, e.UserUuid }, "idx_unq_contact_owner_user").IsUnique();

            entity.Property(e => e.ContactUuid)
                .ValueGeneratedNever()
                .HasColumnName("contact_uuid");
            entity.Property(e => e.OwnerUuid).HasColumnName("owner_uuid");
            entity.Property(e => e.UserUuid).HasColumnName("user_uuid");

            entity.HasOne(d => d.Owner).WithMany()
                .HasForeignKey(d => d.OwnerUuid)
                .OnDelete(DeleteBehavior.Cascade)
                .HasConstraintName("fk_contact_owner");

            entity.HasOne(d => d.User).WithMany()
                .HasForeignKey(d => d.UserUuid)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("fk_contact_user");
        });

        modelBuilder.Entity<Message>(entity =>
        {
            entity.HasKey(e => e.MessageUuid).HasName("message_pkey");

            entity.ToTable("message");

            entity.HasIndex(e => e.ChatUuid, "fki_fk_message_chat");

            entity.HasIndex(e => e.SenderUuid, "fki_fk_message_user");

            entity.Property(e => e.MessageUuid)
                .ValueGeneratedNever()
                .HasColumnName("message_uuid");
            entity.Property(e => e.ChatUuid).HasColumnName("chat_uuid");
            entity.Property(e => e.MediaUrl)
                .HasMaxLength(512)
                .HasColumnName("media_url");
            entity.Property(e => e.SenderUuid).HasColumnName("sender_uuid");
            entity.Property(e => e.SendingTime).HasColumnName("sending_time");
            entity.Property(e => e.Text).HasColumnName("text");
            entity.Property(e => e.Status).HasColumnName("status");

            entity.HasOne(d => d.ChatUu).WithMany(p => p.Messages)
                .HasForeignKey(d => d.ChatUuid)
                .HasConstraintName("fk_message_chat");

            entity.HasOne(d => d.SenderUu).WithMany(p => p.Messages)
                .HasForeignKey(d => d.SenderUuid)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("fk_message_user");
        });

        modelBuilder.Entity<User>(entity =>
        {
            entity.HasKey(e => e.UserUuid).HasName("user_pkey");

            entity.ToTable("user");

            entity.HasIndex(e => new { e.Username, e.Email, e.PhoneNumber },"idx_unq_user").IsUnique();
            
            entity.HasIndex(e => e.Username, "idx_user_unq_username").IsUnique();

            entity.HasIndex(e => e.Email, "idx_unq_email").IsUnique();

            entity.HasIndex(e => e.PhoneNumber, "idx_unq_phone_number").IsUnique();

            entity.Property(e => e.UserUuid)
                .ValueGeneratedNever()
                .HasColumnName("user_uuid");
            entity.Property(e => e.Email)
                .HasMaxLength(512)
                .HasColumnName("email");
            entity.Property(e => e.Role)
                .HasColumnName("role");
            entity.Property(e => e.Status)
                .HasColumnName("status");
            entity.Property(e => e.MediaUrl)
                .HasMaxLength(512)
                .HasColumnName("media_url");
            entity.Property(e => e.PasswordHash)
                .HasMaxLength(1024)
                .HasColumnName("password_hash");
            entity.Property(e => e.PhoneNumber)
                .HasMaxLength(16)
                .HasColumnName("phone_number");
            entity.Property(e => e.RegisterDate).HasColumnName("register_date");
            entity.Property(e => e.Username)
                .HasMaxLength(256)
                .HasColumnName("username");
        });
        
    }
}
