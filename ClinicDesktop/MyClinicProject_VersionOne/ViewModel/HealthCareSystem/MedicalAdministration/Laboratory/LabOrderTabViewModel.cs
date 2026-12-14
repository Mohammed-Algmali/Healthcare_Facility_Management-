using System;                                                        // استيراد الأنواع الأساسية
using System.Collections.Generic;                                    // استيراد القوائم العامة
using System.Collections.ObjectModel;                                // استيراد المجموعات المراقبة للربط في الواجهة
using System.Linq;                                                   // استيراد استعلامات LINQ للتصفية والعد
using System.Threading.Tasks;                                        // استيراد المهام غير المتزامنة
using System.Windows;

namespace MyClinicProject_VersionOne.ViewModel.HealthCareSystem.MedicalAdministration.Laboratory
{
    /// <summary>
    /// عنصر عرض لصف واحد داخل جدول طلبات المختبر مع خصائص مساعدة للواجهة
    /// </summary>
    public class LabOrderQueueItem                                   // كلاس تمثيل صف طلب المختبر
    {
        public LabOrderModel Order { get; set; } = new();            // الكائن الأصلي للطلب العائد من الخادم

        public int LabOrderId => Order.LabOrderId;                   // رقم الطلب للعرض
        public string PatientName => Order.PatientName;              // اسم المريض
        public string RecordNum => Order.RecordNum;                  // رقم الملف الطبي
        public string DoctorName => Order.DoctorName;                // اسم الطبيب المعالج
        public DateTime OrderDate => Order.OrderDate;                // تاريخ ووقت الطلب
        public string OrderStatus => Order.OrderStatus;              // حالة الطلب الحالية

        public string TestsSummary                                   // ملخص التحاليل المطلوبة للعرض في الجدول
        {
            get                                                      // بناء النص المختصر للتحاليل
            {
                if (Order.Items == null || Order.Items.Count == 0)   // التحقق من وجود عناصر
                    return "لا توجد تحاليل";                         // نص احتياطي عند الفراغ

                var codes = Order.Items                              // استخراج رموز التحاليل
                    .Select(i => string.IsNullOrWhiteSpace(i.ComponentCode) ? i.ComponentName : i.ComponentCode) // تفضيل الكود المختصر
                    .ToList();                                       // تحويل للقائمة

                return $"{Order.Items.Count} تحاليل ({string.Join(", ", codes)})"; // إرجاع العدد والرموز
            }
        }

        public bool CanCollectSample => string.Equals(OrderStatus, "Pending", StringComparison.OrdinalIgnoreCase); // إظهار زر سحب العينة عند الانتظار فقط
        public bool CanEnterResults => !string.Equals(OrderStatus, "Completed", StringComparison.OrdinalIgnoreCase); // إظهار زر إدخال النتائج قبل الاكتمال
        public bool CanViewResults => string.Equals(OrderStatus, "Completed", StringComparison.OrdinalIgnoreCase); // إظهار زر عرض التقرير عند الاكتمال فقط
    }

    /// <summary>
    /// ViewModel شاشة قائمة طلبات المختبر لفني المختبر والمرتبطة بـ LabService
    /// </summary>
    public class LabOrdersTabViewModel : ViewModelBase             // وراثة ViewModelBase لإشعار الواجهة
    {
        private readonly LabService _labService = new LabService();  // خدمة المختبر للاتصال بالخادم
        private List<LabOrderQueueItem> _allOrders = new();          // القائمة المرجعية الكاملة لجميع الطلبات

        public ObservableCollection<LabOrderQueueItem> FilteredOrders { get; } = new(); // الطلبات المعروضة في الجدول بعد التصفية

        private string _searchText = string.Empty;                   // حقل نص البحث
        public string SearchText                                     // خاصية نص البحث المرتبطة بالواجهة
        {
            get => _searchText;                                      // إرجاع نص البحث
            set { _searchText = value; OnPropertyChanged(); ApplyFilter(); } // تصفية فورية عند الكتابة
        }

        private string _selectedStatusFilter = "All";                // فلتر الحالة المحدد حالياً
        public string SelectedStatusFilter                           // خاصية فلتر الحالة
        {
            get => _selectedStatusFilter;                            // إرجاع الفلتر الحالي
            set { _selectedStatusFilter = value; OnPropertyChanged(); ApplyFilter(); } // تطبيق الفلتر عند التغيير
        }

