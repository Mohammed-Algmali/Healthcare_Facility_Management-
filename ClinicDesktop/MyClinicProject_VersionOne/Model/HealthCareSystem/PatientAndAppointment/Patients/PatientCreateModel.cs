

using System.Text.Json.Serialization;

namespace MyClinicProject_VersionOne.Model.HealthCareSystem.PatientAndAppointment.Patients
{
    public class PatientCreateModel : UserBaseModel
    {
        // رقم هاتف الطوارئ
        [JsonPropertyName("emergency_content_phone")]
        public string? EmergencyContactPhone { get; set; }

        // حالة الملف الطبي
        [JsonPropertyName("status")]
        public string Status { get; set; } = "Active";
    }
}
