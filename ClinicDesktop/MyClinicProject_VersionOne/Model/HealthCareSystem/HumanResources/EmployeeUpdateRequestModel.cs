
using System.Text.Json.Serialization;

namespace MyClinicProject_VersionOne.Model.HealthCareSystem.HumanResources
{
    /// <summary>
    /// النموذج المركب لإرسال طلب تحديث بيانات الموظف (يجمع بيانات الحساب والبيانات المهنية معاً)
    /// </summary>
    public class EmployeeUpdateRequestModel
    {
        /// <summary>
        /// بيانات حساب المستخدم الأساسية المراد تعديلها (جدول Users)
        /// </summary>
        [JsonPropertyName("User")]
        public EmployeeUserUpdateModel User { get; set; } = new EmployeeUserUpdateModel();

        /// <summary>
        /// البيانات الوظيفية والمهنية للموظف المراد تعديلها (جدول tbEmployees)
        /// </summary>
        [JsonPropertyName("Employee")]
        public EmployeeDetailsUpdateModel Employee { get; set; } = new EmployeeDetailsUpdateModel();
    }

    /// <summary>
    /// نموذج تعديل بيانات المستخدم؛ يرث الحقول المشتركة من UserBaseModel ويضيف حالة الحساب
    /// </summary>
    public class EmployeeUserUpdateModel : UserBaseModel
    {
        /// <summary>
        /// حالة حساب المستخدم في النظام (Active نشط / Inactive معطل)
        /// </summary>
        [JsonPropertyName("UserStatus")]
        public string? UserStatus { get; set; }
    }

    /// <summary>
    /// نموذج تعديل البيانات المهنية والتخصصية للموظف
    /// </summary>
    public class EmployeeDetailsUpdateModel
    {
        /// <summary>
        /// رقم ترخيص مزاولة المهنة الطبية
        /// </summary>
        [JsonPropertyName("MedicalLicenseNumber")]
        public string? MedicalLicenseNumber { get; set; }

        /// <summary>
        /// التخصص الطبي الدقيق (مثل: باطنية، جراحة، عيون...)
        /// </summary>
        [JsonPropertyName("Specialization")]
        public string? Specialization { get; set; }

        /// <summary>
        /// المؤهل العلمي أو الشهادة الأكاديمية (مثل: بكالوريوس، بورد عربي...)
        /// </summary>
        [JsonPropertyName("Qualification")]
        public string? Qualification { get; set; }

        /// <summary>
        /// رقم هاتف جهة الاتصال في حالات الطوارئ
        /// </summary>
        [JsonPropertyName("EmergencyContactPhone")]
        public string? EmergencyContactPhone { get; set; }

        /// <summary>
        /// ملاحظات إدارية أو وظيفية إضافية حول الموظف
        /// </summary>
        [JsonPropertyName("Notes")]
        public string? Notes { get; set; }

        /// <summary>
        /// الحالة الوظيفية للموظف (Active / OnLeave / Inactive)
        /// </summary>
        [JsonPropertyName("EmployeeStatus")]
        public string? EmployeeStatus { get; set; }
    }
}