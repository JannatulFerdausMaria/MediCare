namespace MediCare.Framework
{
    /// <summary>
    /// Settings for the public patient website.
    /// </summary>
    public static class PublicSiteRules
    {
        // Doctors shown on one page of the "Find a Doctor" list.
        public const int DoctorsPerPage = 12;

        // Cookie that remembers the doctor/slot a visitor picked before logging in.
        public const string PendingBookingCookie = "MediCare.PendingBooking";

        // How long the remembered choice is kept.
        public const int PendingBookingMinutes = 60;
    }
}
