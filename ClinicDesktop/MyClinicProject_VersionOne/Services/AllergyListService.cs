using System.Collections.Generic;

using System.Threading.Tasks;

namespace MyClinicProject_VersionOne.Services
{
    public class AllergyListService : BaseService
    {
        // جلب جميع مسببات الحساسية المسجلة في قاعدة البيانات
        public async Task<(bool Success, List<AllergyListModel>? Data, string ErrorMessage)> GetAllergiesAsync()
        {
            return await SendGetRequestAsync<List<AllergyListModel>>("/allergies/");
        }

        // إضافة حساسية خاصة بالمريض
        public async Task<(bool Success, PatientAllergyCreateModel? Data, string ErrorMessage)>
            CreatePatientAllergyAsync(PatientAllergyCreateModel newAllergy)
        {
            return await SendPostRequestAsync<
                PatientAllergyCreateModel,
                PatientAllergyCreateModel>(
                "/allergies/patient/",
                newAllergy
            );
        }
        // عرض الحساسيات الخاصة بالمريض
        public async Task<(bool Success,
            List<PatientAllergyListModel>? Data,
            string ErrorMessage)> GetPatientAllergiesAsync(long medicalFileId)
        {
            return await SendGetRequestAsync<List<PatientAllergyListModel>>(
                $"/allergies/patient/{medicalFileId}"
            );
        }

        // جلب درجات خطورة الحساسية لتعبئة الكمبو بوكس
        public async Task<(bool Success, List<string>? Data, string ErrorMessage)>
            GetSeverityOptionsAsync()
        {
            return await SendGetRequestAsync<List<string>>(
                "/allergies/severity-options"
            );
        }
    }
}
