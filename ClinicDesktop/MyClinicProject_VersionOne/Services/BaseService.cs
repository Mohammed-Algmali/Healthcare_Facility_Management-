using System;
using System.Net;
using System.Net.Http;
using System.Text;
using System.Text.Json;
using System.Threading.Tasks;
using System.Collections.Generic;
using System.Text.Json.Serialization;

namespace MyClinicProject_VersionOne.Services
{
    public abstract  class BaseService
    {
        //  استخدام كائن الاتصال المركزي المشترك لكل الخدمات
        protected readonly HttpClient _client = ApiClient.Instance.Client;

        //
        /// <summary>
        /// إعدادات تحويل JSON القياسية: تجاهل حالة الأحرف والسماح بقراءة الأرقام العشرية المرسلة كنصوص من FastAPI.
        /// </summary>
        private readonly JsonSerializerOptions _jsonOption = new()
        {
            PropertyNameCaseInsensitive = true,                              // تجاهل اختلاف حالة الأحرف بين C# و JSON
            NumberHandling = JsonNumberHandling.AllowReadingFromString       // السماح بتحويل القيم النصية (مثل "120.00") إلى Decimal
        };


        protected async Task<(bool Success,T? Data, string ErrorMessage)> SendPostRequestAsync<T,TRequest>(string endpoint,TRequest payload)
        {
            try
            {
                string jsonPayload = JsonSerializer.Serialize(payload);
                var content = new StringContent(jsonPayload, Encoding.UTF8, "application/json");

                var response = await _client.PostAsync(endpoint, content);

                string responseBody = await response.Content.ReadAsStringAsync();

                // -------------------------------------------------------------
                // الحالة 1: نجاح الإنشاء (Status Code: 200 OK أو 201 Created)
                // -------------------------------------------------------------
                if (response.IsSuccessStatusCode)
                {
                    var data = JsonSerializer.Deserialize<T>(responseBody, _jsonOption);
                    return (true, data, String.Empty);
                }

                //اذا حدث خطا من الخادم نقوم ب تحليل رساله الخطا
                string errorMessage = ExtractErrorMessage(response.StatusCode, responseBody);
                return (false, default, errorMessage);
            }

            catch (HttpRequestException)
            {
                return (false, default, "تعذر الاتصال بالخادم. يرجى التأكد من تشغيل FastAPI.");
            }
            catch (TaskCanceledException)
            {
                return (false, default, "انتهت مهلة انتظار الخادم دون استجابة.");
            }
            catch (Exception ex)
            {
                return (false, default, $"حدث خطأ غير متوقع: {ex.Message}");
            }
        }




        /// <summary>
        /// دالة عامة مشتركة لإرسال طلبات GET وجلب البيانات من أي مسار في FastAPI
        /// الحرف T يمثل المودل المطلوب (مثل: List<FacilityGridItemModel> أو RoleResponseModel)
        /// </summary>
        protected async Task<(bool Success, T? Data, string ErrorMessage)> SendGetRequestAsync<T>(string endpoint)
        {
            try
            {
                // 1. إرسال طلب GET للمسار المحدد
                var response = await _client.GetAsync(endpoint);

                // 2. قراءة نص الرد القادم من الخادم
                string responseBody = await response.Content.ReadAsStringAsync();

                // -------------------------------------------------------------
                // الحالة 1: نجاح جلب البيانات (Status Code: 200 OK)
                // -------------------------------------------------------------
                if (response.IsSuccessStatusCode)
                {
                    var data = JsonSerializer.Deserialize<T>(responseBody, _jsonOption);
                    return (true, data, string.Empty);
                }

                // -------------------------------------------------------------
                // الحالة 2: حدث خطأ من الخادم (مثل 401، 403، 404)
                // -------------------------------------------------------------
                string errorMessage = ExtractErrorMessage(response.StatusCode, responseBody);
                return (false, default, errorMessage);
            }
            catch (HttpRequestException)
            {
                return (false, default, "تعذر الاتصال بالخادم. يرجى التأكد من تشغيل FastAPI.");
            }
            catch (TaskCanceledException)
            {
                return (false, default, "انتهت مهلة انتظار الخادم دون استجابة.");
            }
            catch (Exception ex)
            {
                return (false, default, $"حدث خطأ غير متوقع: {ex.Message}");
            }
        }





