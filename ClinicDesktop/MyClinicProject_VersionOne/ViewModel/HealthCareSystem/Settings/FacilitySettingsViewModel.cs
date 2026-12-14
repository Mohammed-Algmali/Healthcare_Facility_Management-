using System;
using MyClinicProject_VersionOne.Services;

namespace MyClinicProject_VersionOne.ViewModel.HealthCareSystem.Settings
{
    /// <summary>
    /// نموذج العرض الأب (Shell / Parent ViewModel) لشاشة إعدادات المنشأة الطبية.
    /// المسؤوليات المعمارية في نمط MVVM:
    /// 1. إدارة التنقل بين تبويبات الإعدادات الأربعة عبر ContentControl بدون أي كود في View.
    /// 2. تطبيق التحميل الكسول (Lazy Loading): لا يُنشأ أي Tab ViewModel إلا عند النقر عليه فعلياً.
    /// 3. الاحتفاظ بحالة التبويب (Caching): حفظ نسخة كل تبويب لمنع فقدان تعديلات المستخدم أو تكرار طلبات API.
    /// 4. تهيئة التبويبات غير المتزامنة تلقائياً عبر عقد IAsyncInitializable.
    /// 5. التحقق الديناميكي من صلاحيات التبويبات عبر UserSession دون تمرير معاملات ثابتة مثل isPlatformAdmin.
    /// </summary>
    public class FacilitySettingsViewModel : ViewModelBase
    {
        // =========================================================================
        // 1. سياق المنشأة (قادم من جلسة المستخدم عند فتح الشاشة)
        // =========================================================================

        // معرف المنشأة النشطة الذي سيُمرَّر لجميع التبويبات الفرعية
        private readonly int _facilityId;


        // =========================================================================
        // 2. خصائص الصلاحيات الديناميكية للتبويبات (تُقرأ مباشرة من UserSession)
        // =========================================================================

        /// <summary>صلاحية عرض تبويب «البيانات الأساسية والهوية» (facilities.view_details).</summary>
        public bool CanViewBasicInfo => UserSession.HasPermission(PermissionCodes.Facilities.ViewDetails);


        // =========================================================================
        // 3. النسخ المخزنة مؤقتاً للتبويبات (Lazy Initialization + Caching)
        // =========================================================================

        // تبويب 1: البيانات الأساسية والهوية
        private FacilityBasicInfoViewModel? _basicInfoVm;

        // تبويب 2: المواعيد والدوام
        private FacilityShiftsViewModel? _shiftsVm;

        // تبويب 3: الفوترة والطباعة
        private FacilityBillingViewModel? _billingVm;

        // تبويب 4: الباقة والاشتراك
        private FacilitySubscriptionViewModel? _subscriptionVm;


        // =========================================================================
        // 4. الخصائص المربوطة بواجهة FacilitySettingsView.xaml
        // =========================================================================

        private ViewModelBase? _currentTabViewModel;
        /// <summary>
        /// الـ ViewModel الخاص بالتبويب المعروض حالياً؛
        /// يتولى WPF اختيار الواجهة المطابقة له تلقائياً عبر DataTemplate داخل ContentControl.
        /// </summary>
        public ViewModelBase? CurrentTabViewModel
        {
            get => _currentTabViewModel;
            private set
            {
                if (_currentTabViewModel != value)
                {
                    _currentTabViewModel = value;
                    OnPropertyChanged();
                }
            }
        }

        private string _activeTabKey = string.Empty;
        /// <summary>
        /// مفتاح التبويب النشط حالياً (مفيد لمنع إعادة التبديل لنفس التبويب أو لتتبع التبويب المفتوح).
        /// </summary>
        public string ActiveTabKey
        {
            get => _activeTabKey;
            private set
            {
                if (_activeTabKey != value)
                {
                    _activeTabKey = value;
                    OnPropertyChanged();
                }
            }
        }


        // =========================================================================
        // 5. الأوامر (Commands)
        // =========================================================================

        /// <summary>
        /// أمر التبديل بين التبويبات الأربعة عبر RelayCommand؛ يستقبل CommandParameter من أزرار RadioButton
        /// بالقيم: BasicInfo | Shifts | Billing | Subscription، ويتحقق من الصلاحية عبر canExecute.
        /// </summary>
        public RelayCommand SelectTabCommand { get; }


