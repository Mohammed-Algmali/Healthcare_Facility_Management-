using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Text.Json.Serialization;
using System.Threading.Tasks;

namespace MyClinicProject_VersionOne.Model.HealthCareSystem.MedicalAdministration.PharmacyUnit.Prescription
{
    /// <summary>
    /// موديل تفاصيل بند الدواء الواحد داخل الوصفة (يُعرض في نافذة التفاصيل)
    /// </summary>
    public class PrescriptionItemDetailModel
    {
        [JsonPropertyName("Prescription_item_id")]
        public int PrescriptionItemId { get; set; }

        [JsonPropertyName("Medicen_id")]
        public int MedicenId { get; set; }

        [JsonPropertyName("MedicineName")]
        public string MedicineName { get; set; } = string.Empty;

        [JsonPropertyName("Strangth")]
        public string? Strangth { get; set; }

        [JsonPropertyName("Dosage")]
        public string Dosage { get; set; } = string.Empty;

        [JsonPropertyName("Frequncy")]
        public string Frequncy { get; set; } = string.Empty;

        [JsonPropertyName("Duration")]
        public string Duration { get; set; } = string.Empty;

        [JsonPropertyName("Instruction")]
        public string? Instruction { get; set; }
    }

    /// <summary>
    /// موديل صف الوصفة الكامل العائد من FastAPI للعرض في جدول الوصفات
    /// </summary>
    public class PrescriptionTableResponseModel
    {
        [JsonPropertyName("Prescription_id")]
        public int PrescriptionId { get; set; }

        [JsonPropertyName("Visit_is")]
        public int VisitIs { get; set; }

        [JsonPropertyName("PatientName")]
        public string PatientName { get; set; } = string.Empty;

        [JsonPropertyName("DoctorName")]
        public string DoctorName { get; set; } = string.Empty;

        [JsonPropertyName("DoctorSpecialization")]
        public string? DoctorSpecialization { get; set; }

        [JsonPropertyName("PrescriptionNote")]
        public string? PrescriptionNote { get; set; }

        [JsonPropertyName("VisitDate")]
        public DateTime VisitDate { get; set; }

        [JsonPropertyName("MedicinesCount")]
        public int MedicinesCount { get; set; }

        [JsonPropertyName("items")]
        public List<PrescriptionItemDetailModel> Items { get; set; } = new();
    }





    /// <summary>
    /// نموذج إنشاء وصفة طبية جديدة يُرسل إلى خادم FastAPI.
    /// </summary>
    public class PrescriptionCreateModel
    {
        /// <summary>
        /// معرّف الزيارة الطبية المرتبطة بالوصفة (مطابق لحقل Visit_is في السيرفر).
        /// </summary>
        [JsonPropertyName("Visit_is")]
        public int VisitIs { get; set; }

        /// <summary>
        /// الملاحظات والتوصيات العامة للصيدلي أو المريض.
        /// </summary>
        [JsonPropertyName("PrescriptionNote")]
        public string PrescriptionNote { get; set; } = string.Empty;

        /// <summary>
        /// قائمة الأدوية المدرجة داخل الوصفة الطبية.
        /// </summary>
        [JsonPropertyName("items")]
        public List<PrescriptionItemCreateModel> Items { get; set; } = new();
    }

    /// <summary>
    /// نموذج عنصر دواء واحد داخل الوصفة الطبية.
    /// </summary>
    public class PrescriptionItemCreateModel
    {
        /// <summary>
        /// المعرّف الرقمي للدواء في جدول tbMedicines (مطابق لحقل Medicen_id في السيرفر).
        /// </summary>
        [JsonPropertyName("Medicen_id")]
        public int MedicenId { get; set; }

        /// <summary>
        /// اسم الدواء للعرض فقط في جدول الواجهة (لا يُرسل في JSON للسيرفر).
        /// </summary>
        [JsonIgnore]
        public string MedicineName { get; set; } = string.Empty;

        /// <summary>
        /// التركيز أو الجرعة المطلوبة (مثال: 500 mg).
        /// </summary>
        [JsonPropertyName("Dosage")]
        public string Dosage { get; set; } = string.Empty;

        /// <summary>
        /// عدد مرات التكرار اليومي (مطابق لحقل Frequncy في السيرفر).
        /// </summary>
        [JsonPropertyName("Frequncy")]
        public string Frequncy { get; set; } = string.Empty;

        /// <summary>
        /// مدة استخدام الدواء (مثال: 7 أيام).
        /// </summary>
        [JsonPropertyName("Duration")]
        public string Duration { get; set; } = string.Empty;

        /// <summary>
        /// تعليمات الاستخدام الإضافية (مثال: بعد الأكل).
        /// </summary>
        [JsonPropertyName("Instruction")]
        public string Instruction { get; set; } = string.Empty;
    }
}

