

using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.Json.Serialization;

namespace MyClinicProject_VersionOne.Model.HealthCareSystem.HumanResources.Shift
{
    /// <summary>
    /// النموذج الأساسي لبيانات إسناد المناوبة.
    /// يحتوي على الخصائص المشتركة بين طلب الإنشاء واستجابة الخادم.
    /// </summary>
    public class EmployeeShiftBaseModel
    {
        /// <summary>
        /// معرف الموظف المراد إسناد المناوبة له.
        /// </summary>
        [JsonPropertyName("EmployeeId")]
        public int EmployeeId { get; set; }

        /// <summary>
        /// معرف قالب المناوبة.
        /// </summary>
        [JsonPropertyName("ShiftId")]
        public int ShiftId { get; set; }

        /// <summary>
        /// قائمة رموز أيام العمل الأسبوعية.
        /// مثال: Sat, Sun, Mon.
        /// </summary>
        [JsonPropertyName("WorkDays")]
        public List<string> WorkDays { get; set; } = new();

        /// <summary>
        /// تاريخ بداية سريان المناوبة.
        /// </summary>
        [JsonPropertyName("EffectiveFrom")]
        public string EffectiveFrom { get; set; } = string.Empty;

        /// <summary>
        /// تاريخ انتهاء المناوبة (اختياري).
        /// </summary>
        [JsonPropertyName("EffectiveTo")]
        public string? EffectiveTo { get; set; }

        /// <summary>
        /// ملاحظات إدارية إضافية.
        /// </summary>
        [JsonPropertyName("Notes")]
        public string? Notes { get; set; }
    }


    /// <summary>
    /// نموذج طلب إنشاء إسناد مناوبة جديدة.
    /// يرث الخصائص المشتركة من EmployeeShiftBaseModel.
    /// </summary>
    public class EmployeeShiftCreateModel : EmployeeShiftBaseModel
    {
    }


    /// <summary>
    /// نموذج استجابة الخادم لبيانات المناوبة المسندة.
    /// يرث الخصائص المشتركة ويضيف بيانات العرض والمعرفات.
    /// </summary>
    public class EmployeeShiftResponseModel : EmployeeShiftBaseModel
    {
        /// <summary>
        /// المعرف الأساسي لسجل إسناد المناوبة.
        /// </summary>
        [JsonPropertyName("EmployeeShiftId")]
        public int EmployeeShiftId { get; set; }

        /// <summary>
        /// الاسم الكامل للموظف.
        /// </summary>
        [JsonPropertyName("EmployeeName")]
        public string? EmployeeName { get; set; }

        /// <summary>
        /// التخصص الطبي أو الوظيفي للموظف.
        /// </summary>
        [JsonPropertyName("Specialization")]
        public string? Specialization { get; set; }

        /// <summary>
        /// اسم المناوبة.
        /// </summary>
        [JsonPropertyName("ShiftName")]
        public string? ShiftName { get; set; }

        /// <summary>
        /// نوع المناوبة (Morning / Evening / Night).
        /// </summary>
        [JsonPropertyName("ShiftType")]
        public string? ShiftType { get; set; }

        /// <summary>
        /// وقت بداية المناوبة.
        /// </summary>
        [JsonPropertyName("StartTime")]
        public string? StartTime { get; set; }

        /// <summary>
        /// وقت نهاية المناوبة.
        /// </summary>
        [JsonPropertyName("EndTime")]
        public string? EndTime { get; set; }

        /// <summary>
        /// حالة الإسناد (Active / Cancelled).
        /// </summary>
        [JsonPropertyName("Status")]
        public string Status { get; set; } = "Active";

        /// <summary>
        /// تاريخ ووقت إنشاء سجل الإسناد.
        /// </summary>
        [JsonPropertyName("CreatedAt")]
        public DateTime? CreatedAt { get; set; }

        /// <summary>
        /// خاصية محسوبة للعرض فقط:
        /// تحويل رموز أيام العمل الإنجليزية إلى أسماء عربية.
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

                return string.Join("، ",
                    WorkDays.Select(d => map.TryGetValue(d, out var day) ? day : d));
            }
        }
    }

    // داخل E
    public class EmployeeShiftUpdateRequestModel
    {
        [JsonPropertyName("ShiftId")]
        public int? ShiftId { get; set; }

        [JsonPropertyName("WorkDays")]
        public List<string>? WorkDays { get; set; }

        [JsonPropertyName("EffectiveFrom")]
        public string? EffectiveFrom { get; set; }

        [JsonPropertyName("EffectiveTo")]
        public string? EffectiveTo { get; set; }

        [JsonPropertyName("Status")]
        public string? Status { get; set; }

        [JsonPropertyName("Notes")]
        public string? Notes { get; set; }
    }


    

}
