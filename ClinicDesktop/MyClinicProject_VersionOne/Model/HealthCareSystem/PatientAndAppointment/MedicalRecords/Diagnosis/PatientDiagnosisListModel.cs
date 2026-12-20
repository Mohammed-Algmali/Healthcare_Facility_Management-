using System;
using System.Text.Json.Serialization;

namespace MyClinicProject_VersionOne.Model.HealthCareSystem.PatientAndAppointment.MedicalRecords.Diagnosis
{
    // يمثل تشخيصًا محفوظًا للزيارة الحالية.
    public class PatientDiagnosisListModel : PatientDiagnosisCreateModel
    {
        // رقم سجل التشخيص في الزيارة.
        [JsonPropertyName("id")]
        public int Id { get; set; }

        // اسم التشخيص الذي يظهر في الجدول.
        [JsonPropertyName("diagnosis_name")]
        public string DiagnosisName { get; set; } = string.Empty;

        // تاريخ تسجيل التشخيص.
        [JsonPropertyName("diagnosis_date")]
        public DateTime DiagnosisDate { get; set; }

        // اسم الطبيب الذي سجّل التشخيص.
        [JsonPropertyName("doctor_name")]
        public string? DoctorName { get; set; }

        // وقت إنشاء السجل مع فرق التوقيت.
        [JsonPropertyName("created_at")]
        public DateTimeOffset CreatedAt { get; set; }
    }
}