        private bool _isLoading;                                     // حقل مؤشر التحميل
        public bool IsLoading                                        // خاصية حالة التحميل
        {
            get => _isLoading;                                       // إرجاع حالة التحميل
            set { _isLoading = value; OnPropertyChanged(); }         // تحديث حالة التحميل
        }

        private int _totalCount;                                     // إجمالي عدد الطلبات
        public int TotalCount                                        // خاصية إجمالي الطلبات لبطاقة الإحصائيات
        {
            get => _totalCount;                                      // إرجاع الإجمالي
            set { _totalCount = value; OnPropertyChanged(); }        // تحديث الإجمالي
        }

        private int _pendingCount;                                   // عدد الطلبات قيد الانتظار
        public int PendingCount                                      // خاصية الطلبات قيد الانتظار
        {
            get => _pendingCount;                                    // إرجاع العدد
            set { _pendingCount = value; OnPropertyChanged(); }      // تحديث العدد
        }

        private int _collectedCount;                                 // عدد الطلبات المسحوبة عينتها
        public int CollectedCount                                    // خاصية العينات المسحوبة
        {
            get => _collectedCount;                                  // إرجاع العدد
            set { _collectedCount = value; OnPropertyChanged(); }    // تحديث العدد
        }

        private int _completedCount;                                 // عدد الطلبات المكتملة
        public int CompletedCount                                    // خاصية الطلبات المكتملة
        {
            get => _completedCount;                                  // إرجاع العدد
            set { _completedCount = value; OnPropertyChanged(); }    // تحديث العدد
        }

        public RelayCommand RefreshCommand { get; }                  // أمر تحديث القائمة من الخادم
        public RelayCommand FilterStatusCommand { get; }             // أمر تغيير فلتر الحالة من الأزرار
        public RelayCommand MarkSampleCollectedCommand { get; }      // أمر تأكيد سحب العينة
        public RelayCommand OpenEnterResultsCommand { get; }         // أمر فتح نافذة إدخال النتائج
        public RelayCommand OpenViewResultsCommand { get; }          // أمر فتح نافذة عرض التقرير

        public LabOrdersTabViewModel()                             // مشيد الـ ViewModel
        {
            RefreshCommand = new RelayCommand(async _ => await LoadOrdersAsync()); // ربط أمر التحديث
            FilterStatusCommand = new RelayCommand(p =>              // ربط أمر التصفية بالأزرار
            {
                if (p is string status) SelectedStatusFilter = status; // تعيين الحالة المختارة
            });
            MarkSampleCollectedCommand = new RelayCommand(async p => await MarkSampleCollectedAsync(p as LabOrderQueueItem)); // ربط أمر سحب العينة
            OpenEnterResultsCommand = new RelayCommand(OpenEnterResults); // ربط أمر فتح شاشة إدخال النتائج
            OpenViewResultsCommand = new RelayCommand(OpenViewResults); // ربط أمر فتح شاشة عرض التقرير

            _ = LoadOrdersAsync();                                   // تحميل الطلبات تلقائياً عند فتح الشاشة
        }

        /// <summary>
        /// جلب جميع طلبات المختبر الخاصة بالمنشأة من الخادم وتحديث الإحصائيات
        /// </summary>
        public async Task LoadOrdersAsync()                          // دالة تحميل الطلبات من الـ API
        {
            IsLoading = true;                                        // تفعيل مؤشر التحميل
            var (success, orders, errorMessage) = await _labService.GetAllLabOrdersAsync(); // استدعاء الخدمة
            IsLoading = false;                                       // إيقاف مؤشر التحميل

            if (!success || orders == null)                          // التحقق من فشل الطلب
            {
                MessageBox.Show($"تعذر جلب طلبات المختبر: {errorMessage}", "خطأ", MessageBoxButton.OK, MessageBoxImage.Error); // عرض الخطأ
                return;                                              // إيقاف التنفيذ
            }

            _allOrders = orders                                      // تحويل الطلبات إلى عناصر عرض
                .Select(o => new LabOrderQueueItem { Order = o })    // تغليف كل طلب
                .ToList();                                           // تحويل للقائمة

            TotalCount = _allOrders.Count;                           // تحديث إجمالي الطلبات
            PendingCount = _allOrders.Count(o => string.Equals(o.OrderStatus, "Pending", StringComparison.OrdinalIgnoreCase)); // عد طلبات الانتظار
            CollectedCount = _allOrders.Count(o => string.Equals(o.OrderStatus, "Sample Collected", StringComparison.OrdinalIgnoreCase)); // عد العينات المسحوبة
            CompletedCount = _allOrders.Count(o => string.Equals(o.OrderStatus, "Completed", StringComparison.OrdinalIgnoreCase)); // عد المكتملة

            ApplyFilter();                                           // تطبيق البحث والفلتر وعرض الجدول
        }

