using System;                                                        // استيراد الأنواع الأساسية مثل DateTime
using System.Collections.Generic;                                    // استيراد القوائم العامة List
using System.Collections.ObjectModel;                                // استيراد المجموعات المراقبة للربط في WPF
using System.ComponentModel;                                         // استيراد واجهة إشعار تغيير الخصائص
using System.Runtime.CompilerServices;                               // استيراد CallerMemberName لتمرير اسم الخاصية تلقائياً
using System.Text.Json.Serialization;

namespace MyClinicProject_VersionOne.Model.HealthCareSystem.MedicalAdministration.Laboratory
{
    // <summary>
    /// نموذج مكون الفحص المخبري الفردي العائد من الخادم
    /// </summary>
    public class LabTestComponentModel                               // تعريف كلاس مكون الفحص
    {
        [JsonPropertyName("lab_test_component_id")]                  // ربط المعرف الفريد لمكون الفحص
        public int LabTestComponentId { get; set; }                  // خاصية رقم مكون الفحص

        [JsonPropertyName("lab_test_id")]                            // ربط معرف القسم الرئيسي التابع له
        public int LabTestId { get; set; }                           // خاصية رقم الفحص الرئيسي

        [JsonPropertyName("component_name")]                         // ربط اسم التحليل الفردي
        public string ComponentName { get; set; } = string.Empty;    // خاصية اسم المكون

        [JsonPropertyName("component_code")]                         // ربط الرمز المختصر للتحليل
        public string? ComponentCode { get; set; }                   // خاصية رمز المكون

        [JsonPropertyName("unit")]                                   // ربط وحدة القياس المعيارية
        public string? Unit { get; set; }                            // خاصية وحدة القياس

        [JsonPropertyName("default_reference_range")]                // ربط المعدل الطبيعي القياسي
        public string? DefaultReferenceRange { get; set; }           // خاصية المجال الطبيعي
    }

    /// <summary>
    /// نموذج قسم أو فئة الفحوصات المخبرية مع قائمة مكوناته
    /// </summary>
    public class LabTestModel                                        // تعريف كلاس الفحص الرئيسي
    {
        [JsonPropertyName("lab_test_id")]                            // ربط المعرف الفريد للقسم
        public int LabTestId { get; set; }                           // خاصية رقم القسم

        [JsonPropertyName("test_name")]                              // ربط اسم القسم المخبري
        public string TestName { get; set; } = string.Empty;         // خاصية اسم القسم

        [JsonPropertyName("test_description")]                       // ربط وصف القسم
        public string? TestDescription { get; set; }                 // خاصية وصف القسم

        [JsonPropertyName("test_code")]                              // ربط رمز القسم المخبري
        public string? TestCode { get; set; }                        // خاصية رمز القسم

        [JsonPropertyName("components")]                             // ربط قائمة التحاليل الفردية التابعة للقسم
        public List<LabTestComponentModel> Components { get; set; } = new(); // تهيئة قائمة المكونات
    }

    /// <summary>
    /// نموذج إرسال طلب تحاليل جديد من الطبيب إلى الخادم
    /// </summary>
    public class LabOrderCreateRequest                               // تعريف كلاس طلب إنشاء فحص
    {
        [JsonPropertyName("visit_id")]                               // ربط رقم الزيارة الطبية
        public int VisitId { get; set; }                             // خاصية رقم الزيارة

        [JsonPropertyName("description")]                            // ربط الملاحظات السريرية للطلب
        public string? Description { get; set; }                     // خاصية الوصف أو الملاحظة

        [JsonPropertyName("component_ids")]                          // ربط قائمة أرقام التحاليل الفردية المختارة
        public List<int> ComponentIds { get; set; } = new();         // تهيئة قائمة أرقام المكونات
    }

    /// <summary>
    /// نموذج تحديث حالة طلب المختبر (مثل: تم سحب العينة)
    /// </summary>
    public class LabOrderStatusUpdateRequest                         // تعريف كلاس تحديث الحالة
    {
        [JsonPropertyName("order_status")]                           // ربط الحالة الجديدة للطلب
        public string OrderStatus { get; set; } = string.Empty;      // خاصية نص الحالة
    }

    /// <summary>
    /// نموذج نتيجة تحليل واحد لإرساله عند اعتماد النتائج
    /// </summary>
    public class LabResultItemCreateRequest                          // تعريف كلاس إدخال نتيجة مفردة
    {
        [JsonPropertyName("lab_order_item_id")]                      // ربط رقم عنصر الطلب
        public int LabOrderItemId { get; set; }                      // خاصية معرف عنصر الطلب

        [JsonPropertyName("result_value")]                           // ربط القيمة المقاسة للنتيجة
        public string ResultValue { get; set; } = string.Empty;      // خاصية قيمة النتيجة

        [JsonPropertyName("unit")]                                   // ربط وحدة القياس
        public string? Unit { get; set; }                            // خاصية الوحدة

        [JsonPropertyName("reference_range")]                        // ربط المجال الطبيعي المعتمد
        public string? ReferenceRange { get; set; }                  // خاصية المجال الطبيعي

