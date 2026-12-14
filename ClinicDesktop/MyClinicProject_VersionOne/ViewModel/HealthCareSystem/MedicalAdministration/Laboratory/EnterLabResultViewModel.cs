using System;                                                        // استيراد الأنواع الأساسية
using System.Collections.Generic;                                    // استيراد القوائم العامة
using System.Collections.ObjectModel;                                // استيراد المجموعات المراقبة للربط في الواجهة
using System.Globalization;                                          // استيراد CultureInfo لقراءة الأرقام العشرية بدقة
using System.Linq;                                                   // استيراد استعلامات LINQ
using System.Threading.Tasks;                                        // استيراد المهام غير المتزامنة
using System.Windows;

namespace MyClinicProject_VersionOne.ViewModel.HealthCareSystem.MedicalAdministration.Laboratory
{
    /// صف إدخال نتيجة لتحليل واحد مع تقييم فوري للحالة أمام فني المختبر
    /// </summary>
    public class LabResultEntryRow : ViewModelBase                   // كلاس يمثل صف تحليل في شاشة إدخال النتائج
    {
        public int LabOrderItemId { get; set; }                      // معرف عنصر الطلب في قاعدة البيانات
        public string ComponentName { get; set; } = string.Empty;    // اسم التحليل الفردي
        public string ComponentCode { get; set; } = string.Empty;    // رمز التحليل المختصر
        public string Unit { get; set; } = string.Empty;             // وحدة القياس
        public string ReferenceRange { get; set; } = string.Empty;   // المجال الطبيعي المرجعي

        private string _resultValue = string.Empty;                  // قيمة النتيجة المدخلة من الفني
        public string ResultValue                                    // خاصية قيمة النتيجة المرتبطة بمربع النص
        {
            get => _resultValue;                                     // إرجاع القيمة الحالية
            set                                                      // تحديث القيمة وإعادة تقييم الحالة فوراً
            {
                if (_resultValue == value) return;                   // تجاهل إذا لم تتغير القيمة
                _resultValue = value;                                // حفظ القيمة الجديدة
                OnPropertyChanged();                                 // إشعار الواجهة بتغيير القيمة
                EvaluatePreviewStatus();                             // تقييم الحالة (Normal / High / Low) فورياً
            }
        }

        private string _previewStatus = "Pending";                   // نص الحالة المبدئية قبل الحفظ
        public string PreviewStatus                                  // خاصية نص الحالة للعرض
        {
            get => _previewStatus;                                   // إرجاع نص الحالة
            set { _previewStatus = value; OnPropertyChanged(); }     // تحديث نص الحالة وإشعار الواجهة
        }

        private string _statusColor = "#64748B";                     // لون شارة الحالة الافتراضي (رمادي)
        public string StatusColor                                    // خاصية لون شارة الحالة المرتبطة بالواجهة
        {
            get => _statusColor;                                     // إرجاع كود اللون
            set { _statusColor = value; OnPropertyChanged(); }       // تحديث اللون وإشعار الواجهة
        }

        /// <summary>
        /// تقييم رقمي فوري للقيمة مقارنةً بالمجال الطبيعي (مثل 70 - 99) لعرض اللون مباشرة
        /// </summary>
        private void EvaluatePreviewStatus()                         // دالة التقييم الفوري للعرض فقط
        {
            if (string.IsNullOrWhiteSpace(ResultValue))              // التحقق من فراغ الإدخال
            {
                PreviewStatus = "Pending";                           // إعادة الحالة للانتظار
                StatusColor = "#64748B";                             // لون رمادي
                return;                                              // إنهاء التقييم
            }

            if (double.TryParse(ResultValue.Trim(), NumberStyles.Any, CultureInfo.InvariantCulture, out double val) && // محاولة قراءة القيمة كرقم
                !string.IsNullOrWhiteSpace(ReferenceRange))          // التحقق من وجود مجال طبيعي
            {
                var parts = ReferenceRange.Split(new[] { '-', '–' }, StringSplitOptions.RemoveEmptyEntries); // تقسيم المجال إلى حد أدنى وأقصى
                if (parts.Length == 2 &&
                    double.TryParse(parts[0].Trim(), NumberStyles.Any, CultureInfo.InvariantCulture, out double minVal) && // قراءة الحد الأدنى
                    double.TryParse(parts[1].Trim(), NumberStyles.Any, CultureInfo.InvariantCulture, out double maxVal))   // قراءة الحد الأقصى
                {
                    if (val < minVal)                                // إذا كانت القيمة أقل من الطبيعي
                    {
                        PreviewStatus = "Low";                       // تعيين الحالة منخفض
                        StatusColor = "#D97706";                     // لون برتقالي تحذيري
                        return;                                      // إنهاء التقييم
                    }
                    if (val > maxVal)                                // إذا كانت القيمة أعلى من الطبيعي
                    {
                        PreviewStatus = "High";                      // تعيين الحالة مرتفع
                        StatusColor = "#DC2626";                     // لون أحمر تنبيهي
                        return;                                      // إنهاء التقييم
                    }

                    PreviewStatus = "Normal";                        // القيمة ضمن المجال الطبيعي
                    StatusColor = "#059669";                         // لون أخضر
                    return;                                          // إنهاء التقييم
                }
            }

            PreviewStatus = "Normal";                                // الحالة الافتراضية للنصوص غير الرقمية
            StatusColor = "#059669";                                 // لون أخضر
        }
    }

