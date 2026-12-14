
using System;
using System.Text.Json.Serialization;

namespace MyClinicProject_VersionOne.Model.HealthCareSystem.PatientAndAppointment.MedicalRecords.ChronicDiseases
{
    public class ChronicDiseaseListModel
    {
        [JsonPropertyName("disease_catalog_id")]
        public int DiseaseCatalogId { get; set; }

        [JsonPropertyName("disease_code")]
        public string DiseaseCode { get; set; } = string.Empty;

        [JsonPropertyName("disease_name")]
        public string DiseaseName { get; set; } = string.Empty;

        [JsonPropertyName("system_category")]
        public string? SystemCategory { get; set; }

        [JsonPropertyName("description")]
        public string? Description { get; set; }

        [JsonPropertyName("is_active")]
        public bool IsActive { get; set; }
    }



    public class PatientChronicDiseaseCreateModel
    {
        [JsonPropertyName("medical_file_id")]
        public long MedicalFileId { get; set; }

        [JsonPropertyName("disease_catalog_id")]
        public int DiseaseCatalogId { get; set; }

        [JsonPropertyName("diagnosed_date")]
        public string? DiagnosedDate { get; set; }

        [JsonPropertyName("status")]
        public string Status { get; set; } = "Active";

        [JsonPropertyName("current_treatment")]
        public string? CurrentTreatment { get; set; }

        [JsonPropertyName("notes")]
        public string? Notes { get; set; }
    }



    public class PatientChronicDiseaseListModel : PatientChronicDiseaseCreateModel
    {
        [JsonPropertyName("id")]
        public int Id { get; set; }

        [JsonPropertyName("disease_name")]
        public string DiseaseName { get; set; } = string.Empty;

        [JsonPropertyName("created_at")]
        public DateTime CreatedAt { get; set; }
    }
}
