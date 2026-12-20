using System.Text.Json.Serialization;

namespace MyClinicProject_VersionOne.Model.HealthCareSystem.PatientAndAppointment.MedicalRecords.Visits
{
    public class VisitStartResponseModel
    {
        [JsonPropertyName("visit_id")]
        public long VisitId { get; set; }
    }
}