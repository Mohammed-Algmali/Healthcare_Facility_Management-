using System;                                                          // استخدام الأنواع الأساسية مثل DateTime و StringComparison
using System.Collections.ObjectModel;                                  // استخدام ObservableCollection لتحديث الواجهة تلقائياً
using System.Linq;                                                     // استخدام استعلامات LINQ للبحث والتصفية
using System.Threading.Tasks;                                          // دعم الدوال غير المتزامنة (async/await)
using System.Windows;                                                  // استخدام نوافذ WPF ورسائل التنبيه MessageBox

namespace MyClinicProject_VersionOne.ViewModel.PlatformAdmin.SubscriptionsAndFinance.Subscription
{
    /// <summary>
    /// نموذج العرض (ViewModel) الخاص بنافذة تفعيل اشتراك جديد لمنشأة طبية (CreateSubscriptionView)
    /// </summary>
    public class CreateSubscriptionViewModel : ViewModelBase
    {
        private readonly SubscriptionService _subscriptionService;     // خدمة التواصل مع API الاشتراكات والأسعار
        private readonly FacilityService _facilityService;             // خدمة جلب قائمة المنشآت الطبية
        private bool _isSelectingFacility;                             // علم لمنع إعادة فتح القائمة المنسدلة عند اختيار عنصر برمجياً

        /// <summary>الاشتراك المنشأ المرجع من الخادم بعد الحفظ بنجاح (لإضافته محلياً في الجدول)</summary>
        public SubscriptionResponseModel? CreatedSubscription { get; private set; } // حفظ الاشتراك الجديد لتمريره للشاشة الرئيسية

        /// <summary>قائمة المنشآت الطبية الكاملة المحملة من السيرفر</summary>
        public ObservableCollection<FacilityListModel> FacilitiesList { get; } = new(); // المصدر الأساسي لجميع المنشآت

        /// <summary>قائمة المنشآت المفلترة الظاهرة داخل القائمة المنسدلة للبحث (Popup)</summary>
        public ObservableCollection<FacilityListModel> FilteredFacilities { get; } = new(); // النتائج المطابقة لنص البحث

        /// <summary>قائمة أسعار الباقات المتاحة (الباقة + الدورة + السعر)</summary>
        public ObservableCollection<PlanPriceResponseModel> PlanPricesList { get; } = new(); // قائمة أسعار الباقات

        private string _facilitySearchText = string.Empty;             // المتغير الداخلي لنص البحث عن المنشأة
        /// <summary>نص البحث الذي يكتبه المستخدم لاختيار المنشأة</summary>
        public string FacilitySearchText
        {
            get => _facilitySearchText;                                // إرجاع نص البحث للواجهة
            set
            {
                _facilitySearchText = value;                           // تحديث نص البحث
                OnPropertyChanged();                                   // إشعار الواجهة بالتغيير
                if (!_isSelectingFacility)                             // تنفيذ البحث فقط عند كتابة المستخدم وليس أثناء التعيين البرمجي
                {
                    if (_selectedFacility != null && _selectedFacility.FacilityName != value) // مسح الاختيار السابق إذا عدّل المستخدم النص
                    {
                        _selectedFacility = null;                      // تصفير المنشأة المختارة حتى يختار من القائمة
                        OnPropertyChanged(nameof(SelectedFacility));   // إشعار الواجهة بتصفير الاختيار
                    }
                    FilterFacilities();                                // تصفية المنشآت وفتح القائمة المنسدلة
                }
            }
        }

        private bool _isFacilityPopupOpen;                             // حالة فتح أو إغلاق القائمة المنسدلة للبحث
        /// <summary>التحكم في إظهار أو إخفاء قائمة نتائج البحث عن المنشأة</summary>
        public bool IsFacilityPopupOpen
        {
            get => _isFacilityPopupOpen;                               // إرجاع حالة فتح القائمة
            set { _isFacilityPopupOpen = value; OnPropertyChanged(); } // تحديث الحالة وإشعار الواجهة
        }

        private FacilityListModel? _selectedFacility;                  // المتغير الداخلي للمنشأة المختارة
        /// <summary>المنشأة المختارة من قائمة نتائج البحث</summary>
        public FacilityListModel? SelectedFacility
        {
            get => _selectedFacility;                                  // إرجاع المنشأة المختارة
            set
            {
                _selectedFacility = value;                             // حفظ المنشأة المختارة
                OnPropertyChanged();                                   // إشعار الواجهة بالتغيير

                if (value != null)                                     // عند اختيار منشأة من القائمة
                {
                    _isSelectingFacility = true;                       // تفعيل العلم لمنع إعادة فتح القائمة أثناء تحديث النص
                    FacilitySearchText = value.FacilityName;           // كتابة اسم المنشأة داخل مربع البحث
                    _isSelectingFacility = false;                      // إيقاف العلم
                    IsFacilityPopupOpen = false;                       // إغلاق القائمة المنسدلة فوراً بعد الاختيار
                }
            }
        }

