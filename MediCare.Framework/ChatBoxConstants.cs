namespace MediCare.Framework
{
    /// <summary>
    /// MediCare chat box (Task 28): the small "Ask MediCare" window on every page.
    /// It answers general questions (booking, doctors, branch hours, payment ...) for visitors, patients and staff.
    /// It never shows private patient data and never gives medical advice.
    /// </summary>
    public static class ChatBoxRules
    {
        public const int MaxQuestionLength = 300;

        // One visitor / user can ask this many questions in this time. Stops spam, because no login is needed.
        public const int MaxQuestionsPerWindow = 20;
        public const int WindowMinutes = 10;

        // Earlier questions sent along, so the online model understands "and on Friday?".
        public const int MaxPreviousQuestions = 3;

        // AIInteractionLog.UserRole when nobody is logged in.
        public const string VisitorRole = "Visitor";

        // Name of the page address used by the chat window.
        public const string AskUrl = "chat/ask";

        // Buttons shown when the chat window opens.
        public static string[] Suggestions(string role) => role switch
        {
            ChatBoxRules.VisitorRole or AppRoles.Patient => new[]
            {
                "How do I book an appointment?", "Which doctors are available?", "When are you open?", "How can I pay my bill?", "কীভাবে অ্যাপয়েন্টমেন্ট নেব?"
            },
            AppRoles.Doctor or AppRoles.Nurse => new[]
            {
                "How do I start a consultation?", "How do I write a prescription?", "How do I call the next patient?", "How do I change my password?"
            },
            AppRoles.Receptionist => new[]
            {
                "How do I check in a patient?", "How do I register a walk-in patient?", "How do I book for a patient?", "How do I make an invoice?"
            },
            AppRoles.Accountant => new[]
            {
                "How do I make an invoice?", "How do I take a payment?", "How do I make a refund?", "How do I change my password?"
            },
            _ => new[]
            {
                "How do I add a staff account?", "How do I add doctor leave?", "How do I make a doctor schedule?", "How do I make a refund?"
            }
        };
    }

    /// <summary>
    /// The questions the chat box knows. Each topic has words (English, Banglish, Bangla).
    /// The topic whose matched words are longest in total wins,
    /// but a general topic (Book, Branches, Doctors, Departments, Greeting) is used only when no exact topic matches:
    /// "cancel my appointment" is Cancel, not Book. To add a question: add a topic here and its answer
    /// in AiAssistantFacade.ChatBox.cs (or only a fixed answer in ChatStaffHelp below).
    /// </summary>
    public static class ChatTopics
    {
        public const string Book = "book";
        public const string Cancel = "cancel";
        public const string Payment = "payment";
        public const string Hours = "hours";
        public const string Branches = "branches";
        public const string Holidays = "holidays";
        public const string Doctors = "doctors";
        public const string Departments = "departments";
        public const string Fee = "fee";
        public const string Register = "register";
        public const string Password = "password";
        public const string Queue = "queue";
        public const string Waitlist = "waitlist";
        public const string Prescription = "prescription";
        public const string Insurance = "insurance";
        public const string Feedback = "feedback";
        public const string Private = "private";
        public const string Greeting = "greeting";
        public const string Thanks = "thanks";

        public static readonly IReadOnlyDictionary<string, string[]> Words = new Dictionary<string, string[]>
        {
            [Book] = new[] { "book", "booking", "booked", "appointment", "serial", "make an appointment", "see a doctor", "doctor dekhabo", "serial dibo", "serial nibo",
                             "অ্যাপয়েন্টমেন্ট", "এপয়েন্টমেন্ট", "সিরিয়াল", "বুকিং", "ডাক্তার দেখাব" },
            [Cancel] = new[] { "cancel", "reschedule", "change my appointment", "change appointment", "move my appointment", "another date", "batil",
                               "বাতিল", "তারিখ বদল", "সময় বদল", "সময় পরিবর্তন" },
            [Payment] = new[] { "pay", "paying", "payment", "bill", "bills", "invoice", "receipt", "bkash", "nagad", "card", "cash", "online payment", "taka dibo",
                                "বিল", "পেমেন্ট", "টাকা দেব", "টাকা দিব", "রসিদ", "বিকাশ" },
            [Hours] = new[] { "open", "opens", "close", "opening", "hours", "opening hours", "what time", "working hour", "visiting hour", "khola", "bondho", "khulbe", "khule", "koyta porjonto", "koytay",
                              "খোলা", "বন্ধ", "সময়সূচি", "কয়টা" },
            [Branches] = new[] { "branch", "address", "location", "where are you", "contact", "phone number", "phone", "call you", "map", "apnara kothay", "hospital kothay", "thikana", "shakha", "jogajog",
                                 "ঠিকানা", "শাখা", "ফোন", "যোগাযোগ", "আপনারা কোথায়", "হাসপাতাল কোথায়" },
            [Holidays] = new[] { "holiday", "holidays", "eid", "puja", "govt holiday", "chuti", "ছুটি", "ঈদ", "পূজা" },
            [Doctors] = new[] { "doctor", "doctors", "specialist", "dr.", "find a doctor", "which doctors", "doctor list", "daktar", "available doctor",
                                "ডাক্তার", "বিশেষজ্ঞ", "চিকিৎসক" },
            [Departments] = new[] { "department", "departments", "bibhag", "services", "what treatment", "বিভাগ", "সেবা" },
            [Fee] = new[] { "fee", "fees", "consultation fee", "doctor fee", "cost", "costs", "price", "charge", "how much", "koto taka", "khoroch", "visit koto",
                            "ফি", "খরচ", "কত টাকা", "ভিজিট কত" },
            [Register] = new[] { "register", "sign up", "signup", "create account", "create an account", "new account", "open account", "account khulbo", "login", "log in",
                                 "অ্যাকাউন্ট", "একাউন্ট", "রেজিস্ট্রেশন", "নিবন্ধন", "লগইন" },
            [Password] = new[] { "password", "forgot password", "forgot my password", "reset password", "change password", "change my password", "locked", "password bhule", "password vule",
                                 "পাসওয়ার্ড" },
            [Queue] = new[] { "token", "queue", "waiting", "how long", "check in", "check-in", "টোকেন", "লাইন", "অপেক্ষা" },
            [Waitlist] = new[] { "waitlist", "waiting list", "wait list", "fully booked", "no free slot", "slot full", "slot nai", "ওয়েটলিস্ট", "স্লট নেই", "স্লট খালি নেই" },
            [Prescription] = new[] { "prescription", "download prescription", "print prescription", "প্রেসক্রিপশন", "ব্যবস্থাপত্র" },
            [Insurance] = new[] { "insurance", "claim", "policy", "bima", "বীমা", "ইন্স্যুরেন্স" },
            [Feedback] = new[] { "feedback", "complain", "complaint", "rating", "ovijog", "অভিযোগ", "মতামত" },
            [Private] = new[] { "my appointment", "my next appointment", "my prescription", "my medicine", "my report", "my invoice", "my bill", "my token", "patient's phone", "patient record",
                                "patient report", "amar appointment", "amar prescription", "amar report", "amar bill",
                                "আমার অ্যাপয়েন্টমেন্ট", "আমার প্রেসক্রিপশন", "আমার রিপোর্ট", "আমার বিল" },
            [Greeting] = new[] { "hello", "hi", "hey", "salam", "assalamu", "good morning", "good evening", "হ্যালো", "সালাম", "আসসালামু", "নমস্কার" },
            [Thanks] = new[] { "thanks", "thank you", "thank u", "dhonnobad", "ধন্যবাদ" }
        };

        // 0 = exact topic, a higher number = more general.
        public static int Level(string topic) => topic switch
        {
            Book or Branches => 1,
            Doctors or Departments => 2,
            Greeting or Thanks => 3,
            _ => 0
        };

        // Words for a health problem when no symptom of AiSymptomMap matches.
        public static readonly string[] Problem =
        {
            "pain", "ache", "suffering", "symptom", "hurt", "sick", "swelling", "bleeding", "infection", "betha", "batha", "osustho", "ব্যথা", "ব্যাথা", "অসুস্থ"
        };

        // Questions about HOW to do something with one's own record are general, not private.
        public static readonly string[] HowTo =
        {
            "how", "where can", "where do", "can i", "kivabe", "kibhabe", "kmne", "kemne", "kemon kore", "কীভাবে", "কিভাবে", "কেমন করে", "কোথায়"
        };
    }

    /// <summary>A fixed "how do I ..." answer for staff. Only the given roles get it (the roles that can open the page).</summary>
    public sealed record ChatStaffTopic(string Roles, string[] Words, string English, string Bangla, string LinkLabel, string Url);

    public static class ChatStaffHelp
    {
        public static readonly ChatStaffTopic[] Topics =
        {
            new(AppRoles.PatientEditor, new[] { "register patient", "register a patient", "register a walk-in", "new patient", "add patient", "add a patient", "walk-in", "walk in", "notun patient", "নতুন রোগী" },
                "To register a patient: open Patients and press Register patient. Search by phone first, so the same person is not added twice. For a walk-in who sees a doctor now, open Check-in & Token and use Walk-in.",
                "নতুন রোগী যোগ করতে Patients পেজে গিয়ে Register patient চাপুন। আগে ফোন নম্বর দিয়ে খুঁজে নিন, যাতে একই রোগী দুইবার না হয়। এখনই ডাক্তার দেখাবেন এমন walk-in রোগীর জন্য Check-in & Token পেজের Walk-in ব্যবহার করুন।",
                "Open Patients", UrlRewrite.StaffUrl.Patients),

            new(AppRoles.QueueDesk, new[] { "check in", "check-in", "check in a patient", "give token", "token", "চেক-ইন", "চেক ইন", "টোকেন" },
                "To check in a patient: open Check-in & Token, find today's appointment, choose the priority (Normal, Urgent or Emergency) and press Check in. The patient gets a token number.",
                "রোগীকে চেক-ইন করতে Check-in & Token পেজে আজকের অ্যাপয়েন্টমেন্ট খুঁজুন, priority (Normal, Urgent বা Emergency) বেছে Check in চাপুন। রোগী একটি টোকেন নম্বর পাবেন।",
                "Open Check-in & Token", UrlRewrite.StaffUrl.CheckIn),

            new(AppRoles.AppointmentDesk, new[] { "book for a patient", "book for patient", "book an appointment", "book appointment", "make an appointment", "book", "booking", "বুকিং" },
                "To book for a patient: open Appointments and press Book for Patient. Find the patient, choose the doctor and a free time. If the day is full, the page shows other free times and the waitlist.",
                "রোগীর জন্য বুক করতে Appointments পেজে গিয়ে Book for Patient চাপুন। রোগী খুঁজে ডাক্তার ও খালি সময় বাছুন। ওই দিন খালি না থাকলে পেজে অন্য সময় ও ওয়েটলিস্ট দেখাবে।",
                "Open Appointments", UrlRewrite.AdminUrl.Appointments),

            new(AppRoles.AppointmentDesk, new[] { "cancel", "reschedule", "move appointment", "change appointment", "batil", "বাতিল" },
                "To cancel or move a patient's appointment: open Appointments, open its Details and press Cancel (write the reason) or Reschedule.",
                "রোগীর অ্যাপয়েন্টমেন্ট বাতিল বা সরাতে Appointments থেকে সেটির Details খুলে Cancel (কারণ লিখুন) বা Reschedule চাপুন।",
                "Open Appointments", UrlRewrite.AdminUrl.Appointments),

            new(AppRoles.AppointmentDesk, new[] { "no-show", "no show", "did not come", "patient ashe nai", "রোগী আসেনি" },
                "If a patient does not come: open the appointment's Details and press Mark as No-show. It is possible only after the waiting time set in System Settings. A no-show can be waived with a reason.",
                "রোগী না এলে অ্যাপয়েন্টমেন্টের Details খুলে Mark as No-show চাপুন। System Settings-এ দেওয়া অপেক্ষার সময় পার হলে এটি করা যায়। কারণ লিখে no-show মাফ (Waive) করা যায়।",
                "Open Appointments", UrlRewrite.AdminUrl.Appointments),

            new(AppRoles.BillingDesk, new[] { "invoice", "make an invoice", "make invoice", "create invoice", "bill", "make a bill", "bills", "discount", "ইনভয়েস", "বিল" },
                "To make an invoice: open Invoices, choose the completed visit under Bill a Visit, add services if needed and press Finalize. A discount above your limit needs Branch Manager or Admin approval.",
                "ইনভয়েস করতে Invoices পেজের Bill a Visit তালিকা থেকে শেষ হওয়া ভিজিট বাছুন, দরকার হলে সার্ভিস যোগ করে Finalize চাপুন। আপনার সীমার বেশি ডিসকাউন্টে Branch Manager বা Admin-এর অনুমোদন লাগে।",
                "Open Invoices", UrlRewrite.StaffUrl.Invoices + "/to-bill"),

            new(AppRoles.BillingDesk, new[] { "take a payment", "take payment", "receive payment", "payment", "pay", "cash", "পেমেন্ট" },
                "To take a payment: open the finalized invoice, enter the amount and the method, then save. The receipt can be printed after that.",
                "পেমেন্ট নিতে finalize করা ইনভয়েস খুলে টাকার পরিমাণ ও পদ্ধতি দিয়ে সেভ করুন। এরপর রসিদ প্রিন্ট করা যায়।",
                "Open Payments", UrlRewrite.StaffUrl.Payments),

            new(AppRoles.BillingDesk, new[] { "refund", "make a refund", "money back", "taka ferot", "রিফান্ড", "টাকা ফেরত" },
                "To make a refund: open the invoice, request the refund on the payment and write the reason. A Branch Manager or Admin approves it under Payments & Refunds.",
                "রিফান্ডের জন্য ইনভয়েস খুলে পেমেন্টের পাশে refund request দিন ও কারণ লিখুন। Branch Manager বা Admin সেটি Payments & Refunds পেজ থেকে অনুমোদন করেন।",
                "Open Refunds", UrlRewrite.StaffUrl.Payments + "/refunds"),

            new(AppRoles.QueueCaller, new[] { "call next", "next patient", "call the next patient", "skip patient", "queue", "পরের রোগী" },
                "To call a patient: open Patient Queue and press Call Next. You can also skip a patient and recall them later.",
                "রোগী ডাকতে Patient Queue পেজে Call Next চাপুন। রোগী না এলে skip করে পরে আবার ডাকা যায়।",
                "Open Patient Queue", UrlRewrite.StaffUrl.Queue),

            new(AppRoles.ClinicalTeam, new[] { "consultation", "start a consultation", "start consultation", "clinical note", "vitals", "finalize", "কনসালটেশন" },
                "To start a consultation: open Patient Queue, call the patient and open the consultation. Nurses record vitals. The doctor writes the notes and presses Save & Finalize. After that, changes are made with Amend.",
                "কনসালটেশন শুরু করতে Patient Queue থেকে রোগীকে ডেকে consultation খুলুন। নার্স vitals দেন। ডাক্তার নোট লিখে Save & Finalize চাপেন। এরপর পরিবর্তন করতে Amend ব্যবহার করুন।",
                "Open Consultations", UrlRewrite.StaffUrl.Consultations),

            new(AppRoles.ClinicalTeam, new[] { "prescription", "write a prescription", "write prescription", "add medicine", "প্রেসক্রিপশন" },
                "To write a prescription: the doctor opens the consultation, starts a prescription, adds the medicines and finalizes it. The system warns when a medicine matches the patient's allergy.",
                "প্রেসক্রিপশন লিখতে ডাক্তার consultation খুলে prescription শুরু করেন, ওষুধ যোগ করে finalize করেন। রোগীর অ্যালার্জির সাথে মিললে সিস্টেম সতর্ক করে।",
                "Open Prescriptions", UrlRewrite.StaffUrl.Prescriptions),

            new(AppRoles.ReportViewer, new[] { "leave", "doctor leave", "add doctor leave", "add leave", "chuti", "ডাক্তারের ছুটি" },
                "To add doctor leave: open Doctor Leave, press Add Leave, then Approve it. It cannot be approved while booked appointments fall inside it: move or cancel those first.",
                "ডাক্তারের ছুটি দিতে Doctor Leave পেজে Add Leave করে Approve চাপুন। ওই সময়ে বুক করা অ্যাপয়েন্টমেন্ট থাকলে আগে সেগুলো সরাতে বা বাতিল করতে হবে।",
                "Open Doctor Leave", UrlRewrite.AdminUrl.ScheduleExceptions),

            new(AppRoles.ReportViewer, new[] { "schedule", "doctor schedule", "make a doctor schedule", "add schedule", "slot", "slots", "শিডিউল" },
                "To make a doctor's schedule: open Doctor Schedules, choose the doctor and branch, then add the day, the start and end time and the slot length. Preview shows the free slots.",
                "ডাক্তারের শিডিউল করতে Doctor Schedules পেজে ডাক্তার ও শাখা বেছে দিন, শুরু ও শেষ সময় এবং slot-এর দৈর্ঘ্য দিন। Preview-তে খালি slot দেখা যায়।",
                "Open Doctor Schedules", UrlRewrite.AdminUrl.DoctorSchedules),

            new(AppRoles.UserAdmin, new[] { "staff account", "add a staff account", "add staff", "add user", "user account", "create user", "change role", "role", "roles", "স্টাফ", "ইউজার" },
                "To add a staff account: open User Management, press Create staff account, choose the role and, if needed, the branch. The person must choose a new password at the first login.",
                "স্টাফ অ্যাকাউন্ট করতে User Management পেজে Create staff account চাপুন, role এবং দরকার হলে শাখা বাছুন। প্রথম লগইনে ওই ব্যক্তিকে নতুন পাসওয়ার্ড দিতে হবে।",
                "Open User Management", UrlRewrite.AdminUrl.Users),

            new(AppRoles.ReportViewer, new[] { "report", "reports", "revenue", "how many appointments", "statistics", "রিপোর্ট" },
                "For numbers such as appointments, revenue and no-shows, open Reports & Analytics, or ask the AI Data Assistant. The chat box gives only general help.",
                "অ্যাপয়েন্টমেন্ট, আয় বা no-show-এর হিসাব দেখতে Reports & Analytics খুলুন, অথবা AI Data Assistant-কে জিজ্ঞেস করুন। এই চ্যাট বক্স শুধু সাধারণ সাহায্য দেয়।",
                "Open AI Data Assistant", UrlRewrite.AdminUrl.AiAssistant)
        };
    }

    /// <summary>English or Bangla answer. Bangla letters or common Banglish words = Bangla.</summary>
    public static class ChatLanguage
    {
        private static readonly string[] Banglish =
        {
            "kivabe", "kibhabe", "kmne", "kemne", "kemon", "koto", "kothay", "kokhon", "kobe", "korbo", "korte", "kora", "ami", "amar", "amr", "apnar", "apnader",
            "ache", "ase", "asen", "achen", "chai", "lagbe", "dibo", "nibo", "hobe", "parbo", "jabe", "daktar", "khola", "bondho", "koyta", "betha", "batha", "jor",
            "thikana", "chuti", "batil", "oshud", "vule", "bhule", "gesi", "gechi", "korchi", "korsi", "dekhao", "dekhabo", "pabo", "jabo", "ki", "koi", "nai", "nei", "dhonnobad", "vai", "bhai", "ajke", "kalke", "kon", "kono"
        };

        public static bool IsBangla(string text)
            => text.Any(c => c >= '\u0980' && c <= '\u09FF') || Banglish.Any(w => System.Text.RegularExpressions.Regex.IsMatch(
                   text, @"(?<![A-Za-z])" + w + @"(?![A-Za-z])", System.Text.RegularExpressions.RegexOptions.IgnoreCase));
    }
}
