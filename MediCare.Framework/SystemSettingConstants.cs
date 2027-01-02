using System.Globalization;

namespace MediCare.Framework
{
    /// <summary>
    /// SystemSetting.DataType values (max 30 characters).
    /// </summary>
    public static class SettingDataType
    {
        public const string Int = "Int";
        public const string Decimal = "Decimal";
        public const string Bool = "Bool";
        public const string String = "String";

        public static readonly string[] All = { Int, Decimal, Bool, String };
    }

    /// <summary>
    /// SystemSetting.Category values (screen groups).
    /// </summary>
    public static class SettingCategory
    {
        public const string Appointments = "Appointments";
        public const string Billing = "Billing";
        public const string Payments = "Payments";
        public const string Notifications = "Notifications";
        public const string Queue = "Queue";
        public const string AiAssistant = "AI Assistant";   // Task 16
        public const string Referrals = "Referrals";         // Task 17
        public const string Insurance = "Insurance";         // Task 18
        public const string Other = "Other";

        // Order on the screen.
        public static readonly string[] All = { Appointments, Billing, Payments, Notifications, Queue, AiAssistant, Referrals, Insurance, Other };

        public static string Icon(string category) => category switch
        {
            Appointments => "bi-calendar-check",
            Billing => "bi-receipt",
            Payments => "bi-credit-card",
            Notifications => "bi-bell",
            Queue => "bi-people",
            AiAssistant => "bi-robot",
            Referrals => "bi-send",
            Insurance => "bi-shield-check",
            _ => "bi-gear"
        };
    }

    /// <summary>
    /// Setting keys (SystemSetting.SettingKey) that the application reads.
    /// When a key has no row (or the row is inactive) the default in SettingCatalog is used,
    /// so the app works the same as before until an admin changes a value.
    /// </summary>
    public static class SettingKeys
    {
        // Appointments (Task 5)
        public const string AppointmentHoldMinutes = "Appointment.HoldMinutes";
        public const string AppointmentMaxBookingDaysAhead = "Appointment.MaxBookingDaysAhead";
        public const string AppointmentPatientCancelHours = "Appointment.PatientCancelHours";
        public const string AppointmentOnlineBookingEnabled = "Appointment.OnlineBookingEnabled";

        // Waitlist and alternative slots (Task 26)
        public const string WaitlistEnabled = "Appointment.WaitlistEnabled";
        public const string WaitlistResponseMinutes = "Appointment.WaitlistResponseMinutes";
        public const string BusyDoctorPercent = "Appointment.BusyDoctorPercent";

        // No-show, reschedule limit, follow-up fee (Task 27)
        public const string NoShowGraceMinutes = "Appointment.NoShowGraceMinutes";
        public const string NoShowWarnCount = "Appointment.NoShowWarnCount";
        public const string MaxPatientReschedules = "Appointment.MaxPatientReschedules";
        public const string FollowUpFeeDays = "Appointment.FollowUpFeeDays";
        public const string FollowUpDiscountPercent = "Appointment.FollowUpDiscountPercent";

        // Billing (Task 10). These keys were already read by the invoice module.
        public const string BillingTaxPercent = BillingRules.TaxPercentKey;
        public const string BillingDiscountLimitReceptionist = BillingRules.DiscountLimitKeyPrefix + AppRoles.Receptionist;
        public const string BillingDiscountLimitBranchManager = BillingRules.DiscountLimitKeyPrefix + AppRoles.BranchManager;

        // Payments (Task 11)
        public const string PaymentCheckoutExpiryMinutes = "Payment.CheckoutExpiryMinutes";

        // Notifications (Task 12)
        public const string NotificationEnabled = "Notification.Enabled";
        public const string NotificationReminderHoursBefore = "Notification.ReminderHoursBefore";

        // Queue (Task 7)
        public const string QueueDisplayRefreshSeconds = "Queue.DisplayRefreshSeconds";
        public const string QueueScreenRefreshSeconds = "Queue.ScreenRefreshSeconds";
        public const string QueueDisplayNextCount = "Queue.DisplayNextCount";

