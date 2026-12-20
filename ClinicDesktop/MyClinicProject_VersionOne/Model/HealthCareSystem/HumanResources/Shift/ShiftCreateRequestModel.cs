

using System.Text.Json.Serialization;

namespace MyClinicProject_VersionOne.Model.HealthCareSystem.HumanResources.Shift
{

    /// <summary>
    /// نموذج طلب إنشاء وردية عمل (Shift Create Request).
    /// يُستخدم لنقل بيانات الوردية من تطبيق WPF إلى FastAPI عند إنشاء وردية جديدة.
    /// يحتوي على اسم الوردية وأوقاتها وخصائصها التشغيلية.
    /// </summary>
    public class ShiftCreateRequestModel
    {
        /// <summary>
        /// اسم الوردية، مثل: الوردية الصباحية أو الوردية المسائية.
        /// يُرسل إلى API باسم ShiftName.
        /// </summary>
        [JsonPropertyName("ShiftName")]
        public string ShiftName { get; set; } = string.Empty;

        /// <summary>
        /// وقت بداية الوردية.
        /// يُرسل بصيغة HH:mm:ss (مثال: 08:00:00).
        /// يتم تحويل القيمة في FastAPI إلى نوع time عند التحقق من البيانات.
        /// </summary>
        [JsonPropertyName("StartTime")]
        public string StartTime { get; set; } = string.Empty;

        /// <summary>
        /// وقت نهاية الوردية.
        /// يُرسل بصيغة HH:mm:ss (مثال: 16:00:00).
        /// يمكن أن يكون وقت النهاية في اليوم التالي إذا كانت الوردية ليلية.
        /// </summary>
        [JsonPropertyName("EndTime")]
        public string EndTime { get; set; } = string.Empty;


        /// <summary>
        /// فترة السماح بالدقائق (Grace Period).
        /// تمثل المدة المسموح بها لتأخر الموظف عن بداية الوردية
        /// دون احتساب التأخير وفقاً لسياسة المنشأة.
        /// القيمة الافتراضية 15 دقيقة.
        /// </summary>
        [JsonPropertyName("GracePeriodMinutes")]
        public int GracePeriodMinutes { get; set; } = 15;


        /// <summary>
        /// إجمالي ساعات العمل الفعلية للوردية.
        /// مثال: 6.0 تعني ست ساعات، و 8.5 تعني ثماني ساعات ونصف.
        /// يُستخدم لتحديد مدة العمل ومقارنة ساعات الحضور والانصراف.
        /// </summary>
        [JsonPropertyName("TotalHours")]
        public double TotalHours { get; set; }


        /// <summary>
        /// نوع الوردية لتصنيفها داخل النظام.
        /// أمثلة: صباحي، مسائي، ليلي.
        /// يمكن استخدام هذا التصنيف في تنظيم جداول المناوبات والتقارير.
        /// </summary>
        [JsonPropertyName("ShiftType")]
        public string ShiftType { get; set; } = string.Empty;



        public string DisplayText => $"{ShiftName} ({StartTime} - {EndTime})";

        public override string ToString() => DisplayText;
    }


    /// <summary>
    /// نموذج استجابة بيانات الوردية (Shift Response).
    /// يرث جميع خصائص ShiftCreateRequestModel،
    /// ويضيف المعرفات التي يعيدها الخادم بعد إنشاء الوردية
    /// أو عند استرجاع بياناتها من قاعدة البيانات.
    /// </summary>
    public class ShiftResponseModel : ShiftCreateRequestModel
        {
            /// <summary>
            /// المعرف الفريد للوردية (Primary Key).
            /// يتم إنشاؤه تلقائياً بواسطة قاعدة البيانات.
            /// </summary>
            [JsonPropertyName("ShiftId")]
            public int ShiftId { get; set; }


        [JsonPropertyName("ShiftStatus")]
        public string ShiftStatus { get; set; } = "Active";


        /// <summary>
        /// معرف المنشأة الطبية التي تتبع لها الوردية (Facility Foreign Key).
        /// يُستخدم لربط الوردية بالمنشأة صاحبة جدول المناوبات.
        /// </summary>
        [JsonPropertyName("FacilityId")]
            public int FacilityId { get; set; }
        }



    /// <summary>
    /// نموذج طلب تعديل الوردية بشكل جزئي (PATCH).
    /// لا يحتوي إلا على الحقول التي يريد المستخدم تعديلها.
    /// الحقول التي قيمتها null لا تُرسل إلى الباك إند.
    /// </summary>
    public class ShiftUpdateRequestModel
    {
        [JsonPropertyName("ShiftName")]
        [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
        public string? ShiftName { get; set; }

        [JsonPropertyName("StartTime")]
        [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
        public string? StartTime { get; set; }

        [JsonPropertyName("EndTime")]
        [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
        public string? EndTime { get; set; }

        [JsonPropertyName("GracePeriodMinutes")]
        [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
        public int? GracePeriodMinutes { get; set; }

        [JsonPropertyName("TotalHours")]
        [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
        public double? TotalHours { get; set; }

        [JsonPropertyName("ShiftType")]
        [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
        public string? ShiftType { get; set; }

        [JsonPropertyName("ShiftStatus")]
        [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
        public string? ShiftStatus { get; set; }
    }






}
