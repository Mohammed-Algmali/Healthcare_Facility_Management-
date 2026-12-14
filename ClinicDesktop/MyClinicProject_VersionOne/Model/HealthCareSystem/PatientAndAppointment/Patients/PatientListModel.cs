
using System.Text.Json.Serialization;

public class PatientListModel
{
    // رقم المريض
    [JsonPropertyName("UserId")]
    public long PatientId { get; set; }

    // اسم المريض
    [JsonPropertyName("UserFullName")]
    public string PatientName { get; set; }

    // المعرف الأساسي للملف الطبي
    [JsonPropertyName("medical_file_id")]
    public long MedicalFileId { get; set; }

    // رقم الملف الطبي
    [JsonPropertyName("record_num")]
    public string RecordNumber { get; set; }
    // رقم الهاتف الاحتياطي
    [JsonPropertyName("emergency_content_phone")]
    public string? EmergencyPhone { get; set; }
    // رقم الهاتف
    [JsonPropertyName("UserPhone")]
    public string? PatientPhone { get; set; }

    // تاريخ الميلاد
    [JsonPropertyName("birth_date")]
    public string? PatientBirthDate { get; set; }

    // الجنس
    [JsonPropertyName("gender")]
    public string PatientGender { get; set; }

    // حالة الملف الطبي
    [JsonPropertyName("status")]
    public string PatientStatus { get; set; }

    // فصيلة الدم
    [JsonPropertyName("groub_blood")]
    public string? BloodGroup { get; set; }

    // حالة التدخين
    [JsonPropertyName("smoking_status")]
    public string? SmokingStatus { get; set; }
}
