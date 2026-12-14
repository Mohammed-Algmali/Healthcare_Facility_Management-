

using System;
using System.Text.Json.Serialization;

namespace MyClinicProject_VersionOne.Model.HealthCareSystem.PatientAndAppointment.MedicalRecords.Allergy
{
    public class PatientAllergyCreateModel
    {
        [JsonPropertyName("medical_file_id")]
        public long MedicalFileId { get; set; }

        [JsonPropertyName("allergy_catalog_id")]
        public int AllergyCatalogId { get; set; }

        [JsonPropertyName("severity")]
        public string Severity { get; set; } = string.Empty;

        [JsonPropertyName("reaction")]
        public string? Reaction { get; set; }

        // تاريخ التشخيص اختياري.
        [JsonPropertyName("diagnosed_date")]
        public DateTime? DiagnosedDate { get; set; }

        [JsonPropertyName("notes")]
        public string? Notes { get; set; }
    }



    public class AllergyListModel
    {
        [JsonPropertyName("allergy_catalog_id")]
        public int AllergyCatalogId { get; set; }

        [JsonPropertyName("allergy_code")]
        public string AllergyCode { get; set; } = string.Empty;

        [JsonPropertyName("allergen_name")]
        public string AllergenName { get; set; } = string.Empty;

        [JsonPropertyName("category")]
        public string Category { get; set; } = string.Empty;

        [JsonPropertyName("description")]
        public string? Description { get; set; }

        [JsonPropertyName("is_active")]
        public bool IsActive { get; set; }
    }




    public class PatientAllergyListModel
    {
        [JsonPropertyName("id")]
        public int Id { get; set; }

        [JsonPropertyName("medical_file_id")]
        public long MedicalFileId { get; set; }

        [JsonPropertyName("allergy_catalog_id")]
        public int AllergyCatalogId { get; set; }

        [JsonPropertyName("allergen_name")]
        public string AllergenName { get; set; } = string.Empty;

        [JsonPropertyName("severity")]
        public string Severity { get; set; } = string.Empty;

        [JsonPropertyName("reaction")]
        public string? Reaction { get; set; }

        [JsonPropertyName("diagnosed_date")]
        public DateTime? DiagnosedDate { get; set; }

        [JsonPropertyName("notes")]
        public string? Notes { get; set; }

        [JsonPropertyName("created_at")]
        public DateTime CreatedAt { get; set; }
    }
}
