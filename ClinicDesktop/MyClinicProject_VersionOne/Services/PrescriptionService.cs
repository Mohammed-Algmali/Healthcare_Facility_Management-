using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace MyClinicProject_VersionOne.Services
{
    /// <summary>
    /// خدمة الاتصال بمسارات الوصفات الطبية في خادم FastAPI
    /// </summary>
    public class PrescriptionService : BaseService
    {
        /// <summary>
        /// جلب جميع الوصفات الطبية بصيغة الجدول الكامل
        /// </summary>
        public async Task<(bool Success, List<PrescriptionTableResponseModel>? Data, string ErrorMessage)> GetPrescriptionsTableAsync()
        {
            return await SendGetRequestAsync<List<PrescriptionTableResponseModel>>("prescriptions/");
        }





        /// إنشاء وصفة طبية جديدة وإرسالها إلى الخادم مع إرجاع بيانات الوصفة المنشأة.
        /// </summary>
        /// <param name="model">نموذج الوصفة الطبية وعناصرها.</param>
        /// <returns>نتيجة العملية، نموذج الوصفة المرجع من السيرفر، ورسالة الخطأ عند الفشل.</returns>
        public async Task<(bool Success, PrescriptionTableResponseModel? Data, string? ErrorMessage)> CreatePrescriptionAsync(PrescriptionCreateModel model)
        {
            return await SendPostRequestAsync< PrescriptionTableResponseModel, PrescriptionCreateModel>("prescriptions/", model);
        }
    }
}