        // بدلاً من: Request requestData
        // اكتب TRequest هكذا:
        protected async Task<(bool Success, TResponse? Data, string ErrorMessage)> SendPutRequestAsync<TResponse, TRequest>(
            string endpoint,
            TRequest requestData)
        {
            try
            {
                // 1. تحويل كائن البيانات إلى JSON وتجهيز محتوى الطلب
                string jsonPayload = JsonSerializer.Serialize(requestData, _jsonOption);
                var content = new StringContent(jsonPayload, System.Text.Encoding.UTF8, "application/json");

                // 2. إرسال طلب PUT للمسار المحدد
                var response = await _client.PutAsync(endpoint, content);

                // 3. قراءة نص الرد القادم من الخادم
                string responseBody = await response.Content.ReadAsStringAsync();

                // -------------------------------------------------------------
                // الحالة 1: نجاح التحديث (Status Code: 200 OK)
                // -------------------------------------------------------------
                if (response.IsSuccessStatusCode)
                {
                    var data = JsonSerializer.Deserialize<TResponse>(responseBody, _jsonOption);
                    return (true, data, string.Empty);
                }

                // -------------------------------------------------------------
                // الحالة 2: حدث خطأ من الخادم (400، 401، 403، 404، 422، 500)
                // -------------------------------------------------------------
                string errorMessage = ExtractErrorMessage(response.StatusCode, responseBody);
                return (false, default, errorMessage);
            }
            catch (HttpRequestException)
            {
                return (false, default, "تعذر الاتصال بالخادم. يرجى التأكد من تشغيل FastAPI.");
            }
            catch (TaskCanceledException)
            {
                return (false, default, "انتهت مهلة انتظار الخادم دون استجابة.");
            }
            catch (Exception ex)
            {
                return (false, default, $"حدث خطأ غير متوقع: {ex.Message}");
            }
        }






        /// <summary>
        /// دالة بحث وفلترة وترقيم موحدة لجميع السيرفسات التي ترث من BaseService
        /// </summary>
        /// <typeparam name="TItem">نوع موديل العنصر الواحد في النتائج (مثل SurgeryCatalogModel أو FacilityListModel)</typeparam>
        /// <param name="baseEndpoint">المسار الأساسي في الـ API بدون معاملات (مثل: /medical-records/search)</param>
        /// <param name="filters">قاموس الفلاتر الاختيارية (اسم المعامل وقيمته) ويتم تجاهل الفارغ منها تلقائياً</param>
        /// <param name="page">رقم الصفحة المطلوبة (يبدأ من 1)</param>
        /// <param name="pageSize">عدد السجلات في كل صفحة</param>
        /// <returns>نتيجة الطلب مع كائن الترقيم PagedResponseModel الذي يحتوي على Total و Data</returns>
        protected async Task<(bool Success, PagedResponseModel<TItem>? Data, string ErrorMessage)> SearchPagedAsync<TItem>(
            string baseEndpoint,
            Dictionary<string, string?>? filters = null,
            int page = 1,
            int pageSize = 20)
        {
            // 1. تهيئة قائمة معاملات الرابط وإضافة رقم الصفحة وحجمها كقيم أساسية
            var queryParams = new List<string>
            {
                $"page={page}",
                $"page_size={pageSize}"
            };

            // 2. المرور على الفلاتر المرسلة وإضافة غير الفارغة فقط إلى الرابط
            if (filters != null)
            {
                foreach (var kvp in filters)
                {
                    if (!string.IsNullOrWhiteSpace(kvp.Value))
                    {
                        // ترميز النص (Uri.EscapeDataString) لحماية الأحرف العربية والمسافات داخل الرابط
                        queryParams.Add($"{kvp.Key}={Uri.EscapeDataString(kvp.Value.Trim())}");
                    }
                }
            }

            // 3. تجميع الرابط النهائي مع علامة (?) والفواصل (&) ثم إرسال طلب GET عبر الدالة الموحدة
            string endpoint = $"{baseEndpoint}?{string.Join("&", queryParams)}";
            return await SendGetRequestAsync<PagedResponseModel<TItem>>(endpoint);
        }
        //












        // داله استخراج وتوحيد رساله الخطاء بناء على كود الحاله
        private string ExtractErrorMessage(HttpStatusCode statusCode,string responseBody)
        {

            try
            {
                using var doc = JsonDocument.Parse(responseBody);
                if (doc.RootElement.TryGetProperty("detail", out var detailElement))
                {
                    string? apiDetail = detailElement.GetString();
                    if (!string.IsNullOrEmpty(apiDetail))
                        return apiDetail;
                }
               

            }

            catch
            { }

            return statusCode switch
            {
                HttpStatusCode.Forbidden => "ليس لديك صلاحية الكافيه لتنفيذ هذا  الاجراء ",
                HttpStatusCode.Unauthorized=>"انتهت صلاحيه الجلسه يرجى تسجيل الدخول مجددا",
                HttpStatusCode.Conflict=>"البيانات المدخله موجوده مسبقا في النظام او حدث تعارض",
                HttpStatusCode.BadRequest =>"الطلب غير صالح يرجى التحقق من المدخلات",
                HttpStatusCode.UnprocessableEntity =>"البيانات المدخله غير مطابقه لشروط الخادم",
                 _=>$"statusCode(int)فضل حفظ البيانات رمز الخادم"
            };
                   


            
        }

    }
}
