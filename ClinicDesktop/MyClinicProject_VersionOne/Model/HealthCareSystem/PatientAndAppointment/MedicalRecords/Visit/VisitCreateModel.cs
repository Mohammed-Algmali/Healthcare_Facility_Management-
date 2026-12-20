
using System.Text.Json.Serialization;

namespace MyClinicProject_VersionOne.Model.HealthCareSystem.PatientAndAppointment.MedicalRecords.Visits
{
    public class VisitCreateModel
    {
        [JsonPropertyName("appointment_id")]
        public long? AppointmentId { get; set; }

        [JsonPropertyName("medical_file_id")]
        public long MedicalFileId { get; set; }

        [JsonPropertyName("Employee_id")]
        public long EmployeeId { get; set; }

        [JsonPropertyName("visit_type")]
        public string VisitType { get; set; } = "Consultation";
    }
}
