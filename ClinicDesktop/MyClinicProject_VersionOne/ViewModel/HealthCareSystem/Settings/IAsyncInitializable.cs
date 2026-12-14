
using System.Threading.Tasks;

namespace MyClinicProject_VersionOne.ViewModel.HealthCareSystem.Settings
{
    /// <summary>
    /// عقد موحّد لكل Tab ViewModel يحتاج تحميل بيانات غير متزامنة عند فتحه لأول مرة.
    /// </summary>
    public interface IAsyncInitializable
    {
        Task EnsureLoadedAsync();
    }
}
