using System.Text.Json.Serialization;

namespace MyClinicProject_VersionOne.Model.HealthCareSystem.PatientAndAppointment.MedicalRecords.Diagnosis
{
    /// <summary>
    /// بيانات تشخيص واحد من كتالوج التشخيصات القادم من FastAPI.
    /// </summary>
    public class DiagnosisListModel
    {
        // رقم التشخيص في الكتالوج. نستخدمه لاحقًا عند ربط التشخيص بالزيارة.
        [JsonPropertyName("diagnosis_catalog_id")]
        public int DiagnosisCatalogId { get; set; }

        // الكود الطبي للتشخيص.
        [JsonPropertyName("diagnosis_code")]
        public string DiagnosisCode { get; set; } = string.Empty;

        // اسم التشخيص الذي يظهر للطبيب في القائمة.
        [JsonPropertyName("diagnosis_name")]
        public string DiagnosisName { get; set; } = string.Empty;

        // تصنيف التشخيص، وقد يرجع فارغًا من السيرفر.
        [JsonPropertyName("category")]
        public string? Category { get; set; }

        // الوصف الإضافي للتشخيص، وهو اختياري.
        [JsonPropertyName("description")]
        public string? Description { get; set; }

        // يوضح ما إذا كان التشخيص مفعّلًا في الكتالوج.
        [JsonPropertyName("is_active")]
        public bool IsActive { get; set; }
    }
}