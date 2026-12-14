
using System.Collections.ObjectModel;
using System.Threading.Tasks;
using System.Windows;

namespace MyClinicProject_VersionOne.ViewModel.HealthCareSystem.PatientAndAppointment.Patients
{
    public class PatientListViewModel : ViewModelBase
    {
        private readonly PatientService _patientService;

        // القائمة التي سترتبط بالـ DataGrid وتحدث الواجهة تلقائياً
        public ObservableCollection<PatientListModel> PatientsList { get; set; }

        // مؤشر التحميل
        private bool _isLoading;
        public bool IsLoading
        {
            get => _isLoading;
            set
            {
                _isLoading = value;
                OnPropertyChanged(nameof(IsLoading));
            }
        }



        //هذي اضافتها انا موخراًً
        // جلب فصيلة الدم وحالة التدخين للمريض المحدد قبل فتح ملفه
        public async Task<bool> LoadMedicalHistoryAsync(PatientListModel patient)
        {
            var (success, details, errorMessage) =
                await _patientService.GetPatientByIdAsync(patient.PatientId);

            if (!success || details is null)
            {
                MessageBox.Show(
                    string.IsNullOrWhiteSpace(errorMessage)
                        ? "تعذر جلب بيانات الملف الطبي."
                        : errorMessage,
                    "الملف الطبي",
                    MessageBoxButton.OK,
                    MessageBoxImage.Warning);

                return false;
            }

            patient.BloodGroup = details.BloodGroup;
            patient.SmokingStatus = details.SmokingStatus;
            // للتأكد من القيم التي وصلت من السيرفر قبل فتح الملف
            return true;

        }


        // أمر إعادة تحميل البيانات
        public RelayCommand RefreshCommand { get; }
        public RelayCommand EditPatientCommand { get; }
        public RelayCommand ViewMedicalRecordCommand { get; }




        public PatientListViewModel()
        {
            _patientService = new PatientService();
            PatientsList = new ObservableCollection<PatientListModel>();

            RefreshCommand = new RelayCommand(
                async _ => await LoadPatientsAsync()
            );

            EditPatientCommand = new RelayCommand(OpenEditPatientAsync);
            ViewMedicalRecordCommand = new RelayCommand(OpenMedicalRecordAsync);

            _ = LoadPatientsAsync();
        } // هنا ينتهي الـ constructor

        // فتح الملف الطبي بعد جلب فصيلة الدم وحالة التدخين للمريض المحدد
        private async Task OpenMedicalRecordAsync(object? parameter)
        {
            if (parameter is not PatientListModel patient)
                return;

            if (Application.Current.MainWindow?.DataContext is not DashboardViewModel dashboard)
            {
                MessageBox.Show("تعذر الوصول إلى لوحة التحكم.");
                return;
            }

            if (await LoadMedicalHistoryAsync(patient))
            {
                dashboard.CurrentView = new MedicalRecordView(patient);
            }
        }


        /*public PatientListViewModel()
        {
            ViewMedicalRecordCommand = new RelayCommand(OpenMedicalRecordAsync);
            _patientService = new PatientService();
            PatientsList = new ObservableCollection<PatientListModel>();

            RefreshCommand = new RelayCommand(
                async _ => await LoadPatientsAsync()
            );

            // فتح الملف الطبي للمريض المحدد بعد جلب فصيلة الدم وحالة التدخين
            private async Task OpenMedicalRecordAsync(object? parameter)
            {
                if (parameter is not PatientListModel patient)
                    return;

                if (Application.Current.MainWindow?.DataContext is not DashboardViewModel dashboard)
                {
                    MessageBox.Show("تعذر الوصول إلى لوحة التحكم.");
                    return;
                }

                if (await LoadMedicalHistoryAsync(patient))
                {
                    dashboard.CurrentView = new MedicalRecordView(patient);
                }
            }

            EditPatientCommand = new RelayCommand(OpenEditPatientAsync);

            _ = LoadPatientsAsync();
        } // هنا ينتهي الـ constructor*/

        private async Task OpenEditPatientAsync(object? parameter)
        {
            if (parameter is not long userId || userId <= 0)
                return;

            var (success, patient, errorMessage) =
                await _patientService.GetPatientByIdAsync(userId);

            if (!success || patient is null)
            {
                MessageBox.Show(
                    string.IsNullOrWhiteSpace(errorMessage)
                        ? "تعذر جلب بيانات المريض."
                        : errorMessage,
                    "تعديل المريض",
                    MessageBoxButton.OK,
                    MessageBoxImage.Warning);
                return;
            }

            var window = new EditPatientView
            {
                DataContext = new PatientUpdateViewModel(patient)
            };

            if (window.ShowDialog() == true)
                await LoadPatientsAsync();
        }

        // جلب المرضى من السيرفس وتعبئة القائمة
        public async Task LoadPatientsAsync()
        {
            IsLoading = true;

            // استدعاء الدالة من PatientService
            var (success, data, errorMessage) =
                await _patientService.GetPatientsAsync();

            IsLoading = false;

            if (success && data != null)
            {
                // تفريغ البيانات القديمة وإضافة البيانات الجديدة
                PatientsList.Clear();

                foreach (var item in data)
                {
                    PatientsList.Add(item);
                }
            }
            else
            {
                MessageBox.Show(
                    errorMessage,
                    "تنبيه",
                    MessageBoxButton.OK,
                    MessageBoxImage.Warning
                );
            }
        }
    }
}