        // MediCare AI Assistant (Task 16)
        public const string AiEnabled = "Ai.Enabled";
        public const string AiPatientEnabled = "Ai.PatientEnabled";
        public const string AiDoctorEnabled = "Ai.DoctorEnabled";
        public const string AiAdminEnabled = "Ai.AdminEnabled";
        public const string AiUseExternalProvider = "Ai.UseExternalProvider";
        public const string AiDailyLimitPerUser = "Ai.DailyLimitPerUser";

        // Chat box on every page (Task 28)
        public const string AiChatBoxEnabled = "Ai.ChatBoxEnabled";
        public const string AiChatBoxOnlinePerDay = "Ai.ChatBoxOnlinePerDay";

        // Referral (Task 17)
        public const string ReferralAccessDays = "Referral.AccessDays";
        public const string ReferralNotifyPatient = "Referral.NotifyPatient";

        // Insurance & Claims (Task 18)
        public const string InsuranceDefaultCoveragePercent = "Insurance.DefaultCoveragePercent";
        public const string InsuranceClaimWindowDays = "Insurance.ClaimWindowDays";
        public const string InsuranceNotifyPatient = "Insurance.NotifyPatient";
    }

    /// <summary>
    /// One known setting: its type, default, allowed range and help text.
    /// </summary>
    public sealed class SettingDefinition
    {
        public string Key { get; init; } = string.Empty;
        public string Category { get; init; } = SettingCategory.Other;
        public string DataType { get; init; } = SettingDataType.String;
        public string Label { get; init; } = string.Empty;
        public string Description { get; init; } = string.Empty;
        public string DefaultValue { get; init; } = string.Empty;
        public decimal? Min { get; init; }
        public decimal? Max { get; init; }
        public string? Unit { get; init; }
        public int MaxLength { get; init; } = SettingRules.MaxValueLength;
    }

