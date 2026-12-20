
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.Json.Serialization;
using System.Text.Json;

namespace MyClinicProject_VersionOne.Model.HealthCareSystem.HumanResources.Shift
{
    /// <summary>
    /// النموذج الأساسي المشترك لبيانات إسناد المناوبة.
    /// يحتوي على الحقول المشتركة بين الإنشاء والاستجابة.
    /// </summary>
    public class EmployeeShiftBaseModel
    {
        // =====================================================================
        // 1. بيانات الوردية وأيام العمل
        // =====================================================================

        /// <summary>
        /// معرف الوردية المرتبطة بإسناد الموظف.
        /// </summary>
        [JsonPropertyName("ShiftId")]
        public int ShiftId { get; set; }

        /// <summary>
        /// قائمة أيام العمل الأسبوعية.
        /// مثال: Sat, Sun, Mon.
        /// </summary>
        [JsonPropertyName("WorkDays")]
        public List<string> WorkDays { get; set; } = new();

        // =====================================================================
        // 2. فترة سريان إسناد المناوبة
        // =====================================================================

        /// <summary>
        /// تاريخ بداية سريان الإسناد.
        /// يجب إرساله بصيغة yyyy-MM-dd.
        /// </summary>
        [JsonPropertyName("EffectiveFrom")]
        public string EffectiveFrom { get; set; } = string.Empty;

        /// <summary>
        /// تاريخ انتهاء الإسناد.
        /// تكون القيمة فارغة عندما يستمر الإسناد دون تاريخ انتهاء.
        /// </summary>
        [JsonPropertyName("EffectiveTo")]
        public string? EffectiveTo { get; set; }

        // =====================================================================
        // 3. الملاحظات
        // =====================================================================

        /// <summary>
        /// ملاحظات إدارية إضافية حول الإسناد.
        /// </summary>
        [JsonPropertyName("Notes")]
        public string? Notes { get; set; }
    }

    // =========================================================================
    // 2. نموذج إنشاء إسناد مناوبة جديد
    // =========================================================================

    /// <summary>
    /// نموذج طلب إنشاء إسناد مناوبة.
    ///
    /// يعتمد على UserFacilityId لتحديد عضوية الموظف داخل المنشأة،
    /// ولا يستخدم EmployeeId لتحديد الموظف المستهدف.
    /// </summary>
    public class EmployeeShiftCreateModel : EmployeeShiftBaseModel
    {
        /// <summary>
        /// معرف عضوية الموظف داخل المنشأة.
        /// يمثل المرجع الأساسي للموظف في جدول EmployeeShift.
        /// </summary>
        [JsonPropertyName("UserFacilityId")]
        public int UserFacilityId { get; set; }
    }

    // =========================================================================
    // 3. نموذج استجابة إسناد المناوبة
    // =========================================================================

    /// <summary>
    /// نموذج استجابة الباك إند عند إنشاء أو عرض أو تعديل إسناد مناوبة.
    ///
    /// يحتوي على بيانات الإسناد وبيانات الموظف والوردية.
    /// </summary>
    public class EmployeeShiftResponseModel : EmployeeShiftBaseModel
    {
        // =====================================================================
        // 1. معرفات الإسناد والموظف
        // =====================================================================

        /// <summary>
        /// المعرف الأساسي لسجل إسناد المناوبة.
        /// </summary>
        [JsonPropertyName("EmployeeShiftId")]
        public int EmployeeShiftId { get; set; }

        /// <summary>
        /// معرف عضوية الموظف داخل المنشأة.
        /// </summary>
        [JsonPropertyName("UserFacilityId")]
        public int UserFacilityId { get; set; }

        /// <summary>
        /// رقم الموظف للعرض فقط، وليس مرجع الإسناد في قاعدة البيانات.
        /// قد لا يتوفر في بعض الاستجابات.
        /// </summary>
        [JsonPropertyName("EmployeeId")]
        public int? EmployeeId { get; set; }

        // =====================================================================
        // 2. بيانات الموظف
        // =====================================================================

        /// <summary>
        /// الاسم الكامل للموظف.
        /// </summary>
        [JsonPropertyName("EmployeeName")]
        public string? EmployeeName { get; set; }

