/*

using MyClinicProject_VersionOne.Model.Enums;
using System;
using System.Text.Json.Serialization;
namespace MyClinicProject_VersionOne.Model.BaseModel
{
    public class FacilityBaseModel
    {
        [JsonPropertyName("FacilityName")]
        public string FacilityName { get; set; } = string.Empty;

        [JsonPropertyName("FacilityType")]
        public string FacilityType { get; set; } = string.Empty; // يفضل إرسالها كنص string

        [JsonPropertyName("FacilityLicenseNumber")]
        public string FacilityLicenseNumber { get; set; } = string.Empty;

        // مطابقة لاسم العمود في كلاس بايثون: LicenseIssueDate
        [JsonPropertyName("LicenseIssueDate")]
        public DateTime? FacilityLicenseIssueDate { get; set; }

        // مطابقة لاسم العمود في كلاس بايثون: LicenseExpiryDate
        [JsonPropertyName("LicenseExpiryDate")]
        public DateTime? FacilityLicenseExpiryDate { get; set; }

        [JsonPropertyName("FacilityCode")]
        public string FacilityCode { get; set; } = string.Empty;

        [JsonPropertyName("FacilityCountry")]
        public string FacilityCountry { get; set; } = "اليمن";

        [JsonPropertyName("FacilityCity")]
        public string FacilityCity { get; set; } = string.Empty;

        [JsonPropertyName("FacilityPhone")]
        public string FacilityPhone { get; set; } = string.Empty;

        [JsonPropertyName("FacilityEmail")]
        public string? FacilityEmail { get; set; }

        [JsonPropertyName("FacilityAddress")]
        public string FacilityAddress { get; set; } = string.Empty;

        // مطابقة لاسم العمود في كلاس بايثون: FacilityWebSite
        [JsonPropertyName("FacilityWebSite")]
        public string? FacilityWebsiteUrl { get; set; }
    }
}
*/

// ==============================================================================
// نماذج بيانات وحدة إدارة المنشآت الطبية (Facility Models / DTOs)
//
// يحتوي هذا الملف على جميع نماذج تبادل البيانات بين واجهة WPF وخادم FastAPI:
// 1. FacilityBaseModel     : النموذج الأب المشترك للحقول الأساسية الـ 12.
// 2. CreateFacilityModel   : نموذج إنشاء منشأة جديدة (POST).
// 3. UpdateFacilityModel   : نموذج التعديل الجزئي للحقول المتغيرة فقط (PUT/PATCH).
// 4. FacilityResponseModel : نموذج الاستجابة الكاملة لمنشأة واحدة.
// 5. FacilityListModel     : نموذج مختصر لعرض صفوف جدول المنشآت مع اسم المدير.
// ==============================================================================

using System;
using System.Text.Json.Serialization;