    /// <summary>
    /// All settings shown on the System Settings screen (FR-59).
    /// To add a new setting: add a key above, a line here, and read it with ISystemSettingFacade.
    /// </summary>
    public static class SettingCatalog
    {
        public static readonly SettingDefinition[] All =
        {
            // ---------------- Appointments ----------------
            new()
            {
                Key = SettingKeys.AppointmentOnlineBookingEnabled, Category = SettingCategory.Appointments,
                DataType = SettingDataType.Bool, DefaultValue = "true",
                Label = "Online booking",
                Description = "Off = patients cannot book a new slot from the website / patient portal. Reception can still book."
            },
            new()
            {
                Key = SettingKeys.AppointmentHoldMinutes, Category = SettingCategory.Appointments,
                DataType = SettingDataType.Int, DefaultValue = AppointmentRules.HoldMinutes.ToString(),
                Min = 1, Max = 120, Unit = "minutes",
                Label = "Booking hold time",
                Description = "An online booking keeps the slot this long. Not confirmed in time = Expired, the slot is free again."
            },
            new()
            {
                Key = SettingKeys.AppointmentMaxBookingDaysAhead, Category = SettingCategory.Appointments,
                DataType = SettingDataType.Int, DefaultValue = AppointmentRules.MaxBookingDaysAhead.ToString(),
                Min = 1, Max = 365, Unit = "days",
                Label = "Book at most this many days ahead",
                Description = "Slots later than this cannot be booked (patient and reception)."
            },
            new()
            {
                Key = SettingKeys.AppointmentPatientCancelHours, Category = SettingCategory.Appointments,
                DataType = SettingDataType.Int, DefaultValue = "0",
                Min = 0, Max = 168, Unit = "hours",
                Label = "Patient cancel / reschedule window",
                Description = "A patient can cancel or move an appointment online only until this many hours before it starts. " +
                              "0 = until the start time. Reception can always cancel / move."
            },
            new()
            {
                Key = SettingKeys.WaitlistEnabled, Category = SettingCategory.Appointments,
                DataType = SettingDataType.Bool, DefaultValue = "true",
                Label = "Waitlist",
                Description = "On = when a doctor is fully booked a patient can join the waitlist, and a freed slot is offered to the first patient on the list. " +
                              "Off = nobody can join and no new offer is made."
            },
            new()
            {
                Key = SettingKeys.WaitlistResponseMinutes, Category = SettingCategory.Appointments,
                DataType = SettingDataType.Int, DefaultValue = WaitlistRules.ResponseMinutes.ToString(),
                Min = 1, Max = 240, Unit = "minutes",
                Label = "Waitlist offer time",
                Description = "A freed slot is held this long for the waitlisted patient. No answer = the next patient gets the offer. " +
                              "The offer SMS / email text says 15 minutes: change the template too if you change this."
            },
            new()
            {
                Key = SettingKeys.BusyDoctorPercent, Category = SettingCategory.Appointments,
                DataType = SettingDataType.Int, DefaultValue = AlternativeSlotRules.DefaultBusyPercent.ToString(),
                Min = 10, Max = 100, Unit = "%",
                Label = "Busy doctor limit",
                Description = "When a doctor's day is booked this much or more, that day goes lower in the list of suggested other times."
            },
            new()
            {
                Key = SettingKeys.NoShowGraceMinutes, Category = SettingCategory.Appointments,
                DataType = SettingDataType.Int, DefaultValue = AppointmentRules.NoShowGraceMinutes.ToString(),
                Min = 0, Max = 240, Unit = "minutes",
                Label = "No-show waiting time",
                Description = "Reception can mark a patient as No-show this many minutes after the appointment time, if the patient did not check in."
            },
            new()
            {
                Key = SettingKeys.NoShowWarnCount, Category = SettingCategory.Appointments,
                DataType = SettingDataType.Int, DefaultValue = AppointmentRules.NoShowWarnCount.ToString(),
                Min = 1, Max = 20, Unit = "times",
                Label = "No-show warning after",
                Description = "A patient with this many no-shows in the last 90 days gets a warning on the reception booking page. They can still be booked. Waived no-shows do not count."
            },
            new()
            {
                Key = SettingKeys.MaxPatientReschedules, Category = SettingCategory.Appointments,
                DataType = SettingDataType.Int, DefaultValue = AppointmentRules.MaxPatientReschedules.ToString(),
                Min = 0, Max = 20, Unit = "times",
                Label = "Online reschedule limit",
                Description = "How many times a patient can move the same appointment online. Reception can always move it."
            },
            new()
            {
                Key = SettingKeys.FollowUpFeeDays, Category = SettingCategory.Appointments,
                DataType = SettingDataType.Int, DefaultValue = "0",
                Min = 0, Max = 365, Unit = "days",
                Label = "Follow-up fee period",
                Description = "A new appointment with the same doctor within this many days after a completed visit gets the follow-up discount. 0 = off."
            },
            new()
            {
                Key = SettingKeys.FollowUpDiscountPercent, Category = SettingCategory.Appointments,
                DataType = SettingDataType.Int, DefaultValue = "50",
                Min = 0, Max = 90, Unit = "%",
                Label = "Follow-up discount",
                Description = "Taken off the doctor's fee for a follow-up visit. The fee is saved on the appointment when it is booked."
            },

            // ---------------- Billing ----------------
            new()
            {
                Key = SettingKeys.BillingTaxPercent, Category = SettingCategory.Billing,
                DataType = SettingDataType.Decimal, DefaultValue = BillingRules.DefaultTaxPercent.ToString(CultureInfo.InvariantCulture),
                Min = 0, Max = 50, Unit = "%",
                Label = "VAT / tax percent",
                Description = "Added to taxable invoice items (not the doctor consultation fee). Used for new and draft invoices."
            },
            new()
            {
                Key = SettingKeys.BillingDiscountLimitReceptionist, Category = SettingCategory.Billing,
                DataType = SettingDataType.Decimal,
                DefaultValue = BillingRules.DefaultDiscountLimit(AppRoles.Receptionist).ToString(CultureInfo.InvariantCulture),
                Min = 0, Max = 100, Unit = "%",
                Label = "Receptionist discount limit",
                Description = "Largest discount (percent of the subtotal) a receptionist can give. More than this needs Branch Manager / Admin approval."
            },
            new()
            {
                Key = SettingKeys.BillingDiscountLimitBranchManager, Category = SettingCategory.Billing,
                DataType = SettingDataType.Decimal,
                DefaultValue = BillingRules.DefaultDiscountLimit(AppRoles.BranchManager).ToString(CultureInfo.InvariantCulture),
                Min = 0, Max = 100, Unit = "%",
                Label = "Branch Manager discount limit",
                Description = "Largest discount a Branch Manager can give without Admin approval."
            },

            // ---------------- Payments ----------------
            new()
            {
                Key = SettingKeys.PaymentCheckoutExpiryMinutes, Category = SettingCategory.Payments,
                DataType = SettingDataType.Int, DefaultValue = PaymentRules.CheckoutExpiryMinutes.ToString(),
                Min = 5, Max = 1440, Unit = "minutes",
                Label = "Online checkout expiry",
                Description = "An online payment not finished in this time is Cancelled and a new checkout can be started."
            },

            // ---------------- Notifications ----------------
            new()
            {
                Key = SettingKeys.NotificationEnabled, Category = SettingCategory.Notifications,
                DataType = SettingDataType.Bool, DefaultValue = "true",
                Label = "SMS & Email notifications",
                Description = "Off = no new SMS / email is made or sent. (If appsettings.json Notifications:Enabled is false, it stays off.)"
            },
            new()
            {
                Key = SettingKeys.NotificationReminderHoursBefore, Category = SettingCategory.Notifications,
                DataType = SettingDataType.Int, DefaultValue = "24",
                Min = 1, Max = 72, Unit = "hours",
                Label = "Appointment reminder time",
                Description = "The reminder SMS / email goes this many hours before the appointment."
            },

            // ---------------- Queue ----------------
            new()
            {
                Key = SettingKeys.QueueDisplayRefreshSeconds, Category = SettingCategory.Queue,
                DataType = SettingDataType.Int, DefaultValue = QueueRules.DisplayRefreshSeconds.ToString(),
                Min = 5, Max = 300, Unit = "seconds",
                Label = "Waiting-room display refresh",
                Description = "The TV display reloads itself every N seconds."
            },
            new()
            {
                Key = SettingKeys.QueueScreenRefreshSeconds, Category = SettingCategory.Queue,
                DataType = SettingDataType.Int, DefaultValue = QueueRules.QueueRefreshSeconds.ToString(),
                Min = 10, Max = 600, Unit = "seconds",
                Label = "Doctor / nurse queue screen refresh",
                Description = "The queue screen reloads itself every N seconds."
            },
            new()
            {
                Key = SettingKeys.QueueDisplayNextCount, Category = SettingCategory.Queue,
                DataType = SettingDataType.Int, DefaultValue = QueueRules.DisplayNextCount.ToString(),
                Min = 1, Max = 10, Unit = "tokens",
                Label = "\"Next\" tokens on the display",
                Description = "How many next token numbers the waiting-room display shows for each doctor."
            },

            // ---------------- AI Assistant (Task 16) ----------------
            new()
            {
                Key = SettingKeys.AiEnabled, Category = SettingCategory.AiAssistant,
                DataType = SettingDataType.Bool, DefaultValue = "true",
                Label = "AI Assistant (main switch)",
                Description = "Off = the AI Assistant is closed for everyone (patient, doctor, admin). Nothing is sent anywhere."
            },
            new()
            {
                Key = SettingKeys.AiPatientEnabled, Category = SettingCategory.AiAssistant,
                DataType = SettingDataType.Bool, DefaultValue = "true",
                Label = "Patient Health Assistant",
                Description = "Patients can ask about departments, booking, their own appointments and prescriptions. Never a diagnosis."
            },
            new()
            {
                Key = SettingKeys.AiDoctorEnabled, Category = SettingCategory.AiAssistant,
                DataType = SettingDataType.Bool, DefaultValue = "true",
                Label = "Doctor AI (note draft, history summary)",
                Description = "Doctors can make an AI draft of the clinical notes. A draft is saved only after the doctor approves it."
            },
            new()
            {
                Key = SettingKeys.AiAdminEnabled, Category = SettingCategory.AiAssistant,
                DataType = SettingDataType.Bool, DefaultValue = "true",
                Label = "Admin / Branch Manager data questions",
                Description = "Admin and Branch Managers can ask questions about appointments, revenue, no-shows and feedback."
            },
            new()
            {
                Key = SettingKeys.AiUseExternalProvider, Category = SettingCategory.AiAssistant,
                DataType = SettingDataType.Bool, DefaultValue = "false",
                Label = "Use the online AI model (Claude)",
                Description = "On = answers are written by the online model when an API key is set in User Secrets. " +
                              "Off (or no key) = the built-in rule-based assistant, nothing leaves the server. Phone numbers and e-mails are hidden before sending."
            },
            new()
            {
                Key = SettingKeys.AiDailyLimitPerUser, Category = SettingCategory.AiAssistant,
                DataType = SettingDataType.Int, DefaultValue = AiRules.DefaultDailyLimit.ToString(),
                Min = 1, Max = 500, Unit = "questions",
                Label = "AI questions per user per day",
                Description = "After this many AI requests in one day a user must wait until tomorrow."
            },
            new()
            {
                Key = SettingKeys.AiChatBoxEnabled, Category = SettingCategory.AiAssistant,
                DataType = SettingDataType.Bool, DefaultValue = "true",
                Label = "Chat box on every page",
                Description = "The \"Ask MediCare\" window for visitors, patients and staff. General questions only, no patient data."
            },
            new()
            {
                Key = SettingKeys.AiChatBoxOnlinePerDay, Category = SettingCategory.AiAssistant,
                DataType = SettingDataType.Int, DefaultValue = "200",
                Min = 0, Max = 10000, Unit = "answers",
                Label = "Chat box: online AI answers per day",
                Description = "The most answers the online model writes for the chat box in one day, for everyone together. " +
                              "After that the built-in answers are used. This limits the cost, because visitors do not log in."
            },

            // ---------------- Referrals (Task 17) ----------------
            new()
            {
                Key = SettingKeys.ReferralAccessDays, Category = SettingCategory.Referrals,
                DataType = SettingDataType.Int, DefaultValue = ReferralRules.DefaultAccessDays.ToString(),
                Min = 1, Max = ReferralRules.MaxAccessDays, Unit = "days",
                Label = "Referral record access",
                Description = "The referred doctor can open the patient's records for this many days after the referral is made. " +
                              "After that the referral becomes Expired (if not completed) and the access ends. Changes apply to new referrals."
            },
            new()
            {
                Key = SettingKeys.ReferralNotifyPatient, Category = SettingCategory.Referrals,
                DataType = SettingDataType.Bool, DefaultValue = "true",
                Label = "Tell the patient about a referral (SMS / email)",
                Description = "On = the patient gets an SMS / email when a referral is made and when the referred doctor accepts it. " +
                              "Notifications must also be on."
            },

            // ---------------- Insurance (Task 18) ----------------
            new()
            {
                Key = SettingKeys.InsuranceDefaultCoveragePercent, Category = SettingCategory.Insurance,
                DataType = SettingDataType.Decimal, DefaultValue = InsuranceRules.DefaultCoveragePercent.ToString("0"),
                Min = InsuranceRules.MinCoveragePercent, Max = InsuranceRules.MaxCoveragePercent, Unit = "%",
                Label = "Default coverage percent",
                Description = "Filled in for a new insurance policy. The desk can change it for each policy."
            },
            new()
            {
                Key = SettingKeys.InsuranceClaimWindowDays, Category = SettingCategory.Insurance,
                DataType = SettingDataType.Int, DefaultValue = InsuranceRules.DefaultClaimWindowDays.ToString(),
                Min = 1, Max = InsuranceRules.MaxClaimWindowDays, Unit = "days",
                Label = "Claim time limit",
                Description = "A claim can be made only within this many days after the invoice was finalized."
            },
            new()
            {
                Key = SettingKeys.InsuranceNotifyPatient, Category = SettingCategory.Insurance,
                DataType = SettingDataType.Bool, DefaultValue = "true",
                Label = "Tell the patient about claim status (SMS / email)",
                Description = "On = the patient gets an SMS / email when the insurer approves, partly approves, rejects or pays a claim. " +
                              "Notifications must also be on."
            }
        };

