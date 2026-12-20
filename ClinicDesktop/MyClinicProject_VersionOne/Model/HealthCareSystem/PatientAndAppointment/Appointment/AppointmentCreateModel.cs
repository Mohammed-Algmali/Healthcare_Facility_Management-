using System;
using System.Text.Json.Serialization;

namespace MyClinicProject_VersionOne.Model.HealthCareSystem.PatientAndAppointment.Appointment
{
    public class AppointmentCreateModel
    {
        [JsonPropertyName("medical_file_id")]
        public long MedicalFileId { get; set; }

        [JsonPropertyName("Employee_id")]
        public long EmployeeId { get; set; }

        [JsonPropertyName("appointment_datetime")]
        public DateTime AppointmentDate { get; set; }

        [JsonPropertyName("appointment_fee")]
        public decimal AppointmentFee { get; set; }

        [JsonPropertyName("visit_type")]
        public string VisitType { get; set; } = string.Empty;

        [JsonPropertyName("notes")]
        public string? Notes { get; set; }
    }
}