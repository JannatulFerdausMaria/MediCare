
using Microsoft.AspNetCore.Identity.EntityFrameworkCore;

using Microsoft.EntityFrameworkCore;
using MediCare.Entities;

namespace MediCare.DataAccess
{
    // This class represents the application database and manages Entity Framework Core operations.
    public class ApplicationDbContext : IdentityDbContext<
    ApplicationUser,
    Role,
    string,
    UserClaim,
    UserRole,
    UserLogin,
    RoleClaim,
    UserToken>
    {
        public ApplicationDbContext(DbContextOptions<ApplicationDbContext> options)
            : base(options)
        {
        }

        // User and Role Management
        public DbSet<ApplicationUser> ApplicationUsers { get; set; }

        public DbSet<Permission> Permissions { get; set; }

        public DbSet<RolePermission> RolePermissions { get; set; }
        public DbSet<UserBranch> UserBranches { get; set; }


        // Branch and Department
        public DbSet<Branch> Branches { get; set; }
        public DbSet<Department> Departments { get; set; }
        public DbSet<BranchDepartment> BranchDepartments { get; set; }
        public DbSet<BranchHoliday> BranchHolidays { get; set; }
        public DbSet<BranchWorkingHour> BranchWorkingHours { get; set; }
        public DbSet<BranchService> BranchServices { get; set; }
        public DbSet<DepartmentSpecialty> DepartmentSpecialties { get; set; }

        // Doctor Management
        public DbSet<Doctor> Doctors { get; set; }
        public DbSet<Specialty> Specialties { get; set; }
        public DbSet<DoctorBranchDepartment> DoctorBranchDepartments { get; set; }
        public DbSet<DoctorSpecialty> DoctorSpecialties { get; set; }
        public DbSet<DoctorSchedule> DoctorSchedules { get; set; }
        public DbSet<ScheduleException> ScheduleExceptions { get; set; }
        public DbSet<ScheduleSlot> ScheduleSlots { get; set; }


        // Patient Management
        public DbSet<Patient> Patients { get; set; }

        // Appointment Management
        public DbSet<Appointment> Appointments { get; set; }
        public DbSet<AppointmentStatusHistory> AppointmentStatusHistories { get; set; }
        public DbSet<AppointmentWaitlist> AppointmentWaitlists { get; set; }
        public DbSet<QueueToken> QueueTokens { get; set; }

        // Consultation and Medical Records
        public DbSet<Consultation> Consultations { get; set; }
        public DbSet<VitalSign> VitalSigns { get; set; }
        public DbSet<ClinicalNote> ClinicalNotes { get; set; }
        public DbSet<Prescription> Prescriptions { get; set; }
        public DbSet<PrescriptionItem> PrescriptionItems { get; set; }
        public DbSet<Referral> Referrals { get; set; }

        // Billing and Insurance
        public DbSet<Invoice> Invoices { get; set; }
        public DbSet<InvoiceItem> InvoiceItems { get; set; }
        public DbSet<Payment> Payments { get; set; }
        public DbSet<Refund> Refunds { get; set; }
        public DbSet<InsurancePolicy> InsurancePolicies { get; set; }
        public DbSet<InsuranceClaim> InsuranceClaims { get; set; }

        // Notification
        public DbSet<NotificationTemplate> NotificationTemplates { get; set; }
        public DbSet<Notification> Notifications { get; set; }
        public DbSet<NotificationDelivery> NotificationDeliveries { get; set; }

        // Other Modules
        public DbSet<WebhookEvent> WebhookEvents { get; set; }
        public DbSet<Feedback> Feedbacks { get; set; }
        public DbSet<AIInteractionLog> AIInteractionLogs { get; set; }
        public DbSet<AuditLog> AuditLogs { get; set; }
        public DbSet<SystemSetting> SystemSettings { get; set; }

        // Configures how entity classes are mapped to database tables and how they relate to each other.
        protected override void OnModelCreating(ModelBuilder modelBuilder)
        {
            // Keeps the default configurations provided by Entity Framework Core.
            base.OnModelCreating(modelBuilder);

            // PART 1: TABLE AND PRIMARY KEY MAPPING
            // Maps each entity class to its database table and defines its primary key.

            modelBuilder.Entity<AIInteractionLog>().ToTable("AIInteractionLog").HasKey(e => e.AIInteractionLogId);
            modelBuilder.Entity<ApplicationUser>().ToTable("ApplicationUser").HasKey(e => e.Id);
            modelBuilder.Entity<Appointment>().ToTable("Appointment").HasKey(e => e.AppointmentId);
            modelBuilder.Entity<AppointmentStatusHistory>().ToTable("AppointmentStatusHistory").HasKey(e => e.AppointmentStatusHistoryId);
            modelBuilder.Entity<AppointmentWaitlist>().ToTable("AppointmentWaitlist").HasKey(e => e.AppointmentWaitlistId);
            modelBuilder.Entity<AuditLog>().ToTable("AuditLog").HasKey(e => e.AuditLogId);

            modelBuilder.Entity<Branch>().ToTable("Branch").HasKey(e => e.BranchId);
            modelBuilder.Entity<BranchDepartment>().ToTable("BranchDepartment").HasKey(e => e.BranchDepartmentId);
            modelBuilder.Entity<BranchHoliday>().ToTable("BranchHoliday").HasKey(e => e.BranchHolidayId);
            modelBuilder.Entity<BranchService>().ToTable("BranchService").HasKey(e => e.BranchServiceId);
            modelBuilder.Entity<BranchWorkingHour>().ToTable("BranchWorkingHour").HasKey(e => e.BranchWorkingHourId);

            modelBuilder.Entity<ClinicalNote>().ToTable("ClinicalNote").HasKey(e => e.ClinicalNoteId);
            modelBuilder.Entity<Consultation>().ToTable("Consultation").HasKey(e => e.ConsultationId);
            modelBuilder.Entity<Department>().ToTable("Department").HasKey(e => e.DepartmentId);

            modelBuilder.Entity<DepartmentSpecialty>().ToTable("DepartmentSpecialty")
                .HasKey(e => new { e.DepartmentId, e.SpecialtyId });

            modelBuilder.Entity<Doctor>().ToTable("Doctor").HasKey(e => e.DoctorId);
            modelBuilder.Entity<DoctorBranchDepartment>().ToTable("DoctorBranchDepartment").HasKey(e => e.DoctorBranchDepartmentId);
            modelBuilder.Entity<DoctorSchedule>().ToTable("DoctorSchedule").HasKey(e => e.DoctorScheduleId);

            modelBuilder.Entity<DoctorSpecialty>().ToTable("DoctorSpecialty")
                .HasKey(e => new { e.DoctorId, e.SpecialtyId });

            modelBuilder.Entity<Feedback>().ToTable("Feedback").HasKey(e => e.FeedbackId);
            modelBuilder.Entity<InsuranceClaim>().ToTable("InsuranceClaim").HasKey(e => e.InsuranceClaimId);
            modelBuilder.Entity<InsurancePolicy>().ToTable("InsurancePolicy").HasKey(e => e.InsurancePolicyId);
            modelBuilder.Entity<Invoice>().ToTable("Invoice").HasKey(e => e.InvoiceId);
            modelBuilder.Entity<InvoiceItem>().ToTable("InvoiceItem").HasKey(e => e.InvoiceItemId);

            modelBuilder.Entity<Notification>().ToTable("Notification").HasKey(e => e.NotificationId);
            modelBuilder.Entity<NotificationDelivery>().ToTable("NotificationDelivery").HasKey(e => e.NotificationDeliveryId);
            modelBuilder.Entity<NotificationTemplate>().ToTable("NotificationTemplate").HasKey(e => e.NotificationTemplateId);

            modelBuilder.Entity<Patient>().ToTable("Patient").HasKey(e => e.PatientId);
            modelBuilder.Entity<Payment>().ToTable("Payment").HasKey(e => e.PaymentId);
            modelBuilder.Entity<Permission>().ToTable("Permission").HasKey(e => e.PermissionId);
            modelBuilder.Entity<Prescription>().ToTable("Prescription").HasKey(e => e.PrescriptionId);
            modelBuilder.Entity<PrescriptionItem>().ToTable("PrescriptionItem").HasKey(e => e.PrescriptionItemId);
            modelBuilder.Entity<QueueToken>().ToTable("QueueToken").HasKey(e => e.QueueTokenId);
            modelBuilder.Entity<Referral>().ToTable("Referral").HasKey(e => e.ReferralId);
            modelBuilder.Entity<Refund>().ToTable("Refund").HasKey(e => e.RefundId);

            modelBuilder.Entity<Role>().ToTable("Role").HasKey(e => e.Id);
            modelBuilder.Entity<RoleClaim>().ToTable("RoleClaim").HasKey(e => e.Id);
            modelBuilder.Entity<RolePermission>().ToTable("RolePermission").HasKey(e => e.RolePermissionId);

            modelBuilder.Entity<ScheduleException>().ToTable("ScheduleException").HasKey(e => e.ScheduleExceptionId);
            modelBuilder.Entity<ScheduleSlot>().ToTable("ScheduleSlot").HasKey(e => e.ScheduleSlotId);
            modelBuilder.Entity<Specialty>().ToTable("Specialty").HasKey(e => e.SpecialtyId);
            modelBuilder.Entity<SystemSetting>().ToTable("SystemSetting").HasKey(e => e.SystemSettingId);

            modelBuilder.Entity<UserBranch>().ToTable("UserBranch").HasKey(e => e.UserBranchId);
            modelBuilder.Entity<UserClaim>().ToTable("UserClaim").HasKey(e => e.Id);

            modelBuilder.Entity<UserLogin>().ToTable("UserLogin")
                .HasKey(e => new { e.LoginProvider, e.ProviderKey });

            modelBuilder.Entity<UserRole>().ToTable("UserRole")
                .HasKey(e => new { e.UserId, e.RoleId });

            modelBuilder.Entity<UserToken>().ToTable("UserToken")
                .HasKey(e => new { e.UserId, e.LoginProvider, e.Name });

            modelBuilder.Entity<VitalSign>().ToTable("VitalSign").HasKey(e => e.VitalSignId);
            modelBuilder.Entity<WebhookEvent>().ToTable("WebhookEvent").HasKey(e => e.WebhookEventId);


            // ==========================================
            // PART 2: FOREIGN KEY RELATIONSHIPS
            // Connects related entities using their actual navigation properties and foreign key fields.
            // Identity relationships explicitly use the corresponding navigation collections.
            // ==========================================

            // AI Interaction Log
            modelBuilder.Entity<AIInteractionLog>().HasOne(e => e.ApprovedByUser).WithMany(u => u.AIInteractionLogs).HasForeignKey(e => e.ApprovedByUserId).OnDelete(DeleteBehavior.NoAction);
            modelBuilder.Entity<AIInteractionLog>().HasOne(e => e.Consultation).WithMany(c => c.AIInteractionLogs).HasForeignKey(e => e.ConsultationId).OnDelete(DeleteBehavior.NoAction);

            // Appointment
            modelBuilder.Entity<Appointment>().HasOne(e => e.BookedByUser).WithMany(u => u.Appointments).HasForeignKey(e => e.BookedByUserId).OnDelete(DeleteBehavior.NoAction);
            modelBuilder.Entity<Appointment>().HasOne(e => e.Patient).WithMany(p => p.Appointments).HasForeignKey(e => e.PatientId).OnDelete(DeleteBehavior.NoAction);
            modelBuilder.Entity<Appointment>().HasOne(e => e.ScheduleSlot).WithMany(s => s.Appointments).HasForeignKey(e => e.ScheduleSlotId).OnDelete(DeleteBehavior.NoAction);

            // Appointment Status History
            modelBuilder.Entity<AppointmentStatusHistory>().HasOne(e => e.Appointment).WithMany(a => a.AppointmentStatusHistories).HasForeignKey(e => e.AppointmentId).OnDelete(DeleteBehavior.NoAction);
            modelBuilder.Entity<AppointmentStatusHistory>().HasOne(e => e.ChangedByUser).WithMany(u => u.AppointmentStatusHistories).HasForeignKey(e => e.ChangedByUserId).OnDelete(DeleteBehavior.NoAction);

            // Appointment Waitlist
            modelBuilder.Entity<AppointmentWaitlist>().HasOne(e => e.DoctorBranchDepartment).WithMany(d => d.AppointmentWaitlists).HasForeignKey(e => e.DoctorBranchDepartmentId).OnDelete(DeleteBehavior.NoAction);
            modelBuilder.Entity<AppointmentWaitlist>().HasOne(e => e.Patient).WithMany(p => p.AppointmentWaitlists).HasForeignKey(e => e.PatientId).OnDelete(DeleteBehavior.NoAction);

            // Branch and Department
            modelBuilder.Entity<BranchDepartment>().HasOne(e => e.Branch).WithMany(b => b.BranchDepartments).HasForeignKey(e => e.BranchId).OnDelete(DeleteBehavior.NoAction);
            modelBuilder.Entity<BranchDepartment>().HasOne(e => e.Department).WithMany(d => d.BranchDepartments).HasForeignKey(e => e.DepartmentId).OnDelete(DeleteBehavior.NoAction);
            modelBuilder.Entity<BranchHoliday>().HasOne(e => e.Branch).WithMany(b => b.BranchHolidays).HasForeignKey(e => e.BranchId).OnDelete(DeleteBehavior.NoAction);
            modelBuilder.Entity<BranchService>().HasOne(e => e.Branch).WithMany(b => b.BranchServices).HasForeignKey(e => e.BranchId).OnDelete(DeleteBehavior.NoAction);
            modelBuilder.Entity<BranchWorkingHour>().HasOne(e => e.Branch).WithMany(b => b.BranchWorkingHours).HasForeignKey(e => e.BranchId).OnDelete(DeleteBehavior.NoAction);

            // ClinicalNote relationships
            modelBuilder.Entity<ClinicalNote>().HasOne(e => e.ApprovedByUser).WithMany(u => u.ApprovedByClinicalNotes).HasForeignKey(e => e.ApprovedByUserId).OnDelete(DeleteBehavior.NoAction);
            modelBuilder.Entity<ClinicalNote>().HasOne(e => e.AuthorUser).WithMany(u => u.AuthorClinicalNotes).HasForeignKey(e => e.AuthorUserId).OnDelete(DeleteBehavior.NoAction);
            modelBuilder.Entity<ClinicalNote>().HasOne(e => e.Consultation).WithMany(c => c.ClinicalNotes).HasForeignKey(e => e.ConsultationId).OnDelete(DeleteBehavior.NoAction);
            modelBuilder.Entity<ClinicalNote>().HasOne(e => e.PreviousVersion).WithMany(e => e.ClinicalNotes).HasForeignKey(e => e.PreviousVersionId).OnDelete(DeleteBehavior.NoAction);

            // Consultation
            modelBuilder.Entity<Consultation>().HasOne(e => e.Appointment).WithMany(a => a.Consultations).HasForeignKey(e => e.AppointmentId).OnDelete(DeleteBehavior.NoAction);
            modelBuilder.Entity<Consultation>().HasOne(e => e.Doctor).WithMany(d => d.Consultations).HasForeignKey(e => e.DoctorId).OnDelete(DeleteBehavior.NoAction);
            modelBuilder.Entity<Consultation>().HasOne(e => e.Patient).WithMany(p => p.Consultations).HasForeignKey(e => e.PatientId).OnDelete(DeleteBehavior.NoAction);

            // Department Specialty
            modelBuilder.Entity<DepartmentSpecialty>().HasOne(e => e.Department).WithMany(d => d.DepartmentSpecialties).HasForeignKey(e => e.DepartmentId).OnDelete(DeleteBehavior.NoAction);
            modelBuilder.Entity<DepartmentSpecialty>().HasOne(e => e.Specialty).WithMany(s => s.DepartmentSpecialties).HasForeignKey(e => e.SpecialtyId).OnDelete(DeleteBehavior.NoAction);

            // Doctor
            modelBuilder.Entity<Doctor>().HasOne(e => e.User).WithMany(u => u.Doctors).HasForeignKey(e => e.UserId).OnDelete(DeleteBehavior.NoAction);

            // Doctor Branch Department
            modelBuilder.Entity<DoctorBranchDepartment>().HasOne(e => e.AssignedByUser).WithMany(u => u.DoctorBranchDepartments).HasForeignKey(e => e.AssignedByUserId).OnDelete(DeleteBehavior.NoAction);
            modelBuilder.Entity<DoctorBranchDepartment>().HasOne(e => e.BranchDepartment).WithMany(bd => bd.DoctorBranchDepartments).HasForeignKey(e => e.BranchDepartmentId).OnDelete(DeleteBehavior.NoAction);
            modelBuilder.Entity<DoctorBranchDepartment>().HasOne(e => e.Doctor).WithMany(d => d.DoctorBranchDepartments).HasForeignKey(e => e.DoctorId).OnDelete(DeleteBehavior.NoAction);

            // Doctor Schedule
            modelBuilder.Entity<DoctorSchedule>().HasOne(e => e.DoctorBranchDepartment).WithMany(d => d.DoctorSchedules).HasForeignKey(e => e.DoctorBranchDepartmentId).OnDelete(DeleteBehavior.NoAction);

            // Doctor Specialty
            modelBuilder.Entity<DoctorSpecialty>().HasOne(e => e.Doctor).WithMany(d => d.DoctorSpecialties).HasForeignKey(e => e.DoctorId).OnDelete(DeleteBehavior.NoAction);
            modelBuilder.Entity<DoctorSpecialty>().HasOne(e => e.Specialty).WithMany(s => s.DoctorSpecialties).HasForeignKey(e => e.SpecialtyId).OnDelete(DeleteBehavior.NoAction);

            // Feedback
            modelBuilder.Entity<Feedback>().HasOne(e => e.Appointment).WithMany(a => a.Feedbacks).HasForeignKey(e => e.AppointmentId).OnDelete(DeleteBehavior.NoAction);
            modelBuilder.Entity<Feedback>().HasOne(e => e.Patient).WithMany(p => p.Feedbacks).HasForeignKey(e => e.PatientId).OnDelete(DeleteBehavior.NoAction);

            // Insurance
            modelBuilder.Entity<InsuranceClaim>().HasOne(e => e.Invoice).WithMany(i => i.InsuranceClaims).HasForeignKey(e => e.InvoiceId).OnDelete(DeleteBehavior.NoAction);
            modelBuilder.Entity<InsuranceClaim>().HasOne(e => e.InsurancePolicy).WithMany(p => p.InsuranceClaims).HasForeignKey(e => e.InsurancePolicyId).OnDelete(DeleteBehavior.NoAction);
            modelBuilder.Entity<InsurancePolicy>().HasOne(e => e.Patient).WithMany(p => p.InsurancePolicies).HasForeignKey(e => e.PatientId).OnDelete(DeleteBehavior.NoAction);

            // Invoice
            modelBuilder.Entity<Invoice>().HasOne(e => e.Appointment).WithMany(a => a.Invoices).HasForeignKey(e => e.AppointmentId).OnDelete(DeleteBehavior.NoAction);
            modelBuilder.Entity<Invoice>().HasOne(e => e.Branch).WithMany(b => b.Invoices).HasForeignKey(e => e.BranchId).OnDelete(DeleteBehavior.NoAction);
            modelBuilder.Entity<Invoice>().HasOne(e => e.Consultation).WithMany(c => c.Invoices).HasForeignKey(e => e.ConsultationId).OnDelete(DeleteBehavior.NoAction);
            modelBuilder.Entity<Invoice>().HasOne(e => e.Patient).WithMany(p => p.Invoices).HasForeignKey(e => e.PatientId).OnDelete(DeleteBehavior.NoAction);
            modelBuilder.Entity<InvoiceItem>().HasOne(e => e.Invoice).WithMany(i => i.InvoiceItems).HasForeignKey(e => e.InvoiceId).OnDelete(DeleteBehavior.NoAction);

            // Notification
            modelBuilder.Entity<Notification>().HasOne(e => e.NotificationTemplate).WithMany(t => t.Notifications).HasForeignKey(e => e.NotificationTemplateId).OnDelete(DeleteBehavior.NoAction);
            modelBuilder.Entity<Notification>().HasOne(e => e.Patient).WithMany(p => p.Notifications).HasForeignKey(e => e.PatientId).OnDelete(DeleteBehavior.NoAction);
            modelBuilder.Entity<Notification>().HasOne(e => e.User).WithMany(u => u.Notifications).HasForeignKey(e => e.UserId).OnDelete(DeleteBehavior.NoAction);
            modelBuilder.Entity<NotificationDelivery>().HasOne(e => e.Notification).WithMany(n => n.NotificationDeliveries).HasForeignKey(e => e.NotificationId).OnDelete(DeleteBehavior.NoAction);

            // Payment
            modelBuilder.Entity<Payment>().HasOne(e => e.Invoice).WithMany(i => i.Payments).HasForeignKey(e => e.InvoiceId).OnDelete(DeleteBehavior.NoAction);

            // Prescription
            modelBuilder.Entity<Prescription>().HasOne(e => e.Consultation).WithMany(c => c.Prescriptions).HasForeignKey(e => e.ConsultationId).OnDelete(DeleteBehavior.NoAction);
            modelBuilder.Entity<Prescription>().HasOne(e => e.Doctor).WithMany(d => d.Prescriptions).HasForeignKey(e => e.DoctorId).OnDelete(DeleteBehavior.NoAction);
            modelBuilder.Entity<Prescription>().HasOne(e => e.Patient).WithMany(p => p.Prescriptions).HasForeignKey(e => e.PatientId).OnDelete(DeleteBehavior.NoAction);
            modelBuilder.Entity<PrescriptionItem>().HasOne(e => e.Prescription).WithMany(p => p.PrescriptionItems).HasForeignKey(e => e.PrescriptionId).OnDelete(DeleteBehavior.NoAction);

            // Queue Token
            modelBuilder.Entity<QueueToken>().HasOne(e => e.Appointment).WithMany(a => a.QueueTokens).HasForeignKey(e => e.AppointmentId).OnDelete(DeleteBehavior.NoAction);
            modelBuilder.Entity<QueueToken>().HasOne(e => e.DoctorBranchDepartment).WithMany(d => d.QueueTokens).HasForeignKey(e => e.DoctorBranchDepartmentId).OnDelete(DeleteBehavior.NoAction);
            modelBuilder.Entity<QueueToken>().HasOne(e => e.Patient).WithMany(p => p.QueueTokens).HasForeignKey(e => e.PatientId).OnDelete(DeleteBehavior.NoAction);

            // Referral
            modelBuilder.Entity<Referral>().HasOne(e => e.Consultation).WithMany(c => c.Referrals).HasForeignKey(e => e.ConsultationId).OnDelete(DeleteBehavior.NoAction);
            modelBuilder.Entity<Referral>().HasOne(e => e.FromDoctorBranchDepartment).WithMany(d => d.FromReferrals).HasForeignKey(e => e.FromDoctorBranchDepartmentId).OnDelete(DeleteBehavior.NoAction);
            modelBuilder.Entity<Referral>().HasOne(e => e.FromDoctor).WithMany(d => d.FromReferrals).HasForeignKey(e => e.FromDoctorId).OnDelete(DeleteBehavior.NoAction);
            modelBuilder.Entity<Referral>().HasOne(e => e.Patient).WithMany(p => p.Referrals).HasForeignKey(e => e.PatientId).OnDelete(DeleteBehavior.NoAction);
            modelBuilder.Entity<Referral>().HasOne(e => e.ToDoctorBranchDepartment).WithMany(d => d.ToReferrals).HasForeignKey(e => e.ToDoctorBranchDepartmentId).OnDelete(DeleteBehavior.NoAction);
            modelBuilder.Entity<Referral>().HasOne(e => e.ToDoctor).WithMany(d => d.ToReferrals).HasForeignKey(e => e.ToDoctorId).OnDelete(DeleteBehavior.NoAction);

            // Refund
            modelBuilder.Entity<Refund>().HasOne(e => e.ApprovedByUser).WithMany(u => u.ApprovedByRefunds).HasForeignKey(e => e.ApprovedByUserId).OnDelete(DeleteBehavior.NoAction);
            modelBuilder.Entity<Refund>().HasOne(e => e.Payment).WithMany(p => p.Refunds).HasForeignKey(e => e.PaymentId).OnDelete(DeleteBehavior.NoAction);
            modelBuilder.Entity<Refund>().HasOne(e => e.RequestedByUser).WithMany(u => u.RequestedByRefunds).HasForeignKey(e => e.RequestedByUserId).OnDelete(DeleteBehavior.NoAction);

            // Role and Permission
            modelBuilder.Entity<RoleClaim>().HasOne(e => e.Role).WithMany(r => r.RoleClaims).HasForeignKey(e => e.RoleId).OnDelete(DeleteBehavior.NoAction);
            modelBuilder.Entity<RolePermission>().HasOne(e => e.Permission).WithMany(p => p.RolePermissions).HasForeignKey(e => e.PermissionId).OnDelete(DeleteBehavior.NoAction);
            modelBuilder.Entity<RolePermission>().HasOne(e => e.Role).WithMany(r => r.RolePermissions).HasForeignKey(e => e.RoleId).OnDelete(DeleteBehavior.NoAction);

            // Schedule
            modelBuilder.Entity<ScheduleException>().HasOne(e => e.ApprovedByUser).WithMany(u => u.ScheduleExceptions).HasForeignKey(e => e.ApprovedByUserId).OnDelete(DeleteBehavior.NoAction);
            modelBuilder.Entity<ScheduleException>().HasOne(e => e.DoctorBranchDepartment).WithMany(d => d.ScheduleExceptions).HasForeignKey(e => e.DoctorBranchDepartmentId).OnDelete(DeleteBehavior.NoAction);
            modelBuilder.Entity<ScheduleSlot>().HasOne(e => e.DoctorBranchDepartment).WithMany(d => d.ScheduleSlots).HasForeignKey(e => e.DoctorBranchDepartmentId).OnDelete(DeleteBehavior.NoAction);

            // System Setting
            modelBuilder.Entity<SystemSetting>().HasOne(e => e.UpdatedByUser).WithMany(u => u.SystemSettings).HasForeignKey(e => e.UpdatedByUserId).OnDelete(DeleteBehavior.NoAction);

            // User Branch
            modelBuilder.Entity<UserBranch>().HasOne(e => e.AssignedByUser).WithMany(u => u.AssignedByUserBranches).HasForeignKey(e => e.AssignedByUserId).OnDelete(DeleteBehavior.NoAction);
            modelBuilder.Entity<UserBranch>().HasOne(e => e.Branch).WithMany(b => b.UserBranches).HasForeignKey(e => e.BranchId).OnDelete(DeleteBehavior.NoAction);
            modelBuilder.Entity<UserBranch>().HasOne(e => e.User).WithMany(u => u.UserUserBranches).HasForeignKey(e => e.UserId).OnDelete(DeleteBehavior.NoAction);

            // Identity Support Tables
            modelBuilder.Entity<UserClaim>().HasOne(e => e.User).WithMany(u => u.UserClaims).HasForeignKey(e => e.UserId).OnDelete(DeleteBehavior.NoAction);
            modelBuilder.Entity<UserLogin>().HasOne(e => e.User).WithMany(u => u.UserLogins).HasForeignKey(e => e.UserId).OnDelete(DeleteBehavior.NoAction);
            modelBuilder.Entity<UserRole>().HasOne(e => e.User).WithMany(u => u.UserRoles).HasForeignKey(e => e.UserId).OnDelete(DeleteBehavior.NoAction);
            modelBuilder.Entity<UserRole>().HasOne(e => e.Role).WithMany(r => r.UserRoles).HasForeignKey(e => e.RoleId).OnDelete(DeleteBehavior.NoAction);
            modelBuilder.Entity<UserToken>().HasOne(e => e.User).WithMany(u => u.UserTokens).HasForeignKey(e => e.UserId).OnDelete(DeleteBehavior.NoAction);

            // Vital Sign
            modelBuilder.Entity<VitalSign>().HasOne(e => e.Consultation).WithMany(c => c.VitalSigns).HasForeignKey(e => e.ConsultationId).OnDelete(DeleteBehavior.NoAction);
            modelBuilder.Entity<VitalSign>().HasOne(e => e.RecordedByUser).WithMany(u => u.VitalSigns).HasForeignKey(e => e.RecordedByUserId).OnDelete(DeleteBehavior.NoAction);




            // ==========================================
            // PART 4A: UNIQUE CONSTRAINTS AND INDEXES
            // Creates indexes to improve lookup performance and prevent duplicate values where required.
            // ==========================================

            // Branch
            modelBuilder.Entity<Branch>()
                .HasIndex(e => e.BranchCode)
                .IsUnique();

            // Appointment
            modelBuilder.Entity<Appointment>()
                .HasIndex(e => e.AppointmentNo)
                .IsUnique();

            // Branch Department
            modelBuilder.Entity<BranchDepartment>()
                .HasIndex(e => new { e.BranchId, e.DepartmentId })
                .IsUnique();

            // Branch Holiday
            modelBuilder.Entity<BranchHoliday>()
                .HasIndex(e => new { e.BranchId, e.HolidayDate })
                .IsUnique();

            // Branch Service
            modelBuilder.Entity<BranchService>()
                .HasIndex(e => new { e.BranchId, e.ServiceCode })
                .IsUnique();

            // Branch Working Hour
            modelBuilder.Entity<BranchWorkingHour>()
                .HasIndex(e => new { e.BranchId, e.DayOfWeek })
                .IsUnique();

            // Consultation
            modelBuilder.Entity<Consultation>()
                .HasIndex(e => e.AppointmentId)
                .IsUnique();

            // Department
            modelBuilder.Entity<Department>()
                .HasIndex(e => e.DepartmentCode)
                .IsUnique();

            modelBuilder.Entity<Department>()
                .HasIndex(e => e.DepartmentName)
                .IsUnique();

            // Doctor
            modelBuilder.Entity<Doctor>()
                .HasIndex(e => e.DoctorCode)
                .IsUnique();

            modelBuilder.Entity<Doctor>()
                .HasIndex(e => e.RegistrationNumber)
                .IsUnique();

            // Doctor Branch Department
            modelBuilder.Entity<DoctorBranchDepartment>()
                .HasIndex(e => new { e.DoctorId, e.BranchDepartmentId })
                .IsUnique();

            // Insurance Claim
            modelBuilder.Entity<InsuranceClaim>()
                .HasIndex(e => e.ClaimNo)
                .IsUnique();

            // Insurance Policy
            modelBuilder.Entity<InsurancePolicy>()
                .HasIndex(e => new { e.ProviderName, e.PolicyNumber })
                .IsUnique();

            // Invoice
            modelBuilder.Entity<Invoice>()
                .HasIndex(e => e.InvoiceNo)
                .IsUnique();

            // Notification Delivery
            modelBuilder.Entity<NotificationDelivery>()
                .HasIndex(e => new { e.NotificationId, e.AttemptNo })
                .IsUnique();

            // Notification Template
            modelBuilder.Entity<NotificationTemplate>()
                .HasIndex(e => e.TemplateCode)
                .IsUnique();

            // Patient
            modelBuilder.Entity<Patient>()
                .HasIndex(e => e.PatientNo)
                .IsUnique();

            // Prescription
            modelBuilder.Entity<Prescription>()
                .HasIndex(e => e.PrescriptionNo)
                .IsUnique();

            // Queue Token
            modelBuilder.Entity<QueueToken>()
                .HasIndex(e => new
                {
                    e.DoctorBranchDepartmentId,
                    e.TokenDate,
                    e.TokenNumber
                })
                .IsUnique();

            // Referral
            modelBuilder.Entity<Referral>()
                .HasIndex(e => e.ReferralNo)
                .IsUnique();

            // Schedule Slot
            modelBuilder.Entity<ScheduleSlot>()
                .HasIndex(e => new
                {
                    e.DoctorBranchDepartmentId,
                    e.SlotDate,
                    e.StartTime
                })
                .IsUnique();

            // Specialty
            modelBuilder.Entity<Specialty>()
                .HasIndex(e => e.SpecialtyCode)
                .IsUnique();

            modelBuilder.Entity<Specialty>()
                .HasIndex(e => e.SpecialtyName)
                .IsUnique();

            // System Setting
            modelBuilder.Entity<SystemSetting>()
                .HasIndex(e => e.SettingKey)
                .IsUnique();

            // Webhook Event
            modelBuilder.Entity<WebhookEvent>()
                .HasIndex(e => new { e.ProviderName, e.EventId })
                .IsUnique();

            // Role Permission
            modelBuilder.Entity<RolePermission>()
                .HasIndex(e => new { e.RoleId, e.PermissionId })
                .IsUnique();

            // User Branch
            modelBuilder.Entity<UserBranch>()
                .HasIndex(e => new { e.UserId, e.BranchId })
                .IsUnique();

            // Permission
            modelBuilder.Entity<Permission>()
                .HasIndex(e => e.PermissionName)
                .IsUnique();

            // Role
            modelBuilder.Entity<Role>()
                .HasIndex(e => e.NormalizedName)
                .IsUnique();



            // ==========================================
            // PART 4B: DEFAULT VALUE CONFIGURATION
            // Defines values that the database uses automatically when no value is supplied.
            // ==========================================

            // AI Interaction Log
            modelBuilder.Entity<AIInteractionLog>()
                .Property(e => e.ApprovalStatus).HasDefaultValue("Draft");
            modelBuilder.Entity<AIInteractionLog>()
                .Property(e => e.CreatedAt).HasDefaultValueSql("SYSDATETIME()");

            // Application User
            modelBuilder.Entity<ApplicationUser>()
                .Property(e => e.IsActive).HasDefaultValue(true);
            modelBuilder.Entity<ApplicationUser>()
                .Property(e => e.CreatedAt).HasDefaultValueSql("SYSDATETIME()");
            modelBuilder.Entity<ApplicationUser>()
                .Property(e => e.EmailConfirmed).HasDefaultValue(false);
            modelBuilder.Entity<ApplicationUser>()
                .Property(e => e.PhoneNumberConfirmed).HasDefaultValue(false);
            modelBuilder.Entity<ApplicationUser>()
                .Property(e => e.TwoFactorEnabled).HasDefaultValue(false);
            modelBuilder.Entity<ApplicationUser>()
                .Property(e => e.LockoutEnabled).HasDefaultValue(false);
            modelBuilder.Entity<ApplicationUser>()
                .Property(e => e.AccessFailedCount).HasDefaultValue(0);

            // Appointment
            modelBuilder.Entity<Appointment>()
                .Property(e => e.AppointmentType).HasDefaultValue("InPerson");
            modelBuilder.Entity<Appointment>()
                .Property(e => e.Status).HasDefaultValue("Pending");
            modelBuilder.Entity<Appointment>()
                .Property(e => e.PaymentRequired).HasDefaultValue(false);
            modelBuilder.Entity<Appointment>()
                .Property(e => e.IsSlotReserved).HasDefaultValue(true);
            modelBuilder.Entity<Appointment>()
                .Property(e => e.BookingSource).HasDefaultValue("Website");
            modelBuilder.Entity<Appointment>()
                .Property(e => e.CreatedAt).HasDefaultValueSql("SYSDATETIME()");

            // Appointment Status History
            modelBuilder.Entity<AppointmentStatusHistory>()
                .Property(e => e.ChangedAt).HasDefaultValueSql("SYSDATETIME()");

            // Appointment Waitlist
            modelBuilder.Entity<AppointmentWaitlist>()
                .Property(e => e.Status).HasDefaultValue("Waiting");
            modelBuilder.Entity<AppointmentWaitlist>()
                .Property(e => e.CreatedAt).HasDefaultValueSql("SYSDATETIME()");

            // Audit Log
            modelBuilder.Entity<AuditLog>()
                .Property(e => e.CreatedAt).HasDefaultValueSql("SYSUTCDATETIME()");

            // Branch
            modelBuilder.Entity<Branch>()
                .Property(e => e.IsActive).HasDefaultValue(true);
            modelBuilder.Entity<Branch>()
                .Property(e => e.CreatedAt).HasDefaultValueSql("SYSDATETIME()");

            // Branch Department
            modelBuilder.Entity<BranchDepartment>()
                .Property(e => e.IsActive).HasDefaultValue(true);
            modelBuilder.Entity<BranchDepartment>()
                .Property(e => e.CreatedAt).HasDefaultValueSql("SYSDATETIME()");

            // Branch Holiday
            modelBuilder.Entity<BranchHoliday>()
                .Property(e => e.IsActive).HasDefaultValue(true);
            modelBuilder.Entity<BranchHoliday>()
                .Property(e => e.CreatedAt).HasDefaultValueSql("SYSDATETIME()");

            // Branch Service
            modelBuilder.Entity<BranchService>()
                .Property(e => e.BasePrice).HasDefaultValue(0);
            modelBuilder.Entity<BranchService>()
                .Property(e => e.IsActive).HasDefaultValue(true);
            modelBuilder.Entity<BranchService>()
                .Property(e => e.CreatedAt).HasDefaultValueSql("SYSDATETIME()");

            // Branch Working Hour
            modelBuilder.Entity<BranchWorkingHour>()
                .Property(e => e.IsClosed).HasDefaultValue(false);

            // Clinical Note
            modelBuilder.Entity<ClinicalNote>()
                .Property(e => e.VersionNumber).HasDefaultValue(1);
            modelBuilder.Entity<ClinicalNote>()
                .Property(e => e.IsAiDraft).HasDefaultValue(false);
            modelBuilder.Entity<ClinicalNote>()
                .Property(e => e.ApprovalStatus).HasDefaultValue("Draft");
            modelBuilder.Entity<ClinicalNote>()
                .Property(e => e.CreatedAt).HasDefaultValueSql("SYSDATETIME()");

            // Consultation
            modelBuilder.Entity<Consultation>()
                .Property(e => e.StartedAt).HasDefaultValueSql("SYSDATETIME()");
            modelBuilder.Entity<Consultation>()
                .Property(e => e.Status).HasDefaultValue("InProgress");
            modelBuilder.Entity<Consultation>()
                .Property(e => e.CreatedAt).HasDefaultValueSql("SYSDATETIME()");

            // Department
            modelBuilder.Entity<Department>()
                .Property(e => e.IsActive).HasDefaultValue(true);
            modelBuilder.Entity<Department>()
                .Property(e => e.CreatedAt).HasDefaultValueSql("SYSDATETIME()");

            // Doctor
            modelBuilder.Entity<Doctor>()
                .Property(e => e.YearsOfExperience).HasDefaultValue(0);
            modelBuilder.Entity<Doctor>()
                .Property(e => e.ConsultationFee).HasDefaultValue(0);
            modelBuilder.Entity<Doctor>()
                .Property(e => e.IsActive).HasDefaultValue(true);
            modelBuilder.Entity<Doctor>()
                .Property(e => e.CreatedAt).HasDefaultValueSql("SYSDATETIME()");

            // Doctor Branch Department
            modelBuilder.Entity<DoctorBranchDepartment>()
                .Property(e => e.IsPrimary).HasDefaultValue(false);
            modelBuilder.Entity<DoctorBranchDepartment>()
                .Property(e => e.IsActive).HasDefaultValue(true);
            modelBuilder.Entity<DoctorBranchDepartment>()
                .Property(e => e.StartDate).HasDefaultValueSql("CONVERT(date, SYSDATETIME())");
            modelBuilder.Entity<DoctorBranchDepartment>()
                .Property(e => e.CreatedAt).HasDefaultValueSql("SYSDATETIME()");

            // Doctor Schedule
            modelBuilder.Entity<DoctorSchedule>()
                .Property(e => e.Capacity).HasDefaultValue(1);
            modelBuilder.Entity<DoctorSchedule>()
                .Property(e => e.IsActive).HasDefaultValue(true);
            modelBuilder.Entity<DoctorSchedule>()
                .Property(e => e.CreatedAt).HasDefaultValueSql("SYSDATETIME()");

            // Doctor Specialty
            modelBuilder.Entity<DoctorSpecialty>()
                .Property(e => e.IsPrimary).HasDefaultValue(false);
            modelBuilder.Entity<DoctorSpecialty>()
                .Property(e => e.AssignedAt).HasDefaultValueSql("SYSDATETIME()");

            // Feedback
            modelBuilder.Entity<Feedback>()
                .Property(e => e.CreatedAt).HasDefaultValueSql("SYSDATETIME()");

            // Insurance Claim
            modelBuilder.Entity<InsuranceClaim>()
                .Property(e => e.ApprovedAmount).HasDefaultValue(0);
            modelBuilder.Entity<InsuranceClaim>()
                .Property(e => e.Status).HasDefaultValue("Draft");

            // Insurance Policy
            modelBuilder.Entity<InsurancePolicy>()
                .Property(e => e.Status).HasDefaultValue("Active");
            modelBuilder.Entity<InsurancePolicy>()
                .Property(e => e.CreatedAt).HasDefaultValueSql("SYSDATETIME()");

            // Invoice
            modelBuilder.Entity<Invoice>()
                .Property(e => e.DiscountAmount).HasDefaultValue(0);
            modelBuilder.Entity<Invoice>()
                .Property(e => e.TaxAmount).HasDefaultValue(0);
            modelBuilder.Entity<Invoice>()
                .Property(e => e.Status).HasDefaultValue("Draft");
            modelBuilder.Entity<Invoice>()
                .Property(e => e.IssuedAt).HasDefaultValueSql("SYSDATETIME()");

            // Invoice Item
            modelBuilder.Entity<InvoiceItem>()
                .Property(e => e.DiscountAmount).HasDefaultValue(0);
            modelBuilder.Entity<InvoiceItem>()
                .Property(e => e.TaxAmount).HasDefaultValue(0);

            // Notification
            modelBuilder.Entity<Notification>()
                .Property(e => e.Status).HasDefaultValue("Queued");
            modelBuilder.Entity<Notification>()
                .Property(e => e.CreatedAt).HasDefaultValueSql("SYSDATETIME()");

            // Notification Delivery
            modelBuilder.Entity<NotificationDelivery>()
                .Property(e => e.AttemptedAt).HasDefaultValueSql("SYSDATETIME()");

            // Notification Template
            modelBuilder.Entity<NotificationTemplate>()
                .Property(e => e.IsActive).HasDefaultValue(true);
            modelBuilder.Entity<NotificationTemplate>()
                .Property(e => e.UpdatedAt).HasDefaultValueSql("SYSDATETIME()");

            // Patient
            modelBuilder.Entity<Patient>()
                .Property(e => e.IsActive).HasDefaultValue(true);
            modelBuilder.Entity<Patient>()
                .Property(e => e.CreatedAt).HasDefaultValueSql("SYSDATETIME()");

            // Payment
            modelBuilder.Entity<Payment>()
                .Property(e => e.Currency).HasDefaultValue("BDT");
            modelBuilder.Entity<Payment>()
                .Property(e => e.Status).HasDefaultValue("Pending");
            modelBuilder.Entity<Payment>()
                .Property(e => e.CreatedAt).HasDefaultValueSql("SYSDATETIME()");

            // Prescription
            modelBuilder.Entity<Prescription>()
                .Property(e => e.Status).HasDefaultValue("Draft");
            modelBuilder.Entity<Prescription>()
                .Property(e => e.IssuedAt).HasDefaultValueSql("SYSDATETIME()");

            // Prescription Item
            modelBuilder.Entity<PrescriptionItem>()
                .Property(e => e.DispensedQuantity).HasDefaultValue(0);

            // Queue Token
            modelBuilder.Entity<QueueToken>()
                .Property(e => e.Priority).HasDefaultValue("Normal");
            modelBuilder.Entity<QueueToken>()
                .Property(e => e.Status).HasDefaultValue("Waiting");
            modelBuilder.Entity<QueueToken>()
                .Property(e => e.CreatedAt).HasDefaultValueSql("SYSDATETIME()");

            // Referral
            modelBuilder.Entity<Referral>()
                .Property(e => e.Status).HasDefaultValue("Pending");
            modelBuilder.Entity<Referral>()
                .Property(e => e.CreatedAt).HasDefaultValueSql("SYSDATETIME()");

            // Refund
            modelBuilder.Entity<Refund>()
                .Property(e => e.Status).HasDefaultValue("Requested");
            modelBuilder.Entity<Refund>()
                .Property(e => e.RequestedAt).HasDefaultValueSql("SYSDATETIME()");

            // Schedule Exception
            modelBuilder.Entity<ScheduleException>()
                .Property(e => e.Status).HasDefaultValue("Pending");
            modelBuilder.Entity<ScheduleException>()
                .Property(e => e.CreatedAt).HasDefaultValueSql("SYSDATETIME()");

            // Schedule Slot
            modelBuilder.Entity<ScheduleSlot>()
                .Property(e => e.Capacity).HasDefaultValue(1);
            modelBuilder.Entity<ScheduleSlot>()
                .Property(e => e.IsBlocked).HasDefaultValue(false);
            modelBuilder.Entity<ScheduleSlot>()
                .Property(e => e.CreatedAt).HasDefaultValueSql("SYSDATETIME()");

            // Specialty
            modelBuilder.Entity<Specialty>()
                .Property(e => e.IsActive).HasDefaultValue(true);
            modelBuilder.Entity<Specialty>()
                .Property(e => e.CreatedAt).HasDefaultValueSql("SYSDATETIME()");

            // System Setting
            modelBuilder.Entity<SystemSetting>()
                .Property(e => e.DataType).HasDefaultValue("String");
            modelBuilder.Entity<SystemSetting>()
                .Property(e => e.IsEncrypted).HasDefaultValue(false);
            modelBuilder.Entity<SystemSetting>()
                .Property(e => e.IsActive).HasDefaultValue(true);
            modelBuilder.Entity<SystemSetting>()
                .Property(e => e.UpdatedAt).HasDefaultValueSql("SYSDATETIME()");

            // User Branch
            modelBuilder.Entity<UserBranch>()
                .Property(e => e.IsPrimary).HasDefaultValue(false);
            modelBuilder.Entity<UserBranch>()
                .Property(e => e.IsActive).HasDefaultValue(true);
            modelBuilder.Entity<UserBranch>()
                .Property(e => e.AssignedAt).HasDefaultValueSql("SYSDATETIME()");

            // Vital Sign
            modelBuilder.Entity<VitalSign>()
                .Property(e => e.RecordedAt).HasDefaultValueSql("SYSDATETIME()");

            // Webhook Event
            modelBuilder.Entity<WebhookEvent>()
                .Property(e => e.ProcessingStatus).HasDefaultValue("Received");
            modelBuilder.Entity<WebhookEvent>()
                .Property(e => e.ReceivedAt).HasDefaultValueSql("SYSDATETIME()");



            // ==========================================
            // PART 5A: STRING COLUMN TYPE AND LENGTH
            // Defines SQL Server string column types and maximum lengths.
            // ==========================================

            // AIInteractionLog
            modelBuilder.Entity<AIInteractionLog>().Property(e => e.UserId).HasMaxLength(450).HasColumnType("nvarchar(450)");
            modelBuilder.Entity<AIInteractionLog>().Property(e => e.UserRole).HasMaxLength(100).HasColumnType("nvarchar(100)");
            modelBuilder.Entity<AIInteractionLog>().Property(e => e.Purpose).HasMaxLength(100).HasColumnType("nvarchar(100)");
            modelBuilder.Entity<AIInteractionLog>().Property(e => e.InputSummary).HasColumnType("nvarchar(max)");
            modelBuilder.Entity<AIInteractionLog>().Property(e => e.OutputContent).HasColumnType("nvarchar(max)");
            modelBuilder.Entity<AIInteractionLog>().Property(e => e.ApprovalStatus).HasMaxLength(20).HasColumnType("nvarchar(20)");
            modelBuilder.Entity<AIInteractionLog>().Property(e => e.ApprovedByUserId).HasMaxLength(450).HasColumnType("nvarchar(450)");

            // ApplicationUser
            modelBuilder.Entity<ApplicationUser>().Property(e => e.Id).HasMaxLength(450).HasColumnType("nvarchar(450)");
            modelBuilder.Entity<ApplicationUser>().Property(e => e.UserName).HasMaxLength(256).HasColumnType("nvarchar(256)");
            modelBuilder.Entity<ApplicationUser>().Property(e => e.Email).HasMaxLength(256).HasColumnType("nvarchar(256)");
            modelBuilder.Entity<ApplicationUser>().Property(e => e.PhoneNumber).HasMaxLength(20).HasColumnType("nvarchar(20)");
            modelBuilder.Entity<ApplicationUser>().Property(e => e.PasswordHash).HasColumnType("nvarchar(max)");
            modelBuilder.Entity<ApplicationUser>().Property(e => e.FullName).HasMaxLength(150).HasColumnType("nvarchar(150)");
            modelBuilder.Entity<ApplicationUser>().Property(e => e.ProfileImage).HasMaxLength(500).HasColumnType("nvarchar(500)");
            modelBuilder.Entity<ApplicationUser>().Property(e => e.NormalizedUserName).HasMaxLength(256).HasColumnType("nvarchar(256)");
            modelBuilder.Entity<ApplicationUser>().Property(e => e.NormalizedEmail).HasMaxLength(256).HasColumnType("nvarchar(256)");
            modelBuilder.Entity<ApplicationUser>().Property(e => e.SecurityStamp).HasColumnType("nvarchar(max)");
            modelBuilder.Entity<ApplicationUser>().Property(e => e.ConcurrencyStamp).HasColumnType("nvarchar(max)");

            // Appointment
            modelBuilder.Entity<Appointment>().Property(e => e.AppointmentNo).HasMaxLength(40).HasColumnType("nvarchar(40)");
            modelBuilder.Entity<Appointment>().Property(e => e.AppointmentType).HasMaxLength(20).HasColumnType("nvarchar(20)");
            modelBuilder.Entity<Appointment>().Property(e => e.Status).HasMaxLength(20).HasColumnType("nvarchar(20)");
            modelBuilder.Entity<Appointment>().Property(e => e.BookingSource).HasMaxLength(20).HasColumnType("nvarchar(20)");
            modelBuilder.Entity<Appointment>().Property(e => e.BookedByUserId).HasMaxLength(450).HasColumnType("nvarchar(450)");
            modelBuilder.Entity<Appointment>().Property(e => e.CancellationReason).HasMaxLength(500).HasColumnType("nvarchar(500)");

            // AppointmentStatusHistory
            modelBuilder.Entity<AppointmentStatusHistory>().Property(e => e.OldStatus).HasMaxLength(20).HasColumnType("nvarchar(20)");
            modelBuilder.Entity<AppointmentStatusHistory>().Property(e => e.NewStatus).HasMaxLength(20).HasColumnType("nvarchar(20)");
            modelBuilder.Entity<AppointmentStatusHistory>().Property(e => e.ChangedByUserId).HasMaxLength(450).HasColumnType("nvarchar(450)");
            modelBuilder.Entity<AppointmentStatusHistory>().Property(e => e.Reason).HasMaxLength(500).HasColumnType("nvarchar(500)");

            // AppointmentWaitlist
            modelBuilder.Entity<AppointmentWaitlist>().Property(e => e.Status).HasMaxLength(20).HasColumnType("nvarchar(20)");

            // AuditLog
            modelBuilder.Entity<AuditLog>().Property(e => e.UserId).HasMaxLength(450).HasColumnType("nvarchar(450)");
            modelBuilder.Entity<AuditLog>().Property(e => e.Action).HasMaxLength(100).HasColumnType("nvarchar(100)");
            modelBuilder.Entity<AuditLog>().Property(e => e.EntityName).HasMaxLength(150).HasColumnType("nvarchar(150)");
            modelBuilder.Entity<AuditLog>().Property(e => e.EntityId).HasMaxLength(150).HasColumnType("nvarchar(150)");
            modelBuilder.Entity<AuditLog>().Property(e => e.OldValues).HasColumnType("nvarchar(max)");
            modelBuilder.Entity<AuditLog>().Property(e => e.NewValues).HasColumnType("nvarchar(max)");
            modelBuilder.Entity<AuditLog>().Property(e => e.IPAddress).HasMaxLength(45).HasColumnType("nvarchar(45)");
            modelBuilder.Entity<AuditLog>().Property(e => e.UserAgent).HasMaxLength(500).HasColumnType("nvarchar(500)");

            // Branch
            modelBuilder.Entity<Branch>().Property(e => e.BranchCode).HasMaxLength(20).HasColumnType("nvarchar(20)");
            modelBuilder.Entity<Branch>().Property(e => e.BranchName).HasMaxLength(150).HasColumnType("nvarchar(150)");
            modelBuilder.Entity<Branch>().Property(e => e.BranchType).HasMaxLength(50).HasColumnType("nvarchar(50)");
            modelBuilder.Entity<Branch>().Property(e => e.Phone).HasMaxLength(20).HasColumnType("nvarchar(20)");
            modelBuilder.Entity<Branch>().Property(e => e.Email).HasMaxLength(150).HasColumnType("nvarchar(150)");
            modelBuilder.Entity<Branch>().Property(e => e.AddressLine).HasMaxLength(250).HasColumnType("nvarchar(250)");
            modelBuilder.Entity<Branch>().Property(e => e.City).HasMaxLength(100).HasColumnType("nvarchar(100)");
            modelBuilder.Entity<Branch>().Property(e => e.District).HasMaxLength(100).HasColumnType("nvarchar(100)");
            modelBuilder.Entity<Branch>().Property(e => e.PostalCode).HasMaxLength(20).HasColumnType("nvarchar(20)");

            // BranchHoliday
            modelBuilder.Entity<BranchHoliday>().Property(e => e.HolidayName).HasMaxLength(150).HasColumnType("nvarchar(150)");
            modelBuilder.Entity<BranchHoliday>().Property(e => e.Description).HasMaxLength(250).HasColumnType("nvarchar(250)");

            // BranchService
            modelBuilder.Entity<BranchService>().Property(e => e.ServiceCode).HasMaxLength(30).HasColumnType("nvarchar(30)");
            modelBuilder.Entity<BranchService>().Property(e => e.ServiceName).HasMaxLength(150).HasColumnType("nvarchar(150)");
            modelBuilder.Entity<BranchService>().Property(e => e.Description).HasMaxLength(500).HasColumnType("nvarchar(500)");

            // ClinicalNote
            modelBuilder.Entity<ClinicalNote>().Property(e => e.AuthorUserId).HasMaxLength(450).HasColumnType("nvarchar(450)");
            modelBuilder.Entity<ClinicalNote>().Property(e => e.NoteType).HasMaxLength(30).HasColumnType("nvarchar(30)");
            modelBuilder.Entity<ClinicalNote>().Property(e => e.Content).HasColumnType("nvarchar(max)");
            modelBuilder.Entity<ClinicalNote>().Property(e => e.ApprovalStatus).HasMaxLength(20).HasColumnType("nvarchar(20)");
            modelBuilder.Entity<ClinicalNote>().Property(e => e.ApprovedByUserId).HasMaxLength(450).HasColumnType("nvarchar(450)");



            // ==========================================
            // PART 5B: REMAINING STRING COLUMN MAPPING
            // Configures the remaining string columns in the entity tables.
            // ==========================================

            // Consultation
            modelBuilder.Entity<Consultation>().Property(e => e.Status).HasMaxLength(20).HasColumnType("nvarchar(20)");

            // Department
            modelBuilder.Entity<Department>().Property(e => e.DepartmentCode).HasMaxLength(20).HasColumnType("nvarchar(20)");
            modelBuilder.Entity<Department>().Property(e => e.DepartmentName).HasMaxLength(150).HasColumnType("nvarchar(150)");
            modelBuilder.Entity<Department>().Property(e => e.Description).HasMaxLength(500).HasColumnType("nvarchar(500)");

            // Doctor
            modelBuilder.Entity<Doctor>().Property(e => e.DoctorCode).HasMaxLength(20).HasColumnType("nvarchar(20)");
            modelBuilder.Entity<Doctor>().Property(e => e.UserId).HasMaxLength(450).HasColumnType("nvarchar(450)");
            modelBuilder.Entity<Doctor>().Property(e => e.FullName).HasMaxLength(150).HasColumnType("nvarchar(150)");
            modelBuilder.Entity<Doctor>().Property(e => e.RegistrationNumber).HasMaxLength(50).HasColumnType("nvarchar(50)");
            modelBuilder.Entity<Doctor>().Property(e => e.Gender).HasMaxLength(20).HasColumnType("nvarchar(20)");
            modelBuilder.Entity<Doctor>().Property(e => e.Phone).HasMaxLength(20).HasColumnType("nvarchar(20)");
            modelBuilder.Entity<Doctor>().Property(e => e.Email).HasMaxLength(150).HasColumnType("nvarchar(150)");
            modelBuilder.Entity<Doctor>().Property(e => e.Qualification).HasMaxLength(300).HasColumnType("nvarchar(300)");
            modelBuilder.Entity<Doctor>().Property(e => e.Bio).HasMaxLength(1000).HasColumnType("nvarchar(1000)");
            modelBuilder.Entity<Doctor>().Property(e => e.ProfileImage).HasMaxLength(500).HasColumnType("nvarchar(500)");

            // Doctor Branch Department
            modelBuilder.Entity<DoctorBranchDepartment>().Property(e => e.AssignedByUserId).HasMaxLength(450).HasColumnType("nvarchar(450)");

            // Feedback
            modelBuilder.Entity<Feedback>().Property(e => e.Category).HasMaxLength(100).HasColumnType("nvarchar(100)");
            modelBuilder.Entity<Feedback>().Property(e => e.Comment).HasMaxLength(1000).HasColumnType("nvarchar(1000)");

            // Insurance Claim
            modelBuilder.Entity<InsuranceClaim>().Property(e => e.ClaimNo).HasMaxLength(40).HasColumnType("nvarchar(40)");
            modelBuilder.Entity<InsuranceClaim>().Property(e => e.Status).HasMaxLength(25).HasColumnType("nvarchar(25)");
            modelBuilder.Entity<InsuranceClaim>().Property(e => e.Notes).HasMaxLength(1000).HasColumnType("nvarchar(1000)");

            // Insurance Policy
            modelBuilder.Entity<InsurancePolicy>().Property(e => e.ProviderName).HasMaxLength(150).HasColumnType("nvarchar(150)");
            modelBuilder.Entity<InsurancePolicy>().Property(e => e.PolicyNumber).HasMaxLength(100).HasColumnType("nvarchar(100)");
            modelBuilder.Entity<InsurancePolicy>().Property(e => e.CoverageDetails).HasMaxLength(1000).HasColumnType("nvarchar(1000)");
            modelBuilder.Entity<InsurancePolicy>().Property(e => e.Status).HasMaxLength(20).HasColumnType("nvarchar(20)");

            // Invoice
            modelBuilder.Entity<Invoice>().Property(e => e.InvoiceNo).HasMaxLength(40).HasColumnType("nvarchar(40)");
            modelBuilder.Entity<Invoice>().Property(e => e.Status).HasMaxLength(20).HasColumnType("nvarchar(20)");

            // Invoice Item
            modelBuilder.Entity<InvoiceItem>().Property(e => e.ItemType).HasMaxLength(50).HasColumnType("nvarchar(50)");
            modelBuilder.Entity<InvoiceItem>().Property(e => e.Description).HasMaxLength(500).HasColumnType("nvarchar(500)");

            // Notification
            modelBuilder.Entity<Notification>().Property(e => e.UserId).HasMaxLength(450).HasColumnType("nvarchar(450)");
            modelBuilder.Entity<Notification>().Property(e => e.NotificationType).HasMaxLength(50).HasColumnType("nvarchar(50)");
            modelBuilder.Entity<Notification>().Property(e => e.Channel).HasMaxLength(20).HasColumnType("nvarchar(20)");
            modelBuilder.Entity<Notification>().Property(e => e.Recipient).HasMaxLength(250).HasColumnType("nvarchar(250)");
            modelBuilder.Entity<Notification>().Property(e => e.Subject).HasMaxLength(250).HasColumnType("nvarchar(250)");
            modelBuilder.Entity<Notification>().Property(e => e.Payload).HasColumnType("nvarchar(max)");
            modelBuilder.Entity<Notification>().Property(e => e.Status).HasMaxLength(20).HasColumnType("nvarchar(20)");

            // Notification Delivery
            modelBuilder.Entity<NotificationDelivery>().Property(e => e.ProviderName).HasMaxLength(100).HasColumnType("nvarchar(100)");
            modelBuilder.Entity<NotificationDelivery>().Property(e => e.ProviderResponse).HasMaxLength(2000).HasColumnType("nvarchar(2000)");
            modelBuilder.Entity<NotificationDelivery>().Property(e => e.Status).HasMaxLength(20).HasColumnType("nvarchar(20)");

            // Notification Template
            modelBuilder.Entity<NotificationTemplate>().Property(e => e.TemplateCode).HasMaxLength(50).HasColumnType("nvarchar(50)");
            modelBuilder.Entity<NotificationTemplate>().Property(e => e.Channel).HasMaxLength(20).HasColumnType("nvarchar(20)");
            modelBuilder.Entity<NotificationTemplate>().Property(e => e.Subject).HasMaxLength(250).HasColumnType("nvarchar(250)");
            modelBuilder.Entity<NotificationTemplate>().Property(e => e.Body).HasColumnType("nvarchar(max)");

            // Patient
            modelBuilder.Entity<Patient>().Property(e => e.PatientNo).HasMaxLength(30).HasColumnType("nvarchar(30)");
            modelBuilder.Entity<Patient>().Property(e => e.UserId).HasMaxLength(450).HasColumnType("nvarchar(450)");
            modelBuilder.Entity<Patient>().Property(e => e.FullName).HasMaxLength(150).HasColumnType("nvarchar(150)");
            modelBuilder.Entity<Patient>().Property(e => e.Gender).HasMaxLength(20).HasColumnType("nvarchar(20)");
            modelBuilder.Entity<Patient>().Property(e => e.Phone).HasMaxLength(20).HasColumnType("nvarchar(20)");
            modelBuilder.Entity<Patient>().Property(e => e.Email).HasMaxLength(150).HasColumnType("nvarchar(150)");
            modelBuilder.Entity<Patient>().Property(e => e.BloodGroup).HasMaxLength(5).HasColumnType("nvarchar(5)");
            modelBuilder.Entity<Patient>().Property(e => e.Address).HasMaxLength(500).HasColumnType("nvarchar(500)");
            modelBuilder.Entity<Patient>().Property(e => e.City).HasMaxLength(100).HasColumnType("nvarchar(100)");
            modelBuilder.Entity<Patient>().Property(e => e.GuardianName).HasMaxLength(150).HasColumnType("nvarchar(150)");
            modelBuilder.Entity<Patient>().Property(e => e.GuardianPhone).HasMaxLength(20).HasColumnType("nvarchar(20)");
            modelBuilder.Entity<Patient>().Property(e => e.EmergencyContact).HasMaxLength(20).HasColumnType("nvarchar(20)");

            // Payment
            modelBuilder.Entity<Payment>().Property(e => e.Currency).HasColumnType("char(3)");
            modelBuilder.Entity<Payment>().Property(e => e.PaymentMethod).HasMaxLength(30).HasColumnType("nvarchar(30)");
            modelBuilder.Entity<Payment>().Property(e => e.GatewayName).HasMaxLength(100).HasColumnType("nvarchar(100)");
            modelBuilder.Entity<Payment>().Property(e => e.GatewayTxnId).HasMaxLength(150).HasColumnType("nvarchar(150)");
            modelBuilder.Entity<Payment>().Property(e => e.IdempotencyKey).HasMaxLength(150).HasColumnType("nvarchar(150)");
            modelBuilder.Entity<Payment>().Property(e => e.Status).HasMaxLength(20).HasColumnType("nvarchar(20)");

            // Permission
            modelBuilder.Entity<Permission>().Property(e => e.PermissionName).HasMaxLength(100).HasColumnType("nvarchar(100)");
            modelBuilder.Entity<Permission>().Property(e => e.ModuleName).HasMaxLength(100).HasColumnType("nvarchar(100)");
            modelBuilder.Entity<Permission>().Property(e => e.Description).HasMaxLength(300).HasColumnType("nvarchar(300)");

            // Prescription
            modelBuilder.Entity<Prescription>().Property(e => e.PrescriptionNo).HasMaxLength(40).HasColumnType("nvarchar(40)");
            modelBuilder.Entity<Prescription>().Property(e => e.Status).HasMaxLength(20).HasColumnType("nvarchar(20)");
            modelBuilder.Entity<Prescription>().Property(e => e.Notes).HasMaxLength(1000).HasColumnType("nvarchar(1000)");

            // Prescription Item
            modelBuilder.Entity<PrescriptionItem>().Property(e => e.MedicineName).HasMaxLength(200).HasColumnType("nvarchar(200)");
            modelBuilder.Entity<PrescriptionItem>().Property(e => e.Strength).HasMaxLength(100).HasColumnType("nvarchar(100)");
            modelBuilder.Entity<PrescriptionItem>().Property(e => e.Dose).HasMaxLength(100).HasColumnType("nvarchar(100)");
            modelBuilder.Entity<PrescriptionItem>().Property(e => e.Frequency).HasMaxLength(100).HasColumnType("nvarchar(100)");
            modelBuilder.Entity<PrescriptionItem>().Property(e => e.Instructions).HasMaxLength(500).HasColumnType("nvarchar(500)");

            // Queue Token
            modelBuilder.Entity<QueueToken>().Property(e => e.Priority).HasMaxLength(20).HasColumnType("nvarchar(20)");
            modelBuilder.Entity<QueueToken>().Property(e => e.Status).HasMaxLength(20).HasColumnType("nvarchar(20)");

            // Referral
            modelBuilder.Entity<Referral>().Property(e => e.ReferralNo).HasMaxLength(40).HasColumnType("nvarchar(40)");
            modelBuilder.Entity<Referral>().Property(e => e.Reason).HasMaxLength(1000).HasColumnType("nvarchar(1000)");
            modelBuilder.Entity<Referral>().Property(e => e.ClinicalSummary).HasColumnType("nvarchar(max)");
            modelBuilder.Entity<Referral>().Property(e => e.Status).HasMaxLength(20).HasColumnType("nvarchar(20)");

            // Role
            modelBuilder.Entity<Role>().Property(e => e.Id).HasMaxLength(450).HasColumnType("nvarchar(450)");
            modelBuilder.Entity<Role>().Property(e => e.Name).HasMaxLength(256).HasColumnType("nvarchar(256)");
            modelBuilder.Entity<Role>().Property(e => e.NormalizedName).HasMaxLength(256).HasColumnType("nvarchar(256)");
            modelBuilder.Entity<Role>().Property(e => e.ConcurrencyStamp).HasColumnType("nvarchar(max)");

            // Role Claim
            modelBuilder.Entity<RoleClaim>().Property(e => e.RoleId).HasMaxLength(450).HasColumnType("nvarchar(450)");
            modelBuilder.Entity<RoleClaim>().Property(e => e.ClaimType).HasColumnType("nvarchar(max)");
            modelBuilder.Entity<RoleClaim>().Property(e => e.ClaimValue).HasColumnType("nvarchar(max)");

            // Role Permission
            modelBuilder.Entity<RolePermission>().Property(e => e.RoleId).HasMaxLength(450).HasColumnType("nvarchar(450)");

            // Schedule Exception
            modelBuilder.Entity<ScheduleException>().Property(e => e.ExceptionType).HasMaxLength(20).HasColumnType("nvarchar(20)");
            modelBuilder.Entity<ScheduleException>().Property(e => e.Reason).HasMaxLength(500).HasColumnType("nvarchar(500)");
            modelBuilder.Entity<ScheduleException>().Property(e => e.Status).HasMaxLength(20).HasColumnType("nvarchar(20)");
            modelBuilder.Entity<ScheduleException>().Property(e => e.ApprovedByUserId).HasMaxLength(450).HasColumnType("nvarchar(450)");

            // Specialty
            modelBuilder.Entity<Specialty>().Property(e => e.SpecialtyCode).HasMaxLength(30).HasColumnType("nvarchar(30)");
            modelBuilder.Entity<Specialty>().Property(e => e.SpecialtyName).HasMaxLength(150).HasColumnType("nvarchar(150)");
            modelBuilder.Entity<Specialty>().Property(e => e.Description).HasMaxLength(500).HasColumnType("nvarchar(500)");

            // System Setting
            modelBuilder.Entity<SystemSetting>().Property(e => e.SettingKey).HasMaxLength(150).HasColumnType("nvarchar(150)");
            modelBuilder.Entity<SystemSetting>().Property(e => e.SettingValue).HasColumnType("nvarchar(max)");
            modelBuilder.Entity<SystemSetting>().Property(e => e.DataType).HasMaxLength(30).HasColumnType("nvarchar(30)");
            modelBuilder.Entity<SystemSetting>().Property(e => e.Category).HasMaxLength(100).HasColumnType("nvarchar(100)");
            modelBuilder.Entity<SystemSetting>().Property(e => e.Description).HasMaxLength(500).HasColumnType("nvarchar(500)");
            modelBuilder.Entity<SystemSetting>().Property(e => e.UpdatedByUserId).HasMaxLength(450).HasColumnType("nvarchar(450)");

            // User Branch
            modelBuilder.Entity<UserBranch>().Property(e => e.UserId).HasMaxLength(450).HasColumnType("nvarchar(450)");
            modelBuilder.Entity<UserBranch>().Property(e => e.AssignedByUserId).HasMaxLength(450).HasColumnType("nvarchar(450)");

            // User Claim
            modelBuilder.Entity<UserClaim>().Property(e => e.UserId).HasMaxLength(450).HasColumnType("nvarchar(450)");
            modelBuilder.Entity<UserClaim>().Property(e => e.ClaimType).HasColumnType("nvarchar(max)");
            modelBuilder.Entity<UserClaim>().Property(e => e.ClaimValue).HasColumnType("nvarchar(max)");

            // User Login
            modelBuilder.Entity<UserLogin>().Property(e => e.LoginProvider).HasMaxLength(128).HasColumnType("nvarchar(128)");
            modelBuilder.Entity<UserLogin>().Property(e => e.ProviderKey).HasMaxLength(128).HasColumnType("nvarchar(128)");
            modelBuilder.Entity<UserLogin>().Property(e => e.ProviderDisplayName).HasColumnType("nvarchar(max)");
            modelBuilder.Entity<UserLogin>().Property(e => e.UserId).HasMaxLength(450).HasColumnType("nvarchar(450)");

            // User Role
            modelBuilder.Entity<UserRole>().Property(e => e.UserId).HasMaxLength(450).HasColumnType("nvarchar(450)");
            modelBuilder.Entity<UserRole>().Property(e => e.RoleId).HasMaxLength(450).HasColumnType("nvarchar(450)");

            // User Token
            modelBuilder.Entity<UserToken>().Property(e => e.UserId).HasMaxLength(450).HasColumnType("nvarchar(450)");
            modelBuilder.Entity<UserToken>().Property(e => e.LoginProvider).HasMaxLength(128).HasColumnType("nvarchar(128)");
            modelBuilder.Entity<UserToken>().Property(e => e.Name).HasMaxLength(128).HasColumnType("nvarchar(128)");
            modelBuilder.Entity<UserToken>().Property(e => e.Value).HasColumnType("nvarchar(max)");

            // Vital Sign
            modelBuilder.Entity<VitalSign>().Property(e => e.BloodPressure).HasMaxLength(20).HasColumnType("nvarchar(20)");
            modelBuilder.Entity<VitalSign>().Property(e => e.RecordedByUserId).HasMaxLength(450).HasColumnType("nvarchar(450)");

            // Webhook Event
            modelBuilder.Entity<WebhookEvent>().Property(e => e.ProviderName).HasMaxLength(100).HasColumnType("nvarchar(100)");
            modelBuilder.Entity<WebhookEvent>().Property(e => e.EventId).HasMaxLength(200).HasColumnType("nvarchar(200)");
            modelBuilder.Entity<WebhookEvent>().Property(e => e.EventType).HasMaxLength(100).HasColumnType("nvarchar(100)");
            modelBuilder.Entity<WebhookEvent>().Property(e => e.Payload).HasColumnType("nvarchar(max)");
            modelBuilder.Entity<WebhookEvent>().Property(e => e.ProcessingStatus).HasMaxLength(20).HasColumnType("nvarchar(20)");





            // ==========================================
            // PART 6: DECIMAL PRECISION MAPPING
            // Defines precision and scale for decimal values such as fees, amounts, and measurements.
            // ==========================================

            // Appointment
            modelBuilder.Entity<Appointment>()
                .Property(e => e.ConsultationFee).HasPrecision(18, 2);

            // BranchService
            modelBuilder.Entity<BranchService>()
                .Property(e => e.BasePrice).HasPrecision(18, 2);

            // Doctor
            modelBuilder.Entity<Doctor>()
                .Property(e => e.ConsultationFee).HasPrecision(10, 2);

            // InsuranceClaim
            modelBuilder.Entity<InsuranceClaim>()
                .Property(e => e.ClaimedAmount).HasPrecision(18, 2);
            modelBuilder.Entity<InsuranceClaim>()
                .Property(e => e.ApprovedAmount).HasPrecision(18, 2);

            // InsurancePolicy
            modelBuilder.Entity<InsurancePolicy>()
                .Property(e => e.CoverageLimit).HasPrecision(18, 2);

            // Invoice
            modelBuilder.Entity<Invoice>()
                .Property(e => e.Subtotal).HasPrecision(18, 2);
            modelBuilder.Entity<Invoice>()
                .Property(e => e.DiscountAmount).HasPrecision(18, 2);
            modelBuilder.Entity<Invoice>()
                .Property(e => e.TaxAmount).HasPrecision(18, 2);
            modelBuilder.Entity<Invoice>()
                .Property(e => e.TotalAmount).HasPrecision(18, 2);

            // InvoiceItem
            modelBuilder.Entity<InvoiceItem>()
                .Property(e => e.Quantity).HasPrecision(10, 2);
            modelBuilder.Entity<InvoiceItem>()
                .Property(e => e.UnitPrice).HasPrecision(18, 2);
            modelBuilder.Entity<InvoiceItem>()
                .Property(e => e.DiscountAmount).HasPrecision(18, 2);
            modelBuilder.Entity<InvoiceItem>()
                .Property(e => e.TaxAmount).HasPrecision(18, 2);
            modelBuilder.Entity<InvoiceItem>()
                .Property(e => e.LineTotal).HasPrecision(18, 2);

            // Payment
            modelBuilder.Entity<Payment>()
                .Property(e => e.Amount).HasPrecision(18, 2);

            // PrescriptionItem
            modelBuilder.Entity<PrescriptionItem>()
                .Property(e => e.Quantity).HasPrecision(10, 2);
            modelBuilder.Entity<PrescriptionItem>()
                .Property(e => e.DispensedQuantity).HasPrecision(10, 2);

            // Refund
            modelBuilder.Entity<Refund>()
                .Property(e => e.RefundAmount).HasPrecision(18, 2);

            // VitalSign
            modelBuilder.Entity<VitalSign>()
                .Property(e => e.Pulse).HasPrecision(6, 2);
            modelBuilder.Entity<VitalSign>()
                .Property(e => e.Temperature).HasPrecision(5, 2);
            modelBuilder.Entity<VitalSign>()
                .Property(e => e.SpO2).HasPrecision(5, 2);
            modelBuilder.Entity<VitalSign>()
                .Property(e => e.Weight).HasPrecision(6, 2);
            modelBuilder.Entity<VitalSign>()
                .Property(e => e.Height).HasPrecision(6, 2);




            // ==========================================
            // PART 7: DATE AND TIME COLUMN MAPPING
            // Configures date and time column types used by the application.
            // ==========================================

            // AppointmentWaitlist
            modelBuilder.Entity<AppointmentWaitlist>().Property(e => e.PreferredDateFrom).HasColumnType("date");
            modelBuilder.Entity<AppointmentWaitlist>().Property(e => e.PreferredDateTo).HasColumnType("date");

            // BranchHoliday
            modelBuilder.Entity<BranchHoliday>().Property(e => e.HolidayDate).HasColumnType("date");

            // Consultation
            modelBuilder.Entity<Consultation>().Property(e => e.FollowUpDate).HasColumnType("date");

            // Doctor
            modelBuilder.Entity<Doctor>().Property(e => e.DateOfBirth).HasColumnType("date");

            // DoctorBranchDepartment
            modelBuilder.Entity<DoctorBranchDepartment>().Property(e => e.StartDate).HasColumnType("date");
            modelBuilder.Entity<DoctorBranchDepartment>().Property(e => e.EndDate).HasColumnType("date");

            // DoctorSchedule
            modelBuilder.Entity<DoctorSchedule>().Property(e => e.EffectiveFrom).HasColumnType("date");
            modelBuilder.Entity<DoctorSchedule>().Property(e => e.EffectiveTo).HasColumnType("date");

            // InsurancePolicy
            modelBuilder.Entity<InsurancePolicy>().Property(e => e.ValidFrom).HasColumnType("date");
            modelBuilder.Entity<InsurancePolicy>().Property(e => e.ValidTo).HasColumnType("date");

            // Invoice
            modelBuilder.Entity<Invoice>().Property(e => e.DueDate).HasColumnType("date");

            // Patient
            modelBuilder.Entity<Patient>().Property(e => e.DateOfBirth).HasColumnType("date");

            // Prescription
            modelBuilder.Entity<Prescription>().Property(e => e.ValidUntil).HasColumnType("date");

            // QueueToken
            modelBuilder.Entity<QueueToken>().Property(e => e.TokenDate).HasColumnType("date");

            // ScheduleException
            modelBuilder.Entity<ScheduleException>().Property(e => e.StartDate).HasColumnType("date");
            modelBuilder.Entity<ScheduleException>().Property(e => e.EndDate).HasColumnType("date");

            // ScheduleSlot
            modelBuilder.Entity<ScheduleSlot>().Property(e => e.SlotDate).HasColumnType("date");

            // Time columns
            modelBuilder.Entity<BranchWorkingHour>().Property(e => e.OpeningTime).HasColumnType("time(7)");
            modelBuilder.Entity<BranchWorkingHour>().Property(e => e.ClosingTime).HasColumnType("time(7)");

            modelBuilder.Entity<DoctorSchedule>().Property(e => e.StartTime).HasColumnType("time(7)");
            modelBuilder.Entity<DoctorSchedule>().Property(e => e.EndTime).HasColumnType("time(7)");

            modelBuilder.Entity<ScheduleException>().Property(e => e.StartTime).HasColumnType("time(7)");
            modelBuilder.Entity<ScheduleException>().Property(e => e.EndTime).HasColumnType("time(7)");

            modelBuilder.Entity<ScheduleSlot>().Property(e => e.StartTime).HasColumnType("time(7)");
            modelBuilder.Entity<ScheduleSlot>().Property(e => e.EndTime).HasColumnType("time(7)");

            // ApplicationUser
            modelBuilder.Entity<ApplicationUser>().Property(e => e.LockoutEnd).HasColumnType("datetimeoffset(7)");







        }

    }
}