        public static SettingDefinition? Find(string? key)
            => key is null ? null : All.FirstOrDefault(d => string.Equals(d.Key, key, StringComparison.OrdinalIgnoreCase));
    }

    /// <summary>
    /// Limits for the settings screen.
    /// </summary>
    public static class SettingRules
    {
        public const int MaxKeyLength = 150;
        public const int MaxValueLength = 500;

        // Values are cached this long. A change made on the screen is used at once;
        // a change made directly in SQL Server is used within this time.
        public const int CacheSeconds = 30;

        // Recent changes shown on the screen.
        public const int HistoryRows = 20;

        public const string HiddenValue = "(hidden)";

        /// <summary>
        /// Checks a typed value and returns it in the stored form (invariant culture, "true"/"false").
        /// Returns null and an error when the value is not allowed.
        /// </summary>
        public static string? Normalize(string dataType, string? value, decimal? min, decimal? max, int maxLength, out string? error)
        {
            error = null;
            value = (value ?? string.Empty).Trim();

            switch (dataType)
            {
                case SettingDataType.Bool:
                    if (value.Equals("true", StringComparison.OrdinalIgnoreCase) || value == "1" || value.Equals("on", StringComparison.OrdinalIgnoreCase))
                        return "true";
                    if (value.Length == 0 || value.Equals("false", StringComparison.OrdinalIgnoreCase) || value == "0" || value.Equals("off", StringComparison.OrdinalIgnoreCase))
                        return "false";
                    error = "Please choose On or Off.";
                    return null;

                case SettingDataType.Int:
                    if (!int.TryParse(value, NumberStyles.Integer, CultureInfo.InvariantCulture, out var i))
                    {
                        error = "Please type a whole number.";
                        return null;
                    }
                    if (!InRange(i, min, max, out error)) return null;
                    return i.ToString(CultureInfo.InvariantCulture);

                case SettingDataType.Decimal:
                    if (!decimal.TryParse(value, NumberStyles.Number, CultureInfo.InvariantCulture, out var d))
                    {
                        error = "Please type a number (for example 5 or 7.5).";
                        return null;
                    }
                    if (decimal.Round(d, 2) != d)
                    {
                        error = "At most 2 digits after the point.";
                        return null;
                    }
                    if (!InRange(d, min, max, out error)) return null;
                    return d.ToString("0.##", CultureInfo.InvariantCulture);

                default:
                    if (value.Length > maxLength)
                    {
                        error = $"At most {maxLength} characters.";
                        return null;
                    }
                    return value;
            }
        }

        private static bool InRange(decimal v, decimal? min, decimal? max, out string? error)
        {
            error = null;

            if ((min.HasValue && v < min.Value) || (max.HasValue && v > max.Value))
            {
                error = $"Allowed: {min?.ToString("0.##", CultureInfo.InvariantCulture) ?? "any"} to {max?.ToString("0.##", CultureInfo.InvariantCulture) ?? "any"}.";
                return false;
            }

            return true;
        }

        /// <summary>
        /// Text shown on the screen for a stored value.
        /// </summary>
        public static string Display(string dataType, string? value) => dataType switch
        {
            SettingDataType.Bool => string.Equals(value, "true", StringComparison.OrdinalIgnoreCase) ? "On" : "Off",
            _ => string.IsNullOrEmpty(value) ? "(empty)" : value
        };
    }
}