        /// <summary>
        /// التخصص الوظيفي أو الطبي.
        /// </summary>
        [JsonPropertyName("Specialization")]
        public string? Specialization { get; set; }

        // =====================================================================
        // 3. بيانات الوردية
        // =====================================================================

        /// <summary>
        /// اسم الوردية.
        /// </summary>
        [JsonPropertyName("ShiftName")]
        public string? ShiftName { get; set; }

        /// <summary>
        /// نوع الوردية.
        /// </summary>
        [JsonPropertyName("ShiftType")]
        public string? ShiftType { get; set; }

        /// <summary>
        /// وقت بداية الوردية.
        /// يستقبل الوقت بصيغة النص القادمة من API.
        /// </summary>
        [JsonPropertyName("StartTime")]
        public string? StartTime { get; set; }

        /// <summary>
        /// وقت نهاية الوردية.
        /// </summary>
        [JsonPropertyName("EndTime")]
        public string? EndTime { get; set; }

        // =====================================================================
        // 4. حالة الإسناد وتاريخ الإنشاء
        // =====================================================================

        /// <summary>
        /// حالة إسناد المناوبة (Active / Cancelled).
        /// </summary>
        [JsonPropertyName("Status")]
        public string Status { get; set; } = "Active";

        /// <summary>
        /// تاريخ ووقت إنشاء سجل الإسناد.
        /// </summary>
        [JsonPropertyName("CreatedAt")]
        public DateTime? CreatedAt { get; set; }

        // =====================================================================
        // 5. خاصية محسوبة لعرض أيام العمل باللغة العربية
        // =====================================================================

        /// <summary>
        /// تحويل رموز أيام العمل الإنجليزية إلى أسماء عربية.
        /// هذه الخاصية للعرض فقط ولا ترسل إلى الباك إند.
        /// </summary>
        [JsonIgnore]
        public string WorkDaysArabic
        {
            get
            {
                var map = new Dictionary<string, string>
                {
                    ["Sat"] = "السبت",
                    ["Sun"] = "الأحد",
                    ["Mon"] = "الإثنين",
                    ["Tue"] = "الثلاثاء",
                    ["Wed"] = "الأربعاء",
                    ["Thu"] = "الخميس",
                    ["Fri"] = "الجمعة"
                };

                return string.Join(
                    "، ",
                    WorkDays.Select(day =>
                        map.TryGetValue(day, out var arabicDay)
                            ? arabicDay
                            : day
                    )
                );
            }
        }
    }

    // =========================================================================
    // 4. نموذج تعديل إسناد مناوبة
    // =========================================================================

    /// <summary>
    /// نموذج طلب التعديل الجزئي لإسناد المناوبة.
    ///
    /// يتم إرسال الحقول التي تغيرت فقط.
    /// الحقول التي قيمتها null لا تُرسل إلى الباك إند.
    /// </summary>
    public class EmployeeShiftUpdateRequestModel
    {
        /// <summary>
        /// تغيير الوردية المرتبطة بالإسناد.
        /// </summary>
        [JsonPropertyName("ShiftId")]
        [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
        public int? ShiftId { get; set; }

        /// <summary>
        /// تعديل أيام العمل الأسبوعية.
        /// </summary>
        [JsonPropertyName("WorkDays")]
        [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
        public List<string>? WorkDays { get; set; }

        /// <summary>
        /// تعديل تاريخ بداية سريان الإسناد.
        /// </summary>
        [JsonPropertyName("EffectiveFrom")]
        [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
        public string? EffectiveFrom { get; set; }

        /// <summary>
        /// تعديل تاريخ انتهاء الإسناد.
        ///
        /// null في C# تعني عدم إرسال الحقل.
        /// JsonElement يحمل JSON Null يعني حذف تاريخ الانتهاء.
        /// JsonElement يحمل نصاً يعني تعيين تاريخ انتهاء جديد.
        /// </summary>
        [JsonPropertyName("EffectiveTo")]
        [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
        public JsonElement? EffectiveTo { get; set; }

        /// <summary>
        /// تعديل حالة الإسناد.
        /// </summary>
        [JsonPropertyName("Status")]
        [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
        public string? Status { get; set; }

        /// <summary>
        /// تعديل الملاحظات.
        /// </summary>
        [JsonPropertyName("Notes")]
        [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
        public string? Notes { get; set; }
    }
}
