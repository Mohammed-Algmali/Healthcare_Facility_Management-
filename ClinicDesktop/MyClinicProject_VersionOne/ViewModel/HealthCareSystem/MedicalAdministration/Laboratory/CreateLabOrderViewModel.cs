using System;                                                        // استيراد الأنواع الأساسية
using System.Collections.Generic;                                    // استيراد القوائم العامة
using System.Collections.ObjectModel;                                // استيراد المجموعات المراقبة للربط في الواجهة
using System.Linq;                                                   // استيراد استعلامات LINQ للبحث والتصفية
using System.Threading.Tasks;                                        // استيراد المهام غير المتزامنة
using System.Windows;                                                // استيراد Window و MessageBox

namespace MyClinicProject_VersionOne.ViewModel.HealthCareSystem.MedicalAdministration.Laboratory // مساحة أسماء ViewModel المختبر
{
    /// <summary>
    /// عنصر التحليل الفردي داخل القسم يدعم CheckBox
    /// </summary>
    public class SelectableComponentItem : ViewModelBase             // كلاس عنصر التحليل القابل للاختيار
    {
        private readonly Action _onChanged;                          // دالة تُستدعى عند تغيير الاختيار

        public int ParentTestId { get; set; }                        // معرف القسم الرئيسي (tbLabTests)
        public int ComponentId { get; set; }                         // معرف التحليل الفردي (tbLabTestComponents)
        public string ComponentName { get; set; } = string.Empty;    // اسم التحليل الفردي
        public string ComponentCode { get; set; } = string.Empty;    // كود التحليل (مثل FBS)

        private bool _isSelected;                                    // حالة CheckBox الداخلية
        public bool IsSelected                                       // خاصية حالة التحديد المرتبطة بالواجهة
        {
            get => _isSelected;                                      // إرجاع حالة التحديد
            set                                                      // تعيين حالة التحديد
            {
                if (_isSelected == value) return;                    // تجاهل إذا لم تتغير القيمة
                _isSelected = value;                                 // تحديث القيمة
                OnPropertyChanged();                                 // إشعار الواجهة
                _onChanged?.Invoke();                                // تحديث السلة والعداد
            }
        }

        public SelectableComponentItem(int testId, int compId, string name, string code, Action onChanged) // مشيد عنصر التحليل
        {
            ParentTestId = testId;                                   // إسناد رقم القسم
            ComponentId = compId;                                    // إسناد رقم التحليل الفردي
            ComponentName = name;                                    // إسناد الاسم
            ComponentCode = code;                                    // إسناد الكود
            _onChanged = onChanged;                                  // إسناد دالة التحديث
        }
    }

    /// <summary>
    /// مجموعة قسم التحاليل القابلة للفتح والطي (Expander)
    /// </summary>
    public class LabTestGroupItem : ViewModelBase                    // كلاس مجموعة القسم المخبري
    {
        public int TestId { get; set; }                              // معرف القسم
        public string TestCode { get; set; } = string.Empty;         // كود القسم (BIO-01)
        public string TestName { get; set; } = string.Empty;         // اسم القسم
        public ObservableCollection<SelectableComponentItem> Components { get; set; } = new(); // التحاليل داخل القسم

        private bool _isExpanded;                                    // حالة فتح أو إغلاق الـ Expander
        public bool IsExpanded                                       // خاصية حالة التوسيع المرتبطة بالـ XAML
        {
            get => _isExpanded;                                      // إرجاع حالة التوسيع
            set { _isExpanded = value; OnPropertyChanged(); }        // تحديث حالة التوسيع وإشعار الواجهة
        }
    }

    /// <summary>
    /// فيومودل نافذة طلب التحاليل الفردية من داخل الأقسام (مربوط بـ LabService)
    /// </summary>
    public class CreateLabOrderViewModel : ViewModelBase             // كلاس ViewModel شاشة طلب التحاليل
    {
        private readonly LabService _labService = new LabService();  // خدمة المختبر للاتصال بالـ API
        private readonly int _visitId;                               // معرف الزيارة الطبية الحالية
        private List<LabTestGroupItem> _allGroups = new();           // المصدر الكامل للأقسام ومكوناتها

        public string VisitHeaderText { get; }                       // العنوان الفرعي للزيارة في الواجهة
        public LabOrderModel? CreatedOrder { get; private set; }     // حفظ الطلب المنشأ بعد نجاح الإرسال

        public ObservableCollection<LabTestGroupItem> FilteredGroups { get; } = new(); // الأقسام المعروضة بعد البحث
        public ObservableCollection<SelectableComponentItem> SelectedComponents { get; } = new(); // التحاليل المختارة في السلة

