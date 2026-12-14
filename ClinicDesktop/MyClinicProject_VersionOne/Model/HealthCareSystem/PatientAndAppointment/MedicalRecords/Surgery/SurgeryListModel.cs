
using System;
using System.Text.Json.Serialization;

namespace MyClinicProject_VersionOne.Model.HealthCareSystem.PatientAndAppointment.MedicalRecords.Surgery
{

    public class SurgeryListModel
    {
        [JsonPropertyName("surgery_catalog_id")]
        public int SurgeryCatalogId { get; set; }

        [JsonPropertyName("surgery_code")]
        public string SurgeryCode { get; set; } = string.Empty;

        [JsonPropertyName("surgery_name")]
        public string SurgeryName { get; set; } = string.Empty;

        [JsonPropertyName("description")]
        public string? Description { get; set; }

        [JsonPropertyName("is_active")]
        public bool IsActive { get; set; }
    }



    public class SurgeryCatalogModel
    {
        /// <summary>
        /// المعرف الأساسي للعملية في الكتالوج (Primary Key)
        /// </summary>
        [JsonPropertyName("surgery_catalog_id")]
        public int SurgeryCatalogId { get; set; }

        /// <summary>
        /// الكود المعياري للعملية (مثل: SURG-01)
        /// </summary>
        [JsonPropertyName("surgery_code")]
        public string SurgeryCode { get; set; } = string.Empty;

        /// <summary>
        /// اسم العملية الجراحية
        /// </summary>
        [JsonPropertyName("surgery_name")]
        public string SurgeryName { get; set; } = string.Empty;

        /// <summary>
        /// القسم أو التخصص الطبي (مثل: جراحة عامة، عيون، عظام)
        /// </summary>
        [JsonPropertyName("department")]
        public string? Department { get; set; }

        /// <summary>
        /// وصف إضافي وتفاصيل العملية
        /// </summary>
        [JsonPropertyName("description")]
        public string? Description { get; set; }

        /// <summary>
        /// حالة التفعيل (True متاحة للاختيار / False معطلة)
        /// </summary>
        [JsonPropertyName("is_active")]
        public bool IsActive { get; set; }

        /// <summary>
        /// نص منسق جاهز للعرض في قائمة البحث (الكود - الاسم)
        /// </summary>
        public string DisplayText => $"{SurgeryCode} - {SurgeryName}";
    }





    public class PatientSurgeryCreateModel
    {
        [JsonPropertyName("medical_file_id")]
        public long MedicalFileId { get; set; }

        [JsonPropertyName("surgery_catalog_id")]
        public int SurgeryCatalogId { get; set; }

        [JsonPropertyName("surgery_date")]
        public string SurgeryDate { get; set; } = string.Empty;

        [JsonPropertyName("hospital_name")]
        public string? HospitalName { get; set; }

        [JsonPropertyName("surgeon_name")]
        public string? SurgeonName { get; set; }

        [JsonPropertyName("indication")]
        public string? Indication { get; set; }

        [JsonPropertyName("complications")]
        public string? Complications { get; set; }

        [JsonPropertyName("notes")]
        public string? Notes { get; set; }
    }



    public class PatientSurgeryListModel : PatientSurgeryCreateModel
    {
        [JsonPropertyName("id")]
        public int Id { get; set; }

        [JsonPropertyName("surgery_name")]
        public string SurgeryName { get; set; } = string.Empty;

        [JsonPropertyName("created_at")]
        public DateTime CreatedAt { get; set; }
    }

}

