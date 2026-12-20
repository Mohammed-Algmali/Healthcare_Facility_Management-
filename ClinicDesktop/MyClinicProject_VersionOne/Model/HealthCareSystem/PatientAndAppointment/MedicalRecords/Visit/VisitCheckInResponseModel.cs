using System.Text.Json.Serialization;

namespace MyClinicProject_VersionOne.Model.HealthCareSystem.PatientAndAppointment.MedicalRecords.Visits
{
    public class VisitCheckInResponseModel
    {
        [JsonPropertyName("appointment_id")]
        public long AppointmentId { get; set; }
    }
}