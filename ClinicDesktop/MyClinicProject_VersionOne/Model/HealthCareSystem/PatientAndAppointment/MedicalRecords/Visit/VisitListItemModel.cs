using System;
using System.Text.Json.Serialization;

namespace MyClinicProject_VersionOne.Model.HealthCareSystem.PatientAndAppointment.MedicalRecords.Visits
{
    /// <summary>
    /// بيانات زيارة واحدة ضمن قائمة الزيارات القادمة من FastAPI.
    /// </summary>
    public class VisitListItemModel : VisitResponseModel
    {
        // رقم المريض المرتبط بالزيارة.
        [JsonPropertyName("patient_id")]
        public long? PatientId { get; set; }

        // اسم المريض الذي يظهر في قائمة الزيارات.
        [JsonPropertyName("patient_name")]
        public string PatientName { get; set; } = string.Empty;

        // رقم الملف الطبي للمريض.
        [JsonPropertyName("record_num")]
        public string RecordNumber { get; set; } = string.Empty;

        // اسم الطبيب المسؤول عن الزيارة.
        [JsonPropertyName("doctor_name")]
        public string DoctorName { get; set; } = string.Empty;

        // تاريخ الموعد ووقته.
        [JsonPropertyName("appointment_datetime")]
        public DateTime AppointmentDate { get; set; }

        // رسوم الموعد، وقد تصل من الخادم كرقم أو كنص عشري.
        [JsonPropertyName("appointment_fee")]
        [JsonNumberHandling(JsonNumberHandling.AllowReadingFromString)]
        public decimal? AppointmentFee { get; set; }
    }
}