        [JsonPropertyName("result_status")]                          // ربط حالة النتيجة الاختيارية (يقيمها الخادم تلقائياً)
        public string? ResultStatus { get; set; }                    // خاصية حالة النتيجة
    }

    /// <summary>
    /// نموذج إرسال حزمة نتائج الطلب دفعة واحدة إلى الخادم
    /// </summary>
    public class LabOrderResultsSubmitRequest                        // تعريف كلاس إرسال جميع النتائج
    {
        [JsonPropertyName("results")]                                // ربط قائمة النتائج المدخلة
        public List<LabResultItemCreateRequest> Results { get; set; } = new(); // تهيئة قائمة النتائج
    }

    /// <summary>
    /// نموذج نتيجة التحليل المحفوظة والعائدة من الخادم
    /// </summary>
    public class LabResultModel                                      // تعريف كلاس النتيجة المحفوظة
    {
        [JsonPropertyName("lab_result_id")]                          // ربط المعرف الفريد للنتيجة
        public int LabResultId { get; set; }                         // خاصية رقم النتيجة

        [JsonPropertyName("lab_order_item_id")]                      // ربط معرف عنصر الطلب المرتبط
        public int LabOrderItemId { get; set; }                      // خاصية رقم عنصر الطلب

        [JsonPropertyName("result_value")]                           // ربط قيمة النتيجة
        public string ResultValue { get; set; } = string.Empty;      // خاصية قيمة النتيجة

        [JsonPropertyName("unit")]                                   // ربط وحدة القياس
        public string? Unit { get; set; }                            // خاصية وحدة القياس

        [JsonPropertyName("reference_range")]                        // ربط المجال الطبيعي
        public string? ReferenceRange { get; set; }                  // خاصية المجال الطبيعي

        [JsonPropertyName("result_status")]                          // ربط تقييم النتيجة (Normal / High / Low)
        public string? ResultStatus { get; set; }                    // خاصية حالة النتيجة

        [JsonPropertyName("result_date")]                            // ربط تاريخ ووقت اعتماد النتيجة
        public DateTime ResultDate { get; set; }                     // خاصية تاريخ النتيجة

        [JsonPropertyName("verified_by")]                            // ربط رقم المستخدم أو الفني المعتمد للنتيجة
        public int? VerifiedBy { get; set; }                         // خاصية معرف المعتمد
    }

    /// <summary>
    /// نموذج عنصر تحليل واحد داخل طلب المختبر
    /// </summary>
    /// </summary>
    public class LabOrderItemModel                                   // تعريف كلاس عنصر الطلب
    {
        [JsonPropertyName("lab_order_item_id")]                      // ربط المعرف الفريد لعنصر الطلب
        public int LabOrderItemId { get; set; }                      // خاصية رقم عنصر الطلب

        [JsonPropertyName("lab_test_component_id")]                  // ربط معرف التحليل الفردي (قابل للـ null للطلبات القديمة)
        public int? LabTestComponentId { get; set; }                 // خاصية رقم المكون

        [JsonPropertyName("lab_test_id")]                            // ربط معرف القسم الرئيسي (قابل للـ null للطلبات القديمة)
        public int? LabTestId { get; set; }                          // خاصية رقم القسم

        [JsonPropertyName("test_name")]                              // ربط اسم القسم للعرض
        public string? TestName { get; set; }                        // خاصية اسم القسم

        [JsonPropertyName("component_name")]                         // ربط اسم التحليل الفردي للعرض
        public string? ComponentName { get; set; }                   // خاصية اسم التحليل

        [JsonPropertyName("component_code")]                         // ربط الرمز المختصر للتحليل
        public string? ComponentCode { get; set; }                   // خاصية رمز التحليل

        [JsonPropertyName("unit")]                                   // ربط وحدة القياس
        public string? Unit { get; set; }                            // خاصية الوحدة

        [JsonPropertyName("default_reference_range")]                // ربط المعدل الطبيعي الافتراضي
        public string? DefaultReferenceRange { get; set; }           // خاصية المجال الطبيعي

        [JsonPropertyName("order_status")]                           // ربط حالة هذا العنصر
        public string OrderStatus { get; set; } = string.Empty;      // خاصية حالة العنصر

        [JsonPropertyName("notes")]                                  // ربط الملاحظات الخاصة بالعنصر
        public string? Notes { get; set; }                           // خاصية الملاحظات

        [JsonPropertyName("results")]                                // ربط قائمة النتائج المسجلة لهذا التحليل
        public List<LabResultModel> Results { get; set; } = new();   // تهيئة قائمة النتائج
    }
    /// <summary>
    /// نموذج طلب المختبر الكامل العائد من الخادم مع بيانات المريض والطبيب والعناصر
    /// </summary>
    public class LabOrderModel                                       // تعريف كلاس طلب المختبر الكامل
    {
        [JsonPropertyName("lab_order_id")]                           // ربط المعرف الفريد للطلب
        public int LabOrderId { get; set; }                          // خاصية رقم الطلب

        [JsonPropertyName("visit_id")]                               // ربط رقم الزيارة الطبية
        public int VisitId { get; set; }                             // خاصية رقم الزيارة