    /// <summary>
    /// ViewModel نافذة إدخال واعتماد نتائج التحاليل المخبرية
    /// </summary>
    public class EnterLabResultViewModel : ViewModelBase             // وراثة ViewModelBase لإشعار الواجهة
    {
        private readonly LabService _labService = new LabService();  // خدمة المختبر للاتصال بالخادم
        private readonly LabOrderModel _order;                       // كائن الطلب المراد إدخال نتائجه

        public int LabOrderId => _order.LabOrderId;                  // رقم الطلب للعرض
        public string PatientName => _order.PatientName ?? string.Empty; // اسم المريض
        public string RecordNum => _order.RecordNum ?? string.Empty; // رقم الملف الطبي
        public string DoctorName => _order.DoctorName ?? string.Empty; // اسم الطبيب الطالب للفحص
        public string OrderNotes => string.IsNullOrWhiteSpace(_order.Description) ? "لا توجد ملاحظات" : _order.Description!; // ملاحظات الطبيب
        public LabOrderModel? UpdatedOrder { get; private set; }     // حفظ الطلب المحدث بعد اعتماد النتائج

        public ObservableCollection<LabResultEntryRow> ResultRows { get; } = new(); // قائمة صفوف التحاليل لإدخال قيمها

        private bool _isLoading;                                     // مؤشر التحميل أثناء الحفظ
        public bool IsLoading                                        // خاصية حالة التحميل
        {
            get => _isLoading;                                       // إرجاع حالة التحميل
            set { _isLoading = value; OnPropertyChanged(); }         // تحديث حالة التحميل
        }

        public RelayCommand SaveResultsCommand { get; }              // أمر اعتماد وحفظ النتائج
        public RelayCommand CancelCommand { get; }                   // أمر إلغاء وإغلاق النافذة

        public EnterLabResultViewModel(LabOrderModel order)          // مشيد استقبال بيانات الطلب
        {
            _order = order;                                          // حفظ مرجع الطلب

            foreach (var item in order.Items)                        // تعبئة صفوف الإدخال من عناصر الطلب
            {
                var existingResult = item.Results?.FirstOrDefault(); // جلب النتيجة السابقة إن وجدت
                ResultRows.Add(new LabResultEntryRow                 // إضافة صف إدخال جديد
                {
                    LabOrderItemId = item.LabOrderItemId,            // معرف عنصر الطلب
                    ComponentName = item.ComponentName ?? "تحليل",   // اسم التحليل
                    ComponentCode = item.ComponentCode ?? string.Empty, // رمز التحليل
                    Unit = item.Unit ?? string.Empty,                // وحدة القياس
                    ReferenceRange = item.DefaultReferenceRange ?? string.Empty, // المجال الطبيعي
                    ResultValue = existingResult?.ResultValue ?? string.Empty // تعبئة القيمة السابقة إن وجدت
                });
            }

            SaveResultsCommand = new RelayCommand(async p => await SaveResultsAsync(p as Window)); // ربط أمر الحفظ بالخادم
            CancelCommand = new RelayCommand(p => { if (p is Window win) win.DialogResult = false; }); // ربط أمر الإلغاء
        }

        /// <summary>
        /// التحقق من إدخال جميع القيم وإرسالها للخادم ليتم تقييمها وحفظها رسمياً
        /// </summary>
        private async Task SaveResultsAsync(Window? win)             // دالة إرسال النتائج للـ API
        {
            if (IsLoading) return;                                   // منع النقر المتكرر أثناء الحفظ

            if (ResultRows.Any(r => string.IsNullOrWhiteSpace(r.ResultValue))) // التحقق من تعبئة كافة النتائج
            {
                MessageBox.Show("يرجى إدخال قيمة النتيجة لجميع التحاليل المطلوبة.", "تنبيه", MessageBoxButton.OK, MessageBoxImage.Warning); // تنبيه الفني
                return;                                              // إيقاف الإرسال
            }

            IsLoading = true;                                        // تفعيل مؤشر التحميل
            var request = new LabOrderResultsSubmitRequest           // تجهيز حزمة النتائج المرسلة للخادم
            {
                Results = ResultRows.Select(r => new LabResultItemCreateRequest // تحويل كل صف إلى كائن إرسال
                {
                    LabOrderItemId = r.LabOrderItemId,               // رقم عنصر الطلب
                    ResultValue = r.ResultValue.Trim(),              // قيمة النتيجة المدخلة
                    Unit = string.IsNullOrWhiteSpace(r.Unit) ? null : r.Unit, // وحدة القياس
                    ReferenceRange = string.IsNullOrWhiteSpace(r.ReferenceRange) ? null : r.ReferenceRange, // المجال الطبيعي
                    ResultStatus = null                              // ترك التقييم الرسمي للخادم تلقائياً
                }).ToList()                                          // تحويل للقائمة
            };

            var (success, updatedOrder, errorMessage) = await _labService.SubmitLabOrderResultsAsync(LabOrderId, request); // إرسال النتائج للخادم
            IsLoading = false;                                       // إيقاف مؤشر التحميل

            if (!success || updatedOrder == null)                    // التحقق من فشل الحفظ
            {
                MessageBox.Show($"تعذر حفظ النتائج: {errorMessage}", "خطأ", MessageBoxButton.OK, MessageBoxImage.Error); // عرض رسالة الخطأ
                return;                                              // إيقاف التنفيذ
            }

            UpdatedOrder = updatedOrder;                             // حفظ الطلب المكتمل
            MessageBox.Show($"تم اعتماد وحفظ نتائج الطلب #{LabOrderId} بنجاح.", "نجاح", MessageBoxButton.OK, MessageBoxImage.Information); // تأكيد الحفظ
            if (win != null) win.DialogResult = true;                // إغلاق النافذة بنجاح
        }
    }
}