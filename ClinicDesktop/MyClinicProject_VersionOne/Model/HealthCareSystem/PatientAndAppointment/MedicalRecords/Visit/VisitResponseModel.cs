using System;
using System.Text.Json.Serialization;

namespace MyClinicProject_VersionOne.Model.HealthCareSystem.PatientAndAppointment.MedicalRecords.Visits
{
    public class VisitResponseModel : VisitCreateModel
    {
        [JsonPropertyName("visit_id")]
        public long VisitId { get; set; }

        [JsonPropertyName("visit_checkintime")]
        public DateTime? VisitCheckinTime { get; set; }

        [JsonPropertyName("visit_checkouttime")]
        public DateTime? VisitCheckoutTime { get; set; }

        [JsonPropertyName("visit_status")]
        public string VisitStatus { get; set; } = string.Empty;

        [JsonPropertyName("created_at")]
        public DateTime CreatedAt { get; set; }
    }
}