        [JsonPropertyName("order_date")]                             // ربط تاريخ ووقت إنشاء الطلب
        public DateTime OrderDate { get; set; }                      // خاصية تاريخ الطلب

        [JsonPropertyName("description")]                            // ربط الملاحظات السريرية المرفقة
        public string? Description { get; set; }                     // خاصية الوصف

        [JsonPropertyName("order_status")]                           // ربط الحالة الإجمالية للطلب
        public string OrderStatus { get; set; } = string.Empty;      // خاصية حالة الطلب

        [JsonPropertyName("patient_name")]                           // ربط اسم المريض الكامل
        public string PatientName { get; set; } = string.Empty;      // خاصية اسم المريض

        [JsonPropertyName("record_num")]                             // ربط رقم الملف الطبي للمريض
        public string RecordNum { get; set; } = string.Empty;        // خاصية رقم الملف الطبي

        [JsonPropertyName("doctor_name")]                            // ربط اسم الطبيب الطالب للفحص
        public string DoctorName { get; set; } = string.Empty;       // خاصية اسم الطبيب

        [JsonPropertyName("items")]                                  // ربط قائمة التحاليل المطلوبة داخل الطلب
        public List<LabOrderItemModel> Items { get; set; } = new();  // تهيئة قائمة عناصر الطلب
    }

    /// <summary>
    /// عنصر واجهة يمثل تحليلاً فردياً قابلاً للتحديد عبر CheckBox في شاشة الطبيب
    /// </summary>
    public class LabSelectableComponentItem : INotifyPropertyChanged // تعريف عنصر التحليل القابل للاختيار
    {
        private bool _isSelected;                                    // حقل داخلي لحالة التحديد
        private readonly Action? _onSelectionChanged;                // دالة رد نداء لإبلاغ الـ ViewModel عند التغيير

        public LabSelectableComponentItem(Action? onSelectionChanged = null) // مشيد الكلاس مع استقبال دالة التحديث
        {
            _onSelectionChanged = onSelectionChanged;                // حفظ مرجع دالة رد النداء
        }

        public int LabTestComponentId { get; set; }                  // معرف التحليل الفردي
        public int LabTestId { get; set; }                           // معرف القسم التابع له
        public string TestName { get; set; } = string.Empty;         // اسم القسم للعرض في ملخص المختارات
        public string ComponentName { get; set; } = string.Empty;    // اسم التحليل الفردي
        public string? ComponentCode { get; set; }                   // رمز التحليل المختصر
        public string? Unit { get; set; }                            // وحدة القياس
        public string? DefaultReferenceRange { get; set; }           // المجال الطبيعي

        public bool IsSelected                                       // خاصية حالة تحديد التحليل
        {
            get => _isSelected;                                      // إرجاع القيمة الحالية للتحديد
            set                                                      // تعيين قيمة جديدة للتحديد
            {
                if (_isSelected == value) return;                    // تجاهل التحديث إذا لم تتغير القيمة
                _isSelected = value;                                 // تحديث الحقل الداخلي
                OnPropertyChanged();                                 // إشعار الواجهة بتغيير التحديد
                _onSelectionChanged?.Invoke();                       // إشعار الـ ViewModel لتحديث قائمة المختارات
            }
        }

        public event PropertyChangedEventHandler? PropertyChanged;   // حدث إشعار تغيير الخصائص

        protected void OnPropertyChanged([CallerMemberName] string? name = null) // دالة إطلاق حدث التغيير
        {
            PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(name)); // استدعاء الحدث باسم الخاصية
        }
    }

    /// <summary>
    /// مجموعة تمثل قسماً مخبرياً داخل شاشة الطلب مع حالة التوسيع ومكوناته
    /// </summary>
    public class LabCategoryGroupItem : INotifyPropertyChanged       // تعريف كلاس مجموعة القسم المخبري
    {
        private bool _isExpanded = true;                             // حقل داخلي لحالة فتح أو طي الـ Expander

        public int LabTestId { get; set; }                           // معرف القسم
        public string TestName { get; set; } = string.Empty;         // اسم القسم
        public string? TestCode { get; set; }                        // رمز القسم
        public ObservableCollection<LabSelectableComponentItem> Components { get; set; } = new(); // قائمة تحاليل القسم

        public bool IsExpanded                                       // خاصية حالة توسيع القسم
        {
            get => _isExpanded;                                      // إرجاع حالة التوسيع الحالية
            set                                                      // تعيين حالة التوسيع
            {
                if (_isExpanded == value) return;                    // تجاهل إذا لم تتغير القيمة
                _isExpanded = value;                                 // تحديث الحقل الداخلي
                OnPropertyChanged();                                 // إشعار الواجهة بتغيير حالة التوسيع
            }
        }

        public event PropertyChangedEventHandler? PropertyChanged;   // حدث إشعار تغيير الخصائص

        protected void OnPropertyChanged([CallerMemberName] string? name = null) // دالة إطلاق حدث التغيير
        {
            PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(name)); // استدعاء الحدث باسم الخاصية
        }
    }
}