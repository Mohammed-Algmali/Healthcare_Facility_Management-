
using System.Collections.Generic;
using System.Text.Json.Serialization;

namespace MyClinicProject_VersionOne.Model.HealthCareSystem.PatientAndAppointment.Patients
{
  
        // يمثل الاستجابة القادمة من FastAPI بعد إضافة المريض
        public class PatientCreateResponseModel
        {
            [JsonPropertyName("message")]
            public string Message { get; set; } = string.Empty;

            [JsonPropertyName("UserId")]
            public long UserId { get; set; }

            [JsonPropertyName("record_num")]
            public string RecordNum { get; set; } = string.Empty;
        }



    // ============================================================
    // PatientDetailModel
    // استقبال بيانات المريض الكاملة من FastAPI
    // عند فتح واجهة التعديل وبعد حفظ التغييرات
    // ============================================================

    public class PatientDetailModel : PatientUserUpdateModel
    {
        // رقم المستخدم من جدول Users
        [JsonPropertyName("UserId")]
        public long UserId { get; set; }

        // رقم المنشأة
        [JsonPropertyName("FacilityId")]
        public long? FacilityId { get; set; }

        // المعرف الأساسي للملف الطبي
        [JsonPropertyName("medical_file_id")]
        public long MedicalFileId { get; set; }

        // الرقم الظاهر للملف الطبي
        [JsonPropertyName("record_num")]
        public string RecordNumber { get; set; } = string.Empty;

        // رقم هاتف الطوارئ
        [JsonPropertyName("emergency_content_phone")]
        public string? EmergencyContactPhone { get; set; }

        // حالة الملف الطبي
        [JsonPropertyName("status")]
        public string Status { get; set; } = "Active";

        // فصيلة الدم المسجلة في الملف الطبي
        [JsonPropertyName("groub_blood")]
        public string? BloodGroup { get; set; }

        // حالة التدخين المسجلة في الملف الطبي
        [JsonPropertyName("smoking_status")]
        public string? SmokingStatus { get; set; }

        // فصائل الدم المتاحة للاختيار
        [JsonPropertyName("blood_groups")]
        public List<string> BloodGroups { get; set; } = new List<string>();

        // حالات التدخين المتاحة للاختيار
        [JsonPropertyName("smoking_statuses")]
        public List<string> SmokingStatuses { get; set; } = new List<string>();

        // حالات الملف الطبي المتاحة للاختيار
        [JsonPropertyName("medical_file_statuses")]
        public List<string> MedicalFileStatuses { get; set; } = new List<string>();


    }

        // ============================================================
        // بيانات الملف الطبي القابلة للتعديل
        // ============================================================
        public class PatientMedicalFileUpdateModel
        {
            [JsonPropertyName("emergency_content_phone")]
            public string? EmergencyContactPhone { get; set; }

            [JsonPropertyName("status")]
            public string Status { get; set; } = "Active";
        }


        // ============================================================
        // بيانات المستخدم الأساسية
        // نستخدم الوراثة بدلاً من تكرار الحقول
        // ============================================================
        public class PatientUserUpdateModel : UserBaseModel
        {
        }


        // ============================================================
        // الطلب المجمع لتعديل بيانات المريض
        // ============================================================
        public class PatientUpdateModel
        {
            [JsonPropertyName("User")]
            public PatientUserUpdateModel User { get; set; } = new();

            [JsonPropertyName("MedicalFile")]
            public PatientMedicalFileUpdateModel MedicalFile { get; set; } = new();
        }
    

}