        /// <summary>
        /// تصفية الطلبات المعروضة حسب نص البحث والحالة المختارة
        /// </summary>
        private void ApplyFilter()                                   // دالة تصفية الجدول
        {
            FilteredOrders.Clear();                                  // تفريغ المعروض حالياً
            string term = SearchText?.Trim() ?? string.Empty;        // تنظيف نص البحث

            var query = _allOrders.AsEnumerable();                   // بدء الاستعلام من المصدر الكامل

            if (!string.Equals(SelectedStatusFilter, "All", StringComparison.OrdinalIgnoreCase)) // تطبيق فلتر الحالة إذا لم يكن الكل
            {
                query = query.Where(o => string.Equals(o.OrderStatus, SelectedStatusFilter, StringComparison.OrdinalIgnoreCase)); // مطابقة الحالة
            }

            if (!string.IsNullOrEmpty(term))                         // تطبيق فلتر البحث النصي إذا وجد
            {
                query = query.Where(o =>                             // مطابقة الاسم أو رقم الملف أو رقم الطلب
                    o.PatientName.Contains(term, StringComparison.OrdinalIgnoreCase) || // مطابقة اسم المريض
                    o.RecordNum.Contains(term, StringComparison.OrdinalIgnoreCase) || // مطابقة رقم الملف
                    o.LabOrderId.ToString().Contains(term));         // مطابقة رقم الطلب
            }

            foreach (var item in query)                              // إضافة النتائج المطابقة للجدول
                FilteredOrders.Add(item);                            // إضافة العنصر للعرض
        }

        /// <summary>
        /// تحديث حالة الطلب إلى "تم سحب العينة" في قاعدة البيانات
        /// </summary>
        private async Task MarkSampleCollectedAsync(LabOrderQueueItem? item) // دالة تأكيد سحب العينة
        {
            if (item == null || IsLoading) return;                   // التحقق من صحة العنصر وعدم وجود تحميل

            IsLoading = true;                                        // تفعيل مؤشر التحميل
            var (success, updatedOrder, errorMessage) = await _labService.UpdateLabOrderStatusAsync(item.LabOrderId, "Sample Collected"); // إرسال طلب التحديث
            IsLoading = false;                                       // إيقاف مؤشر التحميل

            if (!success || updatedOrder == null)                    // التحقق من فشل التحديث
            {
                MessageBox.Show($"تعذر تحديث حالة الطلب: {errorMessage}", "خطأ", MessageBoxButton.OK, MessageBoxImage.Error); // عرض الخطأ
                return;                                              // إيقاف التنفيذ
            }

            MessageBox.Show($"تم تأكيد سحب العينة للطلب #{item.LabOrderId}.", "نجاح", MessageBoxButton.OK, MessageBoxImage.Information); // تأكيد النجاح
            await LoadOrdersAsync();                                 // إعادة تحميل القائمة لتحديث الحالة والإحصائيات
        }

        /// <summary>
        /// فتح نافذة إدخال نتائج التحاليل للطلب المحدد
        /// </summary>
        /// <summary>
        /// فتح نافذة إدخال نتائج التحاليل للطلب المحدد وتحديث القائمة بعد الحفظ
        /// </summary>
        private async void OpenEnterResults(object? parameter)       // دالة فتح شاشة إدخال النتائج
        {
            if (parameter is not LabOrderQueueItem item) return;     // التحقق من العنصر الممرر

            var view = new EnterLabResultView();                     // إنشاء نافذة إدخال النتائج
            view.DataContext = new EnterLabResultViewModel(item.Order); // تمرير بيانات الطلب للـ ViewModel
            if (view.ShowDialog() == true)                           // عرض النافذة وانتظار الحفظ
            {
                await LoadOrdersAsync();                             // تحديث القائمة لتصبح حالة الطلب مكتملة
            }
        }

        /// </summary>
        private void OpenViewResults(object? parameter)              // دالة فتح شاشة التقرير
        {
            if (parameter is not LabOrderQueueItem item) return;     // التحقق من العنصر الممرر

            var view = new ViewLabResultView();                      // إنشاء نافذة التقرير
            view.DataContext = new ViewLabResultViewModel(item.Order); // تمرير بيانات الطلب المكتمل
            view.ShowDialog();                                       // عرض التقرير للطبيب أو الفني
        }
    }
}
