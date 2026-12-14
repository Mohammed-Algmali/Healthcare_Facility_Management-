using System;                                                        // استيراد الأنواع الأساسية
using System.Collections.ObjectModel;                                // استيراد المجموعات المراقبة للربط في الواجهة
using System.Linq;                                                   // استيراد استعلامات LINQ للتجميع
using System.Windows;                                                // استيراد Window و FrameworkElement
using System.Windows.Controls;

namespace MyClinicProject_VersionOne.ViewModel.HealthCareSystem.MedicalAdministration.Laboratory
{
    /// <summary>
    /// صف نتيجة تحليل واحد داخل تقرير المختبر النهائي
    /// </summary>
    public class LabReportResultRow                                  // كلاس يمثل سطر نتيجة في التقرير
    {
        public string ComponentName { get; set; } = string.Empty;    // اسم التحليل الفردي
        public string ComponentCode { get; set; } = string.Empty;    // رمز التحليل المختصر
        public string ResultValue { get; set; } = string.Empty;      // القيمة المسجلة للنتيجة
        public string Unit { get; set; } = string.Empty;             // وحدة القياس
        public string ReferenceRange { get; set; } = string.Empty;   // المجال الطبيعي
        public string ResultStatus { get; set; } = string.Empty;     // حالة النتيجة (Normal / High / Low)
        public string StatusColor { get; set; } = "#059669";         // لون شارة الحالة
        public string ResultDateText { get; set; } = string.Empty;   // تاريخ اعتماد النتيجة
    }

    /// <summary>
    /// مجموعة نتائج تابعة لقسم مخبري واحد داخل التقرير
    /// </summary>
    public class LabReportGroup                                      // كلاس تجميع النتائج حسب القسم
    {
        public string TestName { get; set; } = string.Empty;         // اسم القسم المخبري
        public ObservableCollection<LabReportResultRow> Items { get; set; } = new(); // قائمة تحاليل القسم
    }

    /// <summary>
    /// ViewModel نافذة عرض وطباعة تقرير نتائج التحاليل المخبرية للطبيب والمريض
    /// </summary>
    public class ViewLabResultViewModel : ViewModelBase              // وراثة ViewModelBase
    {
        public int LabOrderId { get; }                               // رقم طلب المختبر
        public string PatientName { get; }                           // اسم المريض
        public string RecordNum { get; }                             // رقم الملف الطبي
        public string DoctorName { get; }                            // اسم الطبيب المعالج
        public string OrderDateText { get; }                         // تاريخ الطلب منسقاً
        public string OrderStatus { get; }                           // حالة الطلب النهائية
        public string OrderNotes { get; }                            // الملاحظات السريرية

        public ObservableCollection<LabReportGroup> ReportGroups { get; } = new(); // الأقسام المجمعة للعرض في التقرير

        public RelayCommand PrintReportCommand { get; }              // أمر طباعة التقرير
        public RelayCommand CloseCommand { get; }                    // أمر إغلاق النافذة

        public ViewLabResultViewModel(LabOrderModel order)           // مشيد استقبال بيانات الطلب المكتمل
        {
            LabOrderId = order.LabOrderId;                           // حفظ رقم الطلب
            PatientName = order.PatientName ?? string.Empty;         // حفظ اسم المريض
            RecordNum = order.RecordNum ?? string.Empty;             // حفظ رقم الملف
            DoctorName = order.DoctorName ?? string.Empty;           // حفظ اسم الطبيب
            OrderDateText = order.OrderDate.ToString("yyyy-MM-dd HH:mm"); // تنسيق تاريخ الطلب
            OrderStatus = order.OrderStatus ?? "Completed";          // حفظ حالة الطلب
            OrderNotes = string.IsNullOrWhiteSpace(order.Description) ? "لا توجد ملاحظات" : order.Description!; // حفظ الملاحظات

            BuildReportGroups(order);                                // بناء مجموعات التقرير حسب الأقسام

            PrintReportCommand = new RelayCommand(PrintReport);      // ربط أمر الطباعة
            CloseCommand = new RelayCommand(p => { if (p is Window win) win.Close(); }); // ربط أمر الإغلاق
        }

        /// <summary>
        /// تجميع نتائج التحاليل حسب القسم وتحديد لون كل حالة
        /// </summary>
        private void BuildReportGroups(LabOrderModel order)          // دالة تنظيم التقرير
        {
            var grouped = order.Items                                // تجميع العناصر حسب اسم القسم
                .GroupBy(i => string.IsNullOrWhiteSpace(i.TestName) ? "تحاليل عامة" : i.TestName!); // تحديد اسم القسم

            foreach (var grp in grouped)                             // المرور على كل قسم
            {
                var reportGroup = new LabReportGroup                 // إنشاء مجموعة قسم للتقرير
                {
                    TestName = grp.Key                               // إسناد اسم القسم
                };

                foreach (var item in grp)                            // المرور على كل تحليل داخل القسم
                {
                    var res = item.Results?.FirstOrDefault();        // جلب النتيجة المعتمدة
                    string status = res?.ResultStatus ?? "Pending";  // استخراج حالة النتيجة
                    string color = status.ToLowerInvariant() switch  // اختيار اللون المناسب للحالة
                    {
                        "high" => "#DC2626",                         // أحمر للقيم المرتفعة
                        "low" => "#D97706",                          // برتقالي للقيم المنخفضة
                        "normal" => "#059669",                       // أخضر للقيم الطبيعية
                        _ => "#64748B"                               // رمادي لبقية الحالات
                    };

                    reportGroup.Items.Add(new LabReportResultRow     // إضافة سطر النتيجة للتقرير
                    {
                        ComponentName = item.ComponentName ?? "تحليل", // اسم التحليل
                        ComponentCode = item.ComponentCode ?? string.Empty, // رمز التحليل
                        ResultValue = res?.ResultValue ?? "—",       // قيمة النتيجة
                        Unit = res?.Unit ?? item.Unit ?? string.Empty, // وحدة القياس
                        ReferenceRange = res?.ReferenceRange ?? item.DefaultReferenceRange ?? string.Empty, // المجال الطبيعي
                        ResultStatus = status,                       // نص الحالة
                        StatusColor = color,                         // لون الشارة
                        ResultDateText = res != null ? res.ResultDate.ToString("yyyy-MM-dd HH:mm") : "—" // تاريخ الاعتماد
                    });
                }

                ReportGroups.Add(reportGroup);                       // إضافة القسم للتقرير
            }
        }

        /// <summary>
        /// طباعة بطاقة التقرير عبر نافذة الطباعة القياسية في ويندوز
        /// </summary>
        private void PrintReport(object? parameter)                  // دالة طباعة التقرير
        {
            if (parameter is not FrameworkElement printableArea) return; // التأكد من تمرير عنصر التقرير القابل للطباعة

            var dialog = new PrintDialog();                          // إنشاء نافذة اختيار الطابعة
            if (dialog.ShowDialog() == true)                         // إذا وافق المستخدم على الطباعة
            {
                dialog.PrintVisual(printableArea, $"تقرير مختبر رقم #{LabOrderId}"); // طباعة التقرير مباشرة
            }
        }
    }
}