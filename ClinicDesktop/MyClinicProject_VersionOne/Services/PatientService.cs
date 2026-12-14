
using System.Collections.Generic;
using System.Threading.Tasks;

namespace MyClinicProject_VersionOne.Services
{
    // يرث وظائف إرسال الطلبات ومعالجة الأخطاء من BaseService
    public class PatientService : BaseService
    {
        // عنوان إضافة المريض في FastAPI

        // إضافة مريض جديد
        public async Task<(bool Success, PatientCreateResponseModel? Data, string ErrorMessage)> CreatePatientAsync(PatientCreateModel newPatient)
        {
            return await SendPostRequestAsync<PatientCreateResponseModel, PatientCreateModel>("/patients/", newPatient);
        }
        // جلب الملرضى المسجلين في العياده 
        public async Task<(bool Success, List<PatientListModel>? Data, string ErrorMessage)> GetPatientsAsync()
        {
            return await SendGetRequestAsync<List<PatientListModel>>("/patients/");
        }

        // ============================================================
        // 3. جلب بيانات مريض محدد لتعبئة واجهة التعديل
        // ============================================================
        public async Task<(bool Success, PatientDetailModel? Data, string ErrorMessage)>
            GetPatientByIdAsync(long userId)
        {
            return await SendGetRequestAsync<PatientDetailModel>(
                $"/patients/{userId}"
            );
        }

        // ============================================================
        // 4. تعديل بيانات المريض والملف الطبي
        // ============================================================
        public async Task<(bool Success, PatientDetailModel? Data, string ErrorMessage)>
            UpdatePatientAsync(long userId, PatientUpdateModel patient)
        {
            return await SendPutRequestAsync<PatientDetailModel, PatientUpdateModel>(
                $"/patients/{userId}",
                patient
            );
        }

        // ============================================================
        // 5. حفظ بيانات التاريخ المرضي للملف الطبي المحدد
        // ============================================================
        public async Task<(bool Success, Dictionary<string, bool>? Data, string ErrorMessage)>
            SaveMedicalHistoryAsync(long medicalFileId, MedicalHistoryUpdateModel data)
        {
            return await SendPutRequestAsync<Dictionary<string, bool>, MedicalHistoryUpdateModel>(
                $"/medical-files/{medicalFileId}/history",
                data
            );
        }
    }
}