        private string _selectedCountText = "0 تحاليل";            // نص عداد المختارة
        public string SelectedCountText                               // خاصية نص العداد المرتبطة بالواجهة
        {
            get => _selectedCountText;                               // إرجاع نص العداد
            set { _selectedCountText = value; OnPropertyChanged(); } // تحديث العداد وإشعار الواجهة
        }

        private string _searchText = string.Empty;                   // نص البحث المباشر
        public string SearchText                                     // خاصية نص البحث المرتبطة بالواجهة
        {
            get => _searchText;                                      // إرجاع نص البحث
            set { _searchText = value; OnPropertyChanged(); ApplyFilter(); } // فلترة فورية مع فتح الأقسام المطابقة
        }

        private string _description = string.Empty;                  // ملاحظات الطبيب للمخبري
        public string Description                                    // خاصية الملاحظات المرتبطة بالواجهة
        {
            get => _description;                                     // إرجاع الملاحظات
            set { _description = value; OnPropertyChanged(); }       // تحديث الملاحظات وإشعار الواجهة
        }

        private bool _isLoading;                                     // مؤشر التحميل أثناء الاتصال بالخادم
        public bool IsLoading                                        // خاصية حالة التحميل
        {
            get => _isLoading;                                       // إرجاع حالة التحميل
            set { _isLoading = value; OnPropertyChanged(); }         // تحديث حالة التحميل
        }

        public RelayCommand RemoveComponentCommand { get; }          // أمر حذف تحليل من السلة
        public RelayCommand SaveOrderCommand { get; }                // أمر إرسال الطلب
        public RelayCommand CancelCommand { get; }                   // أمر إغلاق النافذة

        public CreateLabOrderViewModel() : this(1)                   // مشيد افتراضي للتجربة أو مصمم XAML
        {
        }

        public CreateLabOrderViewModel(int visitId)                  // مشيد استقبال رقم الزيارة الحقيقي
        {
            _visitId = visitId;                                      // حفظ رقم الزيارة
            VisitHeaderText = $"زيارة رقم #{visitId} — اختر التحاليل المطلوبة من داخل كل قسم"; // تجهيز نص ترويسة الزيارة

            RemoveComponentCommand = new RelayCommand(p =>           // ربط أمر إزالة التحليل من السلة
            {
                if (p is SelectableComponentItem item)               // التحقق من نوع العنصر
                    item.IsSelected = false;                         // إلغاء CheckBox يزيله من السلة تلقائياً
            });

            SaveOrderCommand = new RelayCommand(async p => await SaveOrderAsync(p as Window)); // ربط أمر الحفظ الحقيقي بالخادم
            CancelCommand = new RelayCommand(p => { if (p is Window win) win.DialogResult = false; }); // إغلاق بدون حفظ

            _ = LoadLabTestsAsync();                                 // جلب الأقسام والتحاليل الحقيقية من الخادم
        }

        /// <summary>
        /// جلب أقسام ومكونات التحاليل الحقيقية من الخادم عبر LabService
        /// </summary>
        private async Task LoadLabTestsAsync()                       // دالة تحميل الكتالوج من الـ API
        {
            IsLoading = true;                                        // تفعيل مؤشر التحميل
            var (success, tests, errorMessage) = await _labService.GetAllLabTestsAsync(); // جلب الكتالوج عبر BaseService
            IsLoading = false;                                       // إيقاف مؤشر التحميل

            if (!success || tests == null)                           // التحقق من فشل الطلب أو خلو البيانات
            {
                MessageBox.Show($"تعذر تحميل التحاليل من الخادم: {errorMessage}", "خطأ", MessageBoxButton.OK, MessageBoxImage.Error); // عرض الخطأ
                return;                                              // إيقاف التنفيذ
            }

            _allGroups.Clear();                                      // تفريغ القائمة السابقة

            for (int i = 0; i < tests.Count; i++)                    // المرور على جميع الأقسام العائدة من الخادم
            {
                var test = tests[i];                                 // أخذ القسم الحالي
                var group = new LabTestGroupItem                     // إنشاء مجموعة القسم للواجهة
                {
                    TestId = test.LabTestId,                         // نسخ رقم القسم
                    TestCode = test.TestCode ?? string.Empty,        // نسخ كود القسم
                    TestName = test.TestName,                        // نسخ اسم القسم
                    IsExpanded = (i == 0)                            // فتح أول قسم فقط افتراضياً
                };

                foreach (var comp in test.Components)                // المرور على التحاليل الفردية داخل القسم
                {
                    group.Components.Add(new SelectableComponentItem( // إضافة التحليل القابل للاختيار
                        test.LabTestId,                              // رقم القسم الأب
                        comp.LabTestComponentId,                     // رقم التحليل الفردي
                        comp.ComponentName,                          // اسم التحليل
                        comp.ComponentCode ?? string.Empty,          // كود التحليل
                        SyncSelected));                              // تمرير دالة تحديث السلة
                }

                _allGroups.Add(group);                               // إضافة القسم إلى المصدر الكامل
            }

            ApplyFilter();                                           // عرض البيانات في الواجهة
        }