        private long _selectedPlanPriceId;                             // المتغير الداخلي لمعرّف سعر الباقة المختار
        /// <summary>معرّف سعر الباقة المختار</summary>
        public long SelectedPlanPriceId
        {
            get => _selectedPlanPriceId;                               // إرجاع معرّف سعر الباقة
            set { _selectedPlanPriceId = value; OnPropertyChanged(); } // تحديث معرّف سعر الباقة وإشعار الواجهة
        }

        private DateTime? _startDate = DateTime.Today;                 // المتغير الداخلي لتاريخ بداية الاشتراك (الافتراضي اليوم)
        /// <summary>تاريخ بداية الاشتراك (الافتراضي: اليوم)</summary>
        public DateTime? StartDate
        {
            get => _startDate;                                         // إرجاع تاريخ البداية
            set { _startDate = value; OnPropertyChanged(); }           // تحديث تاريخ البداية وإشعار الواجهة
        }

        private string _notes = "تفعيل اشتراك جديد";                  // المتغير الداخلي لملاحظات التفعيل
        /// <summary>ملاحظة التفعيل التي ستُسجّل في سجل التغييرات</summary>
        public string Notes
        {
            get => _notes;                                             // إرجاع الملاحظات
            set { _notes = value; OnPropertyChanged(); }               // تحديث الملاحظات وإشعار الواجهة
        }

        private bool _isLoading;                                       // مؤشر حالة التحميل أو الحفظ
        public bool IsLoading
        {
            get => _isLoading;                                         // إرجاع حالة التحميل
            private set { _isLoading = value; OnPropertyChanged(); }   // تحديث حالة التحميل وإشعار الواجهة
        }

        public RelayCommand SaveCommand { get; }                       // أمر زر تفعيل الاشتراك
        public RelayCommand CancelCommand { get; }                     // أمر زر إلغاء وإغلاق النافذة

        /// <summary>
        /// المُنشئ الأساسي: يهيئ الأوامر ويحمّل المنشآت وأسعار الباقات تلقائياً عند فتح النافذة
        /// </summary>
        public CreateSubscriptionViewModel(SubscriptionService subscriptionService, FacilityService? facilityService = null)
        {
            _subscriptionService = subscriptionService;                // إسناد خدمة الاشتراكات
            _facilityService = facilityService ?? new FacilityService(); // إسناد خدمة المنشآت أو إنشاء نسخة جديدة

            SaveCommand = new RelayCommand(async param => await ExecuteSaveAsync(param), _ => !IsLoading); // ربط زر الحفظ مع منعه أثناء التحميل
            CancelCommand = new RelayCommand(param => CloseWindow(param, false)); // ربط زر الإلغاء بإغلاق النافذة

            _ = LoadLookupsAsync();                                    // تحميل المنشآت وأسعار الباقات فور فتح النافذة
        }

        /// <summary>
        /// جلب قائمة المنشآت وأسعار الباقات المتاحة من الخادم لتعبئة القوائم
        /// </summary>
        private async Task LoadLookupsAsync()
        {
            IsLoading = true;                                          // تفعيل مؤشر التحميل
            try
            {
                // 1. جلب المنشآت الطبية
                var (facOk, facilities, _) = await _facilityService.GetAllFacilitiesAsync(); // طلب جميع المنشآت من الباك إند
                if (facOk && facilities != null)
                {
                    FacilitiesList.Clear();                            // تفريغ القائمة الأساسية
                    FilteredFacilities.Clear();                        // تفريغ قائمة البحث
                    foreach (var f in facilities)
                    {
                        if (f.FacilityId == 1) continue;               // استثناء منشأة المنصة رقم 1 من قائمة الاشتراكات
                        FacilitiesList.Add(f);                         // إضافة المنشأة للقائمة الأساسية
                        FilteredFacilities.Add(f);                     // إضافتها لقائمة العرض الأولية
                    }
                }

                // 2. جلب أسعار الباقات
                var (priceOk, prices, _) = await _subscriptionService.GetPlanPricesAsync(); // طلب أسعار الباقات المتاحة
                if (priceOk && prices != null)
                {
                    PlanPricesList.Clear();                            // تفريغ القائمة السابقة
                    foreach (var p in prices)
                        PlanPricesList.Add(p);                         // إضافة كل باقة وسعرها للقائمة
                }
            }
            finally
            {
                IsLoading = false;                                     // إيقاف مؤشر التحميل في جميع الحالات
            }
        }