namespace MyClinicProject_VersionOne.Model.PlatformAdmin.FacilitiesManagement.Facility
{
    /// <summary>
    /// النموذج الأساسي المشترك (Abstract Base) الذي يضم الحقول الـ 12 المشتركة للمنشأة.
    /// يستخدم سمة WhenWritingNull لتجاهل الحقول الفارغة عند تحويل الكائن إلى JSON،
    /// مما يدعم التحديث الجزئي وصلاحيات الحقول (FIELD) في الباك-إند دون إرسال حقول غير معدّلة.
    /// </summary>
    public abstract class FacilityBaseModel
    {
        // الاسم الرسمي للمنشأة الطبية
        [JsonPropertyName("FacilityName")]
        [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
        public string? FacilityName { get; set; }

        // نوع المنشأة (Hospital, Clinic, Center, Lab, Platform...) يُرسل كنص مطابق لـ Enum السيرفر
        [JsonPropertyName("FacilityType")]
        [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
        public string? FacilityType { get; set; }

        // رقم الترخيص الرسمي الصادر للمنشأة من الجهات المختصة
        [JsonPropertyName("FacilityLicenseNumber")]
        [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
        public string? FacilityLicenseNumber { get; set; }

        // تاريخ إصدار الترخيص (مطابق لاسم المفتاح LicenseIssueDate في FastAPI)
        [JsonPropertyName("LicenseIssueDate")]
        [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
        public DateTime? FacilityLicenseIssueDate { get; set; }

        // تاريخ انتهاء الترخيص (مطابق لاسم المفتاح LicenseExpiryDate في FastAPI)
        [JsonPropertyName("LicenseExpiryDate")]
        [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
        public DateTime? FacilityLicenseExpiryDate { get; set; }

        // الرمز الفريد المختصر للمنشأة (مثل YIH-01)
        [JsonPropertyName("FacilityCode")]
        [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
        public string? FacilityCode { get; set; }

        // الدولة التي تقع فيها المنشأة
        [JsonPropertyName("FacilityCountry")]
        [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
        public string? FacilityCountry { get; set; }

        // المحافظة أو المدينة
        [JsonPropertyName("FacilityCity")]
        [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
        public string? FacilityCity { get; set; }

        // رقم هاتف التواصل الرسمي للمنشأة
        [JsonPropertyName("FacilityPhone")]
        [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
        public string? FacilityPhone { get; set; }

        // البريد الإلكتروني الرسمي للمنشأة (اختياري)
        [JsonPropertyName("FacilityEmail")]
        [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
        public string? FacilityEmail { get; set; }

        // العنوان التفصيلي لمقر المنشأة
        [JsonPropertyName("FacilityAddress")]
        [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
        public string? FacilityAddress { get; set; }

        // الموقع الإلكتروني الرسمي للمنشأة (مطابق لاسم المفتاح FacilityWebSite في FastAPI)
        [JsonPropertyName("FacilityWebSite")]
        [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
        public string? FacilityWebsiteUrl { get; set; }
    }

    /// <summary>
    /// نموذج إنشاء منشأة طبية جديدة يُرسل إلى مسار (POST /facilities).
    /// يهيّئ الحقول الإلزامية بقيم ابتدائية غير فارغة (غير null) لضمان إرسالها عند الإنشاء.
    /// </summary>
    public class CreateFacilityModel : FacilityBaseModel
    {
        public CreateFacilityModel()
        {
            // تهيئة القيم الافتراضية للحقول المطلوبة عند إنشاء منشأة جديدة
            FacilityName = string.Empty;
            FacilityType = string.Empty;
            FacilityLicenseNumber = string.Empty;
            FacilityCode = string.Empty;
            FacilityCountry = "اليمن";
            FacilityCity = string.Empty;
            FacilityPhone = string.Empty;
            FacilityAddress = string.Empty;
        }
    }

    /// <summary>
    /// نموذج التحديث الجزئي لبيانات المنشأة يُرسل إلى مسار (PUT / PATCH /facilities/{id}).
    /// تبقى جميع خصائصه الموروثة null افتراضياً، فلا يُرسل إلى السيرفر إلا الحقول التي
    /// تم تعديلها فعلياً، بالإضافة إلى دعم تعديل حالة المنشأة لمن يملك صلاحيتها.
    /// </summary>
    public class UpdateFacilityModel : FacilityBaseModel
    {
        // حالة المنشأة التشغيلية (Active / Inactive / Suspended) — تُضاف للتحديث فقط دون الإنشاء
        [JsonPropertyName("FacilityStatus")]
        [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
        public string? FacilityStatus { get; set; }
    }

    /// <summary>
    /// نموذج استجابة التفاصيل الكاملة لمنشأة واحدة العائد من السيرفر
    /// بعد عمليات الجلب (GET /{id}) أو الإنشاء (POST) أو التحديث (PUT/PATCH).
    /// </summary>
    public class FacilityResponseModel : FacilityBaseModel
    {
        // المعرف الفريد للمنشأة في قاعدة البيانات (المفتاح الأساسي)
        [JsonPropertyName("FacilityId")]
        public int FacilityId { get; set; }

        // الحالة التشغيلية الحالية للمنشأة
        [JsonPropertyName("FacilityStatus")]
        public string FacilityStatus { get; set; } = string.Empty;

        // تاريخ ووقت إنشاء المنشأة بصيغة DateTime? لتسهيل تنسيقه في واجهة XAML (مثل yyyy-MM-dd)
        [JsonPropertyName("CreatedAt")]
        public DateTime? CreatedAt { get; set; }
    }

    /// <summary>
    /// نموذج قراءة مختصر (Projection) مخصص لعرض صفوف جدول إدارة المنشآت (GET /facilities).
    /// مستقل عن FacilityBaseModel لتجنب تحميل خصائص غير معروضة في الجدول.
    /// </summary>
    public class FacilityListModel
    {
        // رقم المنشأة المعرّف
        [JsonPropertyName("FacilityId")]
        public int FacilityId { get; set; }

        // رمز المنشأة المختصر
        [JsonPropertyName("FacilityCode")]
        public string? FacilityCode { get; set; }

        // اسم المنشأة المعروض في الجدول
        [JsonPropertyName("FacilityName")]
        public string FacilityName { get; set; } = string.Empty;

        // الاسم الكامل للمدير المسؤول (يُجلب عبر JOIN من جدول المستخدمين في الباك-إند)
        [JsonPropertyName("ManagerFullName")]
        public string ManagerFullName { get; set; } = string.Empty;

        // المحافظة أو المدينة
        [JsonPropertyName("FacilityCity")]
        public string? FacilityCity { get; set; }

        // العنوان التفصيلي
        [JsonPropertyName("FacilityAddress")]
        public string? FacilityAddress { get; set; }

        // حالة المنشأة الحالية في الجدول
        [JsonPropertyName("FacilityStatus")]
        public string FacilityStatus { get; set; } = "Active";
    }
}