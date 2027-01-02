
using Microsoft.Extensions.DependencyInjection;

using MediCare.Facade.Interface;
using MediCare.Facade.Implementation;

using MediCare.DataAccess.Interface;
using MediCare.DataAccess.Implementation;

namespace MediCare.Facade;

public static class DependencyInjection
{
    public static IServiceCollection AddFacade(
        this IServiceCollection services)
    {
        // Repository Registration
        // Task 19: User Management + role dashboards
        services.AddScoped<IUserManagementRepository, UserManagementRepository>();
        services.AddScoped<IRoleDashboardRepository, RoleDashboardRepository>();
        services.AddScoped<IBranchAccessRepository, BranchAccessRepository>();      // Task 22: branch-wise access (FR-03)
        services.AddScoped<IAIInteractionLogRepository, AIInteractionLogRepository>();
        services.AddScoped<IApplicationUserRepository, ApplicationUserRepository>();
        services.AddScoped<IAppointmentRepository, AppointmentRepository>();
        services.AddScoped<IAppointmentStatusHistoryRepository, AppointmentStatusHistoryRepository>();
        services.AddScoped<IAppointmentWaitlistRepository, AppointmentWaitlistRepository>();
        services.AddScoped<IAuditLogRepository, AuditLogRepository>();
        services.AddScoped<IBranchRepository, BranchRepository>();
        services.AddScoped<IBranchDepartmentRepository, BranchDepartmentRepository>();
        services.AddScoped<IBranchHolidayRepository, BranchHolidayRepository>();
        services.AddScoped<IBranchServiceRepository, BranchServiceRepository>();
        services.AddScoped<IBranchWorkingHourRepository, BranchWorkingHourRepository>();
        services.AddScoped<IClinicalNoteRepository, ClinicalNoteRepository>();
        services.AddScoped<IConsultationRepository, ConsultationRepository>();
        services.AddScoped<IDepartmentRepository, DepartmentRepository>();
        services.AddScoped<IDepartmentSpecialtyRepository, DepartmentSpecialtyRepository>();
        services.AddScoped<IDoctorRepository, DoctorRepository>();
        services.AddScoped<IDoctorBranchDepartmentRepository, DoctorBranchDepartmentRepository>();
        services.AddScoped<IDoctorScheduleRepository, DoctorScheduleRepository>();
        services.AddScoped<IDoctorSpecialtyRepository, DoctorSpecialtyRepository>();
        services.AddScoped<IDoctorDirectoryRepository, DoctorDirectoryRepository>();
        services.AddScoped<IFeedbackRepository, FeedbackRepository>();
        services.AddScoped<IInsuranceClaimRepository, InsuranceClaimRepository>();
        services.AddScoped<IInsurancePolicyRepository, InsurancePolicyRepository>();
        services.AddScoped<IInvoiceRepository, InvoiceRepository>();
        services.AddScoped<IInvoiceItemRepository, InvoiceItemRepository>();
        services.AddScoped<INotificationRepository, NotificationRepository>();
        services.AddScoped<INotificationDeliveryRepository, NotificationDeliveryRepository>();
        services.AddScoped<INotificationTemplateRepository, NotificationTemplateRepository>();
        services.AddScoped<INotificationEventRepository, NotificationEventRepository>();   // Task 12
        services.AddScoped<IReportRepository, ReportRepository>();                         // Task 13
        services.AddScoped<IPatientRepository, PatientRepository>();
        services.AddScoped<IPatientManagementRepository, PatientManagementRepository>();   // Task 23: Patient Management
        services.AddScoped<IPaymentRepository, PaymentRepository>();
        services.AddScoped<IPermissionRepository, PermissionRepository>();
        services.AddScoped<IPrescriptionRepository, PrescriptionRepository>();
        services.AddScoped<IPrescriptionItemRepository, PrescriptionItemRepository>();
        services.AddScoped<IQueueTokenRepository, QueueTokenRepository>();
        services.AddScoped<IReferralRepository, ReferralRepository>();
        services.AddScoped<IRefundRepository, RefundRepository>();
        services.AddScoped<IRoleRepository, RoleRepository>();
        services.AddScoped<IRoleClaimRepository, RoleClaimRepository>();
        services.AddScoped<IRolePermissionRepository, RolePermissionRepository>();
        services.AddScoped<IScheduleExceptionRepository, ScheduleExceptionRepository>();
        services.AddScoped<IScheduleSlotRepository, ScheduleSlotRepository>();
        services.AddScoped<ISpecialtyRepository, SpecialtyRepository>();
        services.AddScoped<ISystemSettingRepository, SystemSettingRepository>();
        services.AddScoped<IUserBranchRepository, UserBranchRepository>();
        services.AddScoped<IUserClaimRepository, UserClaimRepository>();
        services.AddScoped<IUserLoginRepository, UserLoginRepository>();
        services.AddScoped<IUserRoleRepository, UserRoleRepository>();
        services.AddScoped<IUserTokenRepository, UserTokenRepository>();
        services.AddScoped<IVitalSignRepository, VitalSignRepository>();
        services.AddScoped<IWebhookEventRepository, WebhookEventRepository>();

        // Facade Registration
        // Task 19: User Management + role dashboards
        services.AddScoped<IUserManagementFacade, UserManagementFacade>();
        services.AddScoped<IRoleDashboardFacade, RoleDashboardFacade>();
        services.AddScoped<IAIInteractionLogFacade, AIInteractionLogFacade>();
        services.AddScoped<IApplicationUserFacade, ApplicationUserFacade>();
        services.AddScoped<IAppointmentFacade, AppointmentFacade>();
        services.AddScoped<IAppointmentStatusHistoryFacade, AppointmentStatusHistoryFacade>();
        services.AddScoped<IAppointmentWaitlistFacade, AppointmentWaitlistFacade>();
        services.AddScoped<ISlotSuggestionFacade, SlotSuggestionFacade>();   // Task 26
        services.AddScoped<IAuditLogFacade, AuditLogFacade>();
        services.AddScoped<IBranchDepartmentFacade, BranchDepartmentFacade>();
        services.AddScoped<IBranchFacade, BranchFacade>();
        services.AddScoped<IBranchHolidayFacade, BranchHolidayFacade>();
        services.AddScoped<IBranchServiceFacade, BranchServiceFacade>();
        services.AddScoped<IBranchWorkingHourFacade, BranchWorkingHourFacade>();
        services.AddScoped<IClinicalNoteFacade, ClinicalNoteFacade>();
        services.AddScoped<IConsultationFacade, ConsultationFacade>();
        services.AddScoped<IDepartmentFacade, DepartmentFacade>();
        services.AddScoped<IDepartmentSpecialtyFacade, DepartmentSpecialtyFacade>();
        services.AddScoped<IDoctorBranchDepartmentFacade, DoctorBranchDepartmentFacade>();
        services.AddScoped<IDoctorFacade, DoctorFacade>();
        services.AddScoped<IDoctorScheduleFacade, DoctorScheduleFacade>();
        services.AddScoped<IDoctorSpecialtyFacade, DoctorSpecialtyFacade>();
        services.AddScoped<IDoctorDirectoryFacade, DoctorDirectoryFacade>();
        services.AddScoped<IFeedbackFacade, FeedbackFacade>();
        services.AddScoped<IInsuranceClaimFacade, InsuranceClaimFacade>();
        services.AddScoped<IInsurancePolicyFacade, InsurancePolicyFacade>();
        services.AddScoped<IInvoiceFacade, InvoiceFacade>();
        services.AddScoped<IInvoiceItemFacade, InvoiceItemFacade>();
        services.AddScoped<INotificationDeliveryFacade, NotificationDeliveryFacade>();
        services.AddScoped<INotificationFacade, NotificationFacade>();
        services.AddScoped<INotificationTemplateFacade, NotificationTemplateFacade>();
        services.AddScoped<IPatientFacade, PatientFacade>();
        services.AddScoped<IPatientManagementFacade, PatientManagementFacade>();           // Task 23: Patient Management
        services.AddScoped<IReportFacade, ReportFacade>();                                 // Task 13
        services.AddScoped<IPaymentFacade, PaymentFacade>();
        services.AddScoped<IPermissionFacade, PermissionFacade>();
        services.AddScoped<IPrescriptionFacade, PrescriptionFacade>();
        services.AddScoped<IPrescriptionItemFacade, PrescriptionItemFacade>();
        services.AddScoped<IQueueTokenFacade, QueueTokenFacade>();
        services.AddScoped<IReferralFacade, ReferralFacade>();
        services.AddScoped<IRefundFacade, RefundFacade>();
        services.AddScoped<IRoleClaimFacade, RoleClaimFacade>();
        services.AddScoped<IRoleFacade, RoleFacade>();
        services.AddScoped<IRolePermissionFacade, RolePermissionFacade>();
        services.AddScoped<IScheduleExceptionFacade, ScheduleExceptionFacade>();
        services.AddScoped<IScheduleSlotFacade, ScheduleSlotFacade>();
        services.AddScoped<ISpecialtyFacade, SpecialtyFacade>();
        services.AddScoped<ISystemSettingFacade, SystemSettingFacade>();          // Task 15: System Configuration
        services.AddSingleton<SystemSettingCache>();                                // Task 15: one settings cache for the app
        services.AddScoped<IAiAssistantFacade, AiAssistantFacade>();              // Task 16: MediCare AI Assistant
        // The AI provider (rule-based / Claude) is registered by AddAiAssistant() in MediCare.Web.UI (it needs configuration).
        services.AddScoped<IUserBranchFacade, UserBranchFacade>();
        services.AddScoped<IBranchAccessFacade, BranchAccessFacade>();              // Task 22: branch-wise access (FR-03)
        services.AddScoped<IUserClaimFacade, UserClaimFacade>();
        services.AddScoped<IUserLoginFacade, UserLoginFacade>();
        services.AddScoped<IUserRoleFacade, UserRoleFacade>();
        services.AddScoped<IUserTokenFacade, UserTokenFacade>();
        services.AddScoped<IVitalSignFacade, VitalSignFacade>();
        services.AddScoped<IWebhookEventFacade, WebhookEventFacade>();

        return services;
    }
}
