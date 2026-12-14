

namespace MyClinicProject_VersionOne.ViewModel.HealthCareSystem.Settings.Tabs
{
    /// <summary>نموذج عرض مبدئي لتبويب المواعيد والدوام (سيُربط لاحقاً بـ tbShifts).</summary>
    public class FacilityShiftsViewModel : ViewModelBase
    {
        public int FacilityId { get; }
        public FacilityShiftsViewModel(int facilityId) => FacilityId = facilityId;
    }

    /// <summary>نموذج عرض مبدئي لتبويب الفوترة والطباعة.</summary>
    public class FacilityBillingViewModel : ViewModelBase
    {
        public int FacilityId { get; }
        public FacilityBillingViewModel(int facilityId) => FacilityId = facilityId;
    }

    /// <summary>نموذج عرض مبدئي لتبويب الباقة والاشتراك (سيُربط لاحقاً بـ tbSubscriptions).</summary>
    public class FacilitySubscriptionViewModel : ViewModelBase
    {
        public int FacilityId { get; }
        public FacilitySubscriptionViewModel(int facilityId) => FacilityId = facilityId;
    }
}
