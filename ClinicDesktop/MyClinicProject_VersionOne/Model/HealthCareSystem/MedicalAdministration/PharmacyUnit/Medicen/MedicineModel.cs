using System.Text.Json.Serialization;

namespace MyClinicProject_VersionOne.Model.HealthCareSystem.MedicalAdministration.PharmacyUnit.Medicen
{
    public class MedicineCreateModel
    {
        /// <summary>
        /// الاسم العلمي أو التجاري للدواء (مثل: Panadol Extra).
        /// </summary>
        [JsonPropertyName("Name")]
        public string Name { get; set; } = string.Empty;

        /// <summary>
        /// تركيز وقوة المادة الفعالة (مثل: 500mg).
        /// </summary>
        [JsonPropertyName("Strangth")]
        public string? Strangth { get; set; }

        /// <summary>
        /// الشكل الصيدلاني للدواء (أقراص، شراب، حقن، مرهم).
        /// </summary>
        [JsonPropertyName("Dosage_from")]
        public string? DosageFrom { get; set; }
    }

    public class MedicineResponseModel : MedicineCreateModel
    {
        /// <summary>
        /// المعرف الأساسي للدواء في الدليل الدوائي.
        /// </summary>
        [JsonPropertyName("Medicen_id")]
        public int MedicenId { get; set; }
    }





    public class MedicineUpdateModel : MedicineCreateModel { }
}

    