        /// <summary>
        /// تصفية التحاليل داخل الأقسام مع فتح الأقسام المطابقة للبحث تلقائياً
        /// </summary>
        private void ApplyFilter()                                   // دالة البحث والتصفية
        {
            FilteredGroups.Clear();                                  // تفريغ المعروض
            string term = SearchText?.Trim() ?? string.Empty;        // تنظيف نص البحث

            foreach (var group in _allGroups)                        // المرور على كل قسم
            {
                if (string.IsNullOrEmpty(term))                      // في حال عدم وجود نص بحث
                {
                    FilteredGroups.Add(group);                       // عرض القسم كما هو
                }
                else                                                 // في حال وجود نص بحث
                {
                    var matchingComps = group.Components.Where(c =>  // تصفية التحاليل المطابقة للاسم أو الكود
                        c.ComponentName.Contains(term, StringComparison.OrdinalIgnoreCase) || // مطابقة الاسم
                        c.ComponentCode.Contains(term, StringComparison.OrdinalIgnoreCase)).ToList(); // مطابقة الكود

                    if (matchingComps.Any())                         // إذا وجدت تحاليل مطابقة داخل القسم
                    {
                        var filteredGroup = new LabTestGroupItem     // إنشاء مجموعة مؤقتة للعرض
                        {
                            TestId = group.TestId,                   // نسخ رقم القسم
                            TestCode = group.TestCode,               // نسخ كود القسم
                            TestName = group.TestName,               // نسخ اسم القسم
                            IsExpanded = true,                       // فتح القسم تلقائياً لعرض نتائج البحث
                            Components = new ObservableCollection<SelectableComponentItem>(matchingComps) // إسناد النتائج المطابقة
                        };
                        FilteredGroups.Add(filteredGroup);           // إضافة القسم للقائمة المعروضة
                    }
                }
            }
        }

        /// <summary>
        /// تحديث سلة المختارة والعداد فور تحديد أو إلغاء أي CheckBox
        /// </summary>
        private void SyncSelected()                                  // دالة مزامنة السلة
        {
            SelectedComponents.Clear();                              // تفريغ السلة
            foreach (var comp in _allGroups.SelectMany(g => g.Components).Where(c => c.IsSelected)) // جلب المحدد فقط
                SelectedComponents.Add(comp);                        // إضافة التحليل للسلة

            SelectedCountText = $"{SelectedComponents.Count} تحاليل"; // تحديث شارة العدد
        }

        /// <summary>
        /// إرسال طلب التحاليل الفعلي إلى الخادم وحفظه في قاعدة البيانات
        /// </summary>
        private async Task SaveOrderAsync(Window? win)               // دالة إرسال الطلب للـ API
        {
            if (IsLoading) return;                                   // منع التكرار أثناء الإرسال

            if (!SelectedComponents.Any())                           // التحقق من اختيار تحليل واحد على الأقل
            {
                MessageBox.Show("يرجى تحديد تحليل واحد على الأقل.", "تنبيه", MessageBoxButton.OK, MessageBoxImage.Warning); // تنبيه الطبيب
                return;                                              // إيقاف الإرسال
            }

            IsLoading = true;                                        // تفعيل مؤشر التحميل
            var request = new LabOrderCreateRequest                  // تجهيز طلب الإرسال المطابق لـ FastAPI
            {
                VisitId = _visitId,                                  // تمرير رقم الزيارة
                Description = string.IsNullOrWhiteSpace(Description) ? null : Description.Trim(), // تمرير الملاحظات السريرية
                ComponentIds = SelectedComponents.Select(c => c.ComponentId).ToList() // تمرير أرقام التحاليل الفردية
            };

            var (success, createdOrder, errorMessage) = await _labService.CreateLabOrderAsync(request); // استدعاء الخدمة
            IsLoading = false;                                       // إيقاف مؤشر التحميل

            if (!success || createdOrder == null)                    // التحقق من فشل الإرسال
            {
                MessageBox.Show($"تعذر إرسال طلب التحاليل: {errorMessage}", "خطأ", MessageBoxButton.OK, MessageBoxImage.Error); // عرض الخطأ
                return;                                              // إيقاف التنفيذ
            }

            CreatedOrder = createdOrder;                             // حفظ الطلب المنشأ
            MessageBox.Show($"تم إرسال طلب التحاليل رقم #{CreatedOrder.LabOrderId} بنجاح.", "نجاح", MessageBoxButton.OK, MessageBoxImage.Information); // تأكيد النجاح
            if (win != null) win.DialogResult = true;                // إغلاق النافذة بنجاح
        }
    }
}