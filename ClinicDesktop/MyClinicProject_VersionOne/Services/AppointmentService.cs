using System.Threading.Tasks;
using MyClinicProject_VersionOne.Model.HealthCareSystem.PatientAndAppointment.Appointment;

namespace MyClinicProject_VersionOne.Services
{
    public class AppointmentService : BaseService
    {
        public Task<(bool Success, AppointmentCreateResponseModel? Data, string ErrorMessage)>
            CreateAppointmentAsync(AppointmentCreateModel appointment)
        {
            return SendPostRequestAsync<AppointmentCreateResponseModel, AppointmentCreateModel>(
                "/appointments/",
                appointment
            );
        }
    }
}