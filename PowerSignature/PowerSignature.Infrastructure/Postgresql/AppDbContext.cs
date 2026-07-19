using Microsoft.EntityFrameworkCore;
using PowerSignature.Domain.Entities;
using PowerSignature.Infrastructure.Postgresql.QueryModels;

namespace PowerSignature.Infrastructure.Postgresql;
/// <summary>
/// EF Core DbContext под схему power_signature.
/// </summary>
public class AppDbContext : DbContext
{
    public DbSet<Microcontroller> Microcontrollers => Set<Microcontroller>();
    public DbSet<User> Users => Set<User>();
    public DbSet<Role> Roles => Set<Role>();
    public DbSet<UserSession> UserSessions => Set<UserSession>();
    public DbSet<EquipmentRegister> EquipmentRegisters => Set<EquipmentRegister>();
    public DbSet<WaitingСontroller> WaitingСontrollers => Set<WaitingСontroller>();
    public DbSet<MonitoringRegisters> MonitoringRegisters => Set<MonitoringRegisters>();
    public DbSet<UserRegister> UserRegisters => Set<UserRegister>();
    public DbSet<ListWorkshopSection> ListWorkshopSections => Set<ListWorkshopSection>();
    public DbSet<MachineType>  MachineTypes => Set<MachineType>();
    public DbSet<WaitingMachine> WaitingMachines => Set<WaitingMachine>();
    public DbSet<PatternRegister> PatternRegisters => Set<PatternRegister>();
    public DbSet<ProductionCyclePatternCompare> ProductionCyclePatternCompares => Set<ProductionCyclePatternCompare>();
    public DbSet<AttentionEquipment> AttentionEquipments => Set<AttentionEquipment>();
    public DbSet<InfoDashboard> InfoDashboards => Set<InfoDashboard>();
    public DbSet<EventLog> EventLogs => Set<EventLog>();
    public DbSet<Workshop> Workshops => Set<Workshop>();
    public DbSet<Section> Sections => Set<Section>();
    public DbSet<WorkshopSection> WorkshopSections => Set<WorkshopSection>();
    public DbSet<ProblemEquipment> ProblemEquipments => Set<ProblemEquipment>();
    public DbSet<Pattern>  Patterns => Set<Pattern>();
    public DbSet<Machine> Machines => Set<Machine>();
    public DbSet<MachineDeviceBinding> MachineDeviceBindings => Set<MachineDeviceBinding>();
    public DbSet<ActiveMachineBindingStatusRow> ActiveMachineBindingStatuses => Set<ActiveMachineBindingStatusRow>();
    
    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);
        modelBuilder.Entity<EquipmentRegister>(e =>
        {
            e.HasNoKey();
            e.ToView("equipment_registers", "power_signature");
            
        });
        modelBuilder.Entity<WaitingСontroller>(e =>
            {
                e.HasNoKey();
                e.ToView("waiting_controllers", "power_signature");
            }
        );
        modelBuilder.Entity<ProductionCyclePatternCompare>(e =>
        {
            e.HasNoKey();
            e.ToView("production_cycle_pattern_compare", "power_signature");
        });
        modelBuilder.Entity<AttentionEquipment>(e =>
        {
            e.HasNoKey();
        });
        modelBuilder.Entity<AddPatternDbResult>(entity =>
        {
            entity.HasNoKey();
            entity.Property(e => e.PartId).HasColumnName("part_id");
            entity.Property(e => e.PatternId).HasColumnName("pattern_id");
        });
        modelBuilder.Entity<ProductionCycleRawUriLookup>(entity =>
        {
            entity.HasNoKey();
            entity.Property(e => e.Id).HasColumnName("id");
            entity.Property(e => e.RawUri).HasColumnName("raw_uri");
        });
        modelBuilder.Entity<MachineLookup>(entity =>
        {
            entity.HasNoKey();
            entity.Property(e => e.Id).HasColumnName("id");
        });
        modelBuilder.Entity<PatternRawUriLookup>(entity =>
        {
            entity.HasNoKey();
            entity.Property(e => e.RawUri).HasColumnName("raw_uri");
        });
        modelBuilder.Entity<ActiveMachineBindingStatusRow>(entity =>
        {
            entity.HasNoKey();
            entity.Property(e => e.MachineId).HasColumnName("machine_id");
            entity.Property(e => e.BindingId).HasColumnName("binding_id");
            entity.Property(e => e.MicrocontrollerId).HasColumnName("microcontroller_id");
            entity.Property(e => e.Username).HasColumnName("username");
            entity.Property(e => e.Topic).HasColumnName("topic");
            entity.Property(e => e.CurrentStatusName).HasColumnName("current_status_name");
        });
        modelBuilder.Entity<ExistingPartPatternSeedLookup>(entity =>
        {
            entity.HasNoKey();
            entity.Property(e => e.PartId).HasColumnName("part_id");
            entity.Property(e => e.PartCode).HasColumnName("part_code");
            entity.Property(e => e.MachineId).HasColumnName("machine_id");
        });
        modelBuilder.Entity<Workshop>(entity =>
        {
            entity.ToTable("workshops", "power_signature");

            entity.HasKey(e => e.Id);
            entity.Property(e => e.Id).HasColumnName("id");
            entity.Property(e => e.Name).HasColumnName("name");
        });
        modelBuilder.Entity<Section>(entity =>
        {
            entity.ToTable("sections", "power_signature");

            entity.HasKey(e => e.Id);
            entity.Property(e => e.Id).HasColumnName("id");
            entity.Property(e => e.NameSection).HasColumnName("name_section");
        });
        modelBuilder.Entity<WorkshopSection>(entity =>
        {
            entity.ToTable("workshop_sections", "power_signature");

            entity.HasKey(e => e.Id);
            entity.Property(e => e.Id).HasColumnName("id");
            entity.Property(e => e.WorkshopId).HasColumnName("workshop_id");
            entity.Property(e => e.SectionId).HasColumnName("section_id");
        });
        modelBuilder.Entity<Machine>(entity =>
        {
            entity.ToTable("machines", "power_signature");

            entity.HasKey(e => e.Id);
            entity.Property(e => e.Id).HasColumnName("id");
            entity.Property(e => e.WorkshopSectionId).HasColumnName("workshop_section_id");
            entity.Property(e => e.InventoryNumber).HasColumnName("inventory_number");
            entity.Property(e => e.Name).HasColumnName("name");
            entity.Property(e => e.Type).HasColumnName("type");
        });
        modelBuilder.Entity<MachineDeviceBinding>(entity =>
        {
            entity.ToTable("machine_device_bindings", "power_signature");

            entity.HasKey(e => e.Id);
            entity.Property(e => e.Id).HasColumnName("id");
            entity.Property(e => e.MachineId).HasColumnName("machine_id");
            entity.Property(e => e.MicrocontrollerId).HasColumnName("microcontroller_id");
            entity.Property(e => e.UserBound).HasColumnName("user_bound");
            entity.Property(e => e.StartAt).HasColumnName("start_at");
            entity.Property(e => e.EndAt).HasColumnName("end_at");
        });
        modelBuilder.Entity<UserSession>(entity =>
        {
            entity.ToTable("user_sessions", "power_signature");

            entity.HasKey(e => e.Id);

            entity.Property(e => e.Id).HasColumnName("id");
            entity.Property(e => e.UserId).HasColumnName("user_id");
            entity.Property(e => e.RefreshTokenHash).HasColumnName("refresh_token_hash");
            entity.Property(e => e.CreatedAt).HasColumnName("created_at");
            entity.Property(e => e.ExpiresAt).HasColumnName("expires_at");
            entity.Property(e => e.LastUsedAt).HasColumnName("last_used_at");
            entity.Property(e => e.RevokedAt).HasColumnName("revoked_at");
            entity.Property(e => e.RevokeReason).HasColumnName("revoke_reason");
            entity.Property(e => e.IpAddress).HasColumnName("ip_address");
            entity.Property(e => e.UserAgent).HasColumnName("user_agent");
            entity.Property(e => e.DeviceName).HasColumnName("device_name");
            entity.Property(e => e.RefreshTokenVersion).HasColumnName("refresh_token_version");

            entity.HasIndex(e => e.RefreshTokenHash).IsUnique();
            entity.HasIndex(e => e.UserId);

            entity.HasOne(e => e.User)
                .WithMany()
                .HasForeignKey(e => e.UserId);
        });

    }

    public AppDbContext(DbContextOptions<AppDbContext> options) : base(options)
    {}
}
