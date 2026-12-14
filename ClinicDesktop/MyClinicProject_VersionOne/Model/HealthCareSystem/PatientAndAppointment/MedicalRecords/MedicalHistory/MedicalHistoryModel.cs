
using System.Text.Json.Serialization;
namespace MyClinicProject_VersionOne.Model.HealthCareSystem.PatientAndAppointment.MedicalRecords.MedicalHistory
{
    public class MedicalHistoryUpdateModel
    {
        [JsonPropertyName("groub_blood")]
        public string? BloodGroup { get; set; }

        [JsonPropertyName("smoking_status")]
        public string? SmokingStatus { get; set; }

        [JsonPropertyName("status")]
        public string? Status { get; set; }

        [JsonPropertyName("notes")]
        public string? Notes { get; set; }
    }
}
