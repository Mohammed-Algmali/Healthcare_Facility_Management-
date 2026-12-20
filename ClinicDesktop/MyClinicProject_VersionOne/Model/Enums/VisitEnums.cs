namespace MyClinicProject_VersionOne.Model.Enums
{
    // حالات الزيارة التي تتعامل معها واجهتا الطبيب والاستقبال.
    public enum VisitStatus
    {
        Unknown,
        Scheduled,
        Waiting,
        InProgress,
        Completed,
        Cancelled
    }
}