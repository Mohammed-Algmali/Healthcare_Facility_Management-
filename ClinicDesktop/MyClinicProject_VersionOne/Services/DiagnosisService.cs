using System.Collections.Generic;
using System.Threading.Tasks;
using MyClinicProject_VersionOne.Model.HealthCareSystem.PatientAndAppointment.MedicalRecords.Diagnosis;

namespace MyClinicProject_VersionOne.Services
{
    internal class DiagnosisService : BaseService
    {
        // جلب كتالوج التشخيصات من FastAPI لعرضه في واجهة التشخيصات.
        public async Task<(bool Success, List<DiagnosisListModel>? Data, string ErrorMessage)>
            GetDiagnosesAsync()
        {
            return await SendGetRequestAsync<List<DiagnosisListModel>>(
                "/diagnoses/"
            );
        }
        // إرسال التشخيص الذي اختاره الطبيب للزيارة الحالية، وإرجاع الصف المحفوظ لعرضه في الجدول.
        public async Task<(bool Success, PatientDiagnosisListModel? Data, string ErrorMessage)>
            CreatePatientDiagnosisAsync(PatientDiagnosisCreateModel newDiagnosis)
        {
            return await SendPostRequestAsync<PatientDiagnosisListModel, PatientDiagnosisCreateModel>(
                "/diagnoses/patient/",
                newDiagnosis
            );
        }
    }
}