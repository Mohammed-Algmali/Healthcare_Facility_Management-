using System.Text.Json.Serialization;

namespace MyClinicProject_VersionOne.Model.HealthCareSystem.PatientAndAppointment.MedicalRecords.Diagnosis
{
    public class PatientDiagnosisCreateModel
    {
        // رقم الزيارة المفتوحة حاليًا في شاشة الكشف.
        [JsonPropertyName("visit_id")]
        public long VisitId { get; set; }

        // رقم التشخيص الذي اختاره الطبيب من قائمة التشخيصات.
        [JsonPropertyName("diagnosis_catalog_id")]
        public int DiagnosisCatalogId { get; set; }

        // نوع التشخيص: أولي، نهائي، أو تفريقي.
        // القيم التي يقبلها السيرفر: Preliminary, Final, Differential.
        [JsonPropertyName("diagnosis_type")]
        public string DiagnosisType { get; set; } = "Preliminary";

        // حالة التشخيص: نشط، مستقر، أو تم الشفاء.
        // القيم التي يقبلها السيرفر: Active, Stable, Resolved.
        [JsonPropertyName("status")]
        public string Status { get; set; } = "Active";

        // ملاحظات الطبيب على هذا التشخيص، ويمكن تركها فارغة.
        [JsonPropertyName("notes")]
        public string? Notes { get; set; }
    }
}