        // =========================================================================
        // 6. دالة البناء (Constructor)
        // =========================================================================

        /// <summary>
        /// تهيئة شاشة الإعدادات وفتح تبويب «البيانات الأساسية والهوية» افتراضياً عند توفر صلاحيته.
        /// </summary>
        /// <param name="facilityId">معرف المنشأة الحالية المجلوب من الجلسة.</param>
        public FacilitySettingsViewModel(int facilityId)
        {
            // حفظ معرف المنشأة لتمريره لجميع التبويبات الفرعية
            _facilityId = facilityId;

            // ربط أمر التبديل بـ RelayCommand مع تفعيل التحقق من الصلاحية عبر canExecute
            SelectTabCommand = new RelayCommand(
                execute: param => SwitchTab(param?.ToString()),
                canExecute: param => CanSelectTab(param?.ToString())
            );

            // فتح التبويب الأول وتهيئته فور إنشاء الشاشة إذا كان المستخدم يملك صلاحيته
            if (CanViewBasicInfo)
            {
                SwitchTab("BasicInfo");
            }
        }


        // =========================================================================
        // 7. منطق التحقق والتنقل والتهيئة التلقائية للتبويبات
        // =========================================================================

        /// <summary>
        /// التحقق من امتلاك المستخدم صلاحية فتح التبويب المطلوب (تُستخدم داخل canExecute في RelayCommand):
        /// التبويبات التي لم تُضف صلاحياتها بعد تُعيد true مؤقتاً حتى اكتمال وحداتها.
        /// </summary>
        private bool CanSelectTab(string? tabKey)
        {
            if (string.IsNullOrWhiteSpace(tabKey))
                return false;

            return tabKey switch
            {
                "BasicInfo" => CanViewBasicInfo,
                "Shifts" => true,
                "Billing" => true,
                "Subscription" => true,
                _ => false
            };
        }

        /// <summary>
        /// التبديل إلى التبويب المطلوب مع إنشائه مرة واحدة فقط وتفعيل تحميل بياناته إن طبّق IAsyncInitializable.
        /// </summary>
        private void SwitchTab(string? tabKey)
        {
            // تجاهل الطلب إذا كان المفتاح فارغاً أو كان التبويب نفسه مفتوحاً حالياً
            if (string.IsNullOrWhiteSpace(tabKey) ||
                string.Equals(_activeTabKey, tabKey, StringComparison.OrdinalIgnoreCase))
            {
                return;
            }

            // حماية إضافية للتأكد من امتلاك صلاحية التبويب قبل إنشائه
            if (!CanSelectTab(tabKey))
            {
                ToastNotificationWindow.ShowToast(
                    "ليس لديك صلاحية الوصول إلى هذا التبويب.",
                    isError: true
                );
                return;
            }

            // إنشاء الـ ViewModel الخاص بالتبويب مرة واحدة فقط وتخزينه مؤقتاً (Lazy Loading + Caching)
            // ملاحظة: FacilityBasicInfoViewModel يقرأ صلاحيات كل حقل مباشرة من UserSession دون isPlatformAdmin
            ViewModelBase? targetVm = tabKey switch
            {
                "BasicInfo" => _basicInfoVm ??= new FacilityBasicInfoViewModel(_facilityId),
                "Shifts" => _shiftsVm ??= new FacilityShiftsViewModel(_facilityId),
                "Billing" => _billingVm ??= new FacilityBillingViewModel(_facilityId),
                "Subscription" => _subscriptionVm ??= new FacilitySubscriptionViewModel(_facilityId),
                _ => null
            };

            if (targetVm == null) return;

            // تحديث التبويب النشط والـ ViewModel المعروض في الواجهة
            ActiveTabKey = tabKey;
            CurrentTabViewModel = targetVm;

            // تشغيل التحميل الكسول تلقائياً من طبقة الـ ViewModel (بدون أي كود في xaml.cs)
            if (targetVm is IAsyncInitializable initializable)
            {
                _ = initializable.EnsureLoadedAsync();
            }
        }
    }
}