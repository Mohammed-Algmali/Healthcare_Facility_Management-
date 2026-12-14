using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Text.Json.Serialization;

namespace MyClinicProject_VersionOne.Model.BaseModel
{
    /// <summary>
    /// نموذج عام موحد لاستقبال نتائج البحث والترقيم (Pagination) من FastAPI لأي جدول في النظام
    /// </summary>
    /// <typeparam name="T">نوع موديل السجل الواحد (مثل SurgeryCatalogModel أو FacilityListModel)</typeparam>
    public class PagedResponseModel<T>
    {
        /// <summary>
        /// العدد الإجمالي للسجلات المطابقة للبحث في قاعدة البيانات
        /// </summary>
        [JsonPropertyName("total")]
        public int Total { get; set; }

        /// <summary>
        /// رقم الصفحة الحالية
        /// </summary>
        [JsonPropertyName("page")]
        public int Page { get; set; }

        /// <summary>
        /// عدد السجلات المعروضة في الصفحة الواحدة
        /// </summary>
        [JsonPropertyName("page_size")]
        public int PageSize { get; set; }

        /// <summary>
        /// قائمة العناصر المرجعة في الصفحة الحالية
        /// </summary>
        [JsonPropertyName("data")]
        public List<T> Data { get; set; } = new List<T>();
    }
}
