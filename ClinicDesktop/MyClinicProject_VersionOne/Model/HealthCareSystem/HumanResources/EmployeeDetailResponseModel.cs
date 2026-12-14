using System;
using System.Text.Json.Serialization;

namespace MyClinicProject_VersionOne.Model.HealthCareSystem.HumanResources
{
    /// <summary>
    /// نموذج استقبال التفاصيل الكاملة للموظف من الباك إند (يُستخدم لتعبئة نافذة التعديل وعرض النتيجة بعد الحفظ)
    /// ويرث بيانات الحساب الأساسية من UserBaseModel
    /// </summary>
    public class EmployeeDetailResponseModel : UserBaseModel
    {
        /// <summary>
        /// المعرف الفريد لسجل الموظف في جدول tbEmployees
        /// </summary>
        [JsonPropertyName("EmployeeId")]
        public int EmployeeId { get; set; }

        /// <summary>
        /// المعرف الفريد لحساب المستخدم في جدول Users
        /// </summary>
        [JsonPropertyName("UserId")]
        public int UserId { get; set; }

        /// <summary>
        /// رقم المنشأة الطبية التي يتبع لها الموظف
        /// </summary>
        [JsonPropertyName("FacilityId")]
        public int? FacilityId { get; set; }

        /// <summary>
        /// تاريخ ووقت إنشاء سجل الموظف في النظام (للعرض فقط)
        /// </summary>
        [JsonPropertyName("EmployeeCreatedAt")]
        public DateTime? EmployeeCreatedAt { get; set; }

        /// <summary>
        /// حالة حساب المستخدم (Active / Inactive)
        /// </summary>
        [JsonPropertyName("UserStatus")]
        public string? UserStatus { get; set; }

        /// <summary>
        /// رقم ترخيص مزاولة المهنة الطبية
        /// </summary>
        [JsonPropertyName("MedicalLicenseNumber")]
        public string? MedicalLicenseNumber { get; set; }

        /// <summary>
        /// التخصص الطبي
        /// </summary>
        [JsonPropertyName("Specialization")]
        public string? Specialization { get; set; }

        /// <summary>
        /// المؤهل العلمي
        /// </summary>
        [JsonPropertyName("Qualification")]
        public string? Qualification { get; set; }

        /// <summary>
        /// رقم هاتف الطوارئ
        /// </summary>
        [JsonPropertyName("EmergencyContactPhone")]
        public string? EmergencyContactPhone { get; set; }

        /// <summary>
        /// ملاحظات إضافية
        /// </summary>
        [JsonPropertyName("Notes")]
        public string? Notes { get; set; }

        /// <summary>
        /// الحالة الوظيفية للموظف
        /// </summary>
        [JsonPropertyName("EmployeeStatus")]
        public string? EmployeeStatus { get; set; }
    }
}