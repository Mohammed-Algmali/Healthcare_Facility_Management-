using System.Text.Json.Serialization;

namespace MyClinicProject_VersionOne.Model.HealthCareSystem.PatientAndAppointment.Appointment
{
    public class AppointmentCreateResponseModel
    {
        [JsonPropertyName("appointment_id")]
        public long AppointmentId { get; set; }

        [JsonPropertyName("appointment_status")]
        public string AppointmentStatus { get; set; } = string.Empty;
    }
}