        /// <summary>
        /// تصفية المنشآت محلياً حسب نص البحث وفتح القائمة المنسدلة تلقائياً
        /// </summary>
        private void FilterFacilities()
        {
            FilteredFacilities.Clear();                                // تفريغ نتائج البحث السابقة

            var matches = string.IsNullOrWhiteSpace(FacilitySearchText) // التحقق مما إذا كان مربع البحث فارغاً
                ? FacilitiesList                                       // إظهار جميع المنشآت عند الفراغ
                : FacilitiesList.Where(f =>                            // البحث بالاسم بدون حساسية لحالة الأحرف
                    f.FacilityName?.Contains(FacilitySearchText.Trim(), StringComparison.OrdinalIgnoreCase) ?? false);

            foreach (var item in matches)
                FilteredFacilities.Add(item);                          // إضافة المنشآت المطابقة لقائمة النتائج

            IsFacilityPopupOpen = FilteredFacilities.Count > 0 && !string.IsNullOrWhiteSpace(FacilitySearchText); // فتح القائمة عند وجود نتائج ونص بحث
        }

        /// <summary>
        /// التحقق من المدخلات وإرسال طلب تفعيل الاشتراك إلى FastAPI
        /// </summary>
        private async Task ExecuteSaveAsync(object? parameter)
        {
            if (SelectedFacility == null)                              // التأكد من اختيار منشأة من نتائج البحث
            {
                MessageBox.Show("يرجى البحث واختيار المنشأة الطبية من القائمة.", "تنبيه", MessageBoxButton.OK, MessageBoxImage.Warning); // تنبيه المستخدم
                return;                                                // إيقاف الحفظ
            }

            if (SelectedPlanPriceId <= 0)                              // التأكد من اختيار الباقة ودورة الفوترة
            {
                MessageBox.Show("يرجى اختيار الباقة ودورة الفوترة.", "تنبيه", MessageBoxButton.OK, MessageBoxImage.Warning); // تنبيه المستخدم
                return;                                                // إيقاف الحفظ
            }

            IsLoading = true;                                          // تفعيل مؤشر التحميل أثناء الإرسال
            try
            {
                var model = new SubscriptionCreateModel                // تجهيز بيانات إنشاء الاشتراك
                {
                    FacilityId = SelectedFacility.FacilityId,          // رقم المنشأة المختارة
                    PlanPriceId = SelectedPlanPriceId,                 // معرّف السعر والدورة المختارة
                    SubscriptionStartDate = StartDate ?? DateTime.Now, // تاريخ بداية الاشتراك
                    Notes = string.IsNullOrWhiteSpace(Notes) ? "تفعيل اشتراك جديد" : Notes.Trim() // الملاحظات المسجلة في سجل التغييرات
                };

                var (success, createdData, error) = await _subscriptionService.CreateSubscriptionAsync(model); // إرسال طلب POST لتفعيل الاشتراك
                if (success && createdData != null)
                {
                    CreatedSubscription = createdData;                 // حفظ النتيجة لإضافتها محلياً في جدول الاشتراكات
                    MessageBox.Show("تم تفعيل الاشتراك بنجاح.", "نجاح", MessageBoxButton.OK, MessageBoxImage.Information); // رسالة نجاح
                    CloseWindow(parameter, true);                      // إغلاق النافذة وإرجاع true
                }
                else
                {
                    MessageBox.Show(error ?? "تعذر تفعيل الاشتراك.", "خطأ", MessageBoxButton.OK, MessageBoxImage.Error); // عرض رسالة الخطأ
                }
            }
            finally
            {
                IsLoading = false;                                     // إعادة تفعيل الأزرار في جميع الحالات
            }
        }

        /// <summary>
        /// إغلاق النافذة الحالية وإرجاع نتيجة الحوار
        /// </summary>
        private static void CloseWindow(object? parameter, bool dialogResult)
        {
            if (parameter is Window window)                            // التحقق أن المعامل الممرر هو نافذة Window
            {
                window.DialogResult = dialogResult;                    // تعيين نتيجة النافذة (true للحفظ أو false للإلغاء)
                window.Close();                                        // إغلاق النافذة
            }
        }
    }
}