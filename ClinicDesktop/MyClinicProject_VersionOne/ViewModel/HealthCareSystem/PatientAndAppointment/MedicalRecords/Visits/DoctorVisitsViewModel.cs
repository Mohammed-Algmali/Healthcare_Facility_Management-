using System;
using System.Collections.ObjectModel;
using System.Threading.Tasks;
using System.Windows;

using MyClinicProject_VersionOne.Command;
using MyClinicProject_VersionOne.Model.Enums;
using MyClinicProject_VersionOne.Services;
using MyClinicProject_VersionOne.View.HealthCareSystem.PatientAndAppointments.Visit;
using MyClinicProject_VersionOne.ViewModel.HealthCareSystem.PatientAndAppointment.MedicalRecords.Diagnosis;

namespace MyClinicProject_VersionOne.ViewModel.HealthCareSystem.PatientAndAppointment.MedicalRecords.Visits
{
    public class DoctorVisitsViewModel : ViewModelBase
    {
        private readonly VisitService _visitService;

        private DateTime? _selectedDate = DateTime.Today;
        private bool _isWaitingTab = true;
        private bool _isLoading;
        private bool _isStartingVisit;
        private string _statusMessage = string.Empty;

        // يميّز آخر طلب تحميل حتى لا تظهر نتائج تاريخ أو تبويب سابق
        private int _latestRequestId;

        // ============================================================
        // 1. قائمة الزيارات والأوامر المرتبطة بالواجهة
        // ============================================================

        public ObservableCollection<VisitListViewModel.VisitRow> VisitsList { get; }

        public RelayCommand RefreshCommand { get; }
        public RelayCommand StartVisitCommand { get; }

        // ============================================================
        // 2. التاريخ والتبويب المحدد
        // ============================================================

        public DateTime? SelectedDate
        {
            get => _selectedDate;
            set
            {
                DateTime? newDate = value?.Date;

                if (_selectedDate == newDate)
                    return;

                _selectedDate = newDate;
                OnPropertyChanged();
                RefreshCommand.RaiseCanExecuteChanged();

                _ = LoadVisitsAsync();
            }
        }

        public bool IsWaitingTab
        {
            get => _isWaitingTab;
            set
            {
                if (value)
                    SelectVisitTab(showWaiting: true);
            }
        }

        public bool IsInProgressTab
        {
            get => !_isWaitingTab;
            set
            {
                if (value)
                    SelectVisitTab(showWaiting: false);
            }
        }

        // ============================================================
        // 3. حالة التحميل والرسالة المعروضة للطبيب
        // ============================================================

        public bool IsLoading
        {
            get => _isLoading;
            private set
            {
                if (_isLoading == value)
                    return;

                _isLoading = value;
                OnPropertyChanged();

                RefreshCommand.RaiseCanExecuteChanged();
                StartVisitCommand.RaiseCanExecuteChanged();
            }
        }

        public string StatusMessage
        {
            get => _statusMessage;
            private set
            {
                _statusMessage = value;
                OnPropertyChanged();
            }
        }

        // ============================================================
        // 4. تهيئة الخدمة والأوامر عند فتح شاشة زيارات الطبيب
        // ============================================================

        public DoctorVisitsViewModel()
        {
            _visitService = new VisitService();
            VisitsList = new ObservableCollection<VisitListViewModel.VisitRow>();

            RefreshCommand = new RelayCommand(
                executeAsync: _ => LoadVisitsAsync(),
                canExecute: _ => !IsLoading && SelectedDate.HasValue
            );

            StartVisitCommand = new RelayCommand(
                executeAsync: ExecuteStartVisitAsync,
                canExecute: CanStartVisit
            );

            // عند فتح الشاشة لأول مرة تظهر قائمة انتظار اليوم
            _ = LoadVisitsAsync();
        }

        // ============================================================
        // 5. الانتقال بين تبويبي الانتظار والكشف
        // ============================================================

        private void SelectVisitTab(bool showWaiting)
        {
            if (_isWaitingTab == showWaiting)
                return;

            _isWaitingTab = showWaiting;

            OnPropertyChanged(nameof(IsWaitingTab));
            OnPropertyChanged(nameof(IsInProgressTab));
            StartVisitCommand.RaiseCanExecuteChanged();

            _ = LoadVisitsAsync();
        }

        // ============================================================
        // 6. تحميل زيارات الطبيب حسب التاريخ والتبويب
        // ============================================================

        private async Task LoadVisitsAsync()
        {
            int requestId = ++_latestRequestId;
            bool showWaiting = IsWaitingTab;

            VisitsList.Clear();

            if (SelectedDate is not DateTime date)
            {
                IsLoading = false;
                StatusMessage = "اختر تاريخ الموعد.";
                return;
            }

            IsLoading = true;
            StatusMessage = showWaiting
                ? "جارٍ تحميل قائمة الانتظار..."
                : "جارٍ تحميل الزيارات قيد الكشف...";

            try
            {
                var (success, visits, error) = showWaiting
                    ? await _visitService.GetMyWaitingVisitsAsync(date)
                    : await _visitService.GetMyInProgressVisitsAsync(date);

                // إذا غيّر الطبيب التاريخ أو التبويب، نعتمد الرد الأحدث
                if (requestId != _latestRequestId)
                    return;

                if (!success || visits == null)
                {
                    StatusMessage = string.IsNullOrWhiteSpace(error)
                        ? "تعذّر تحميل زيارات الطبيب."
                        : error;
                    return;
                }

                foreach (var visit in visits)
                    VisitsList.Add(new VisitListViewModel.VisitRow(visit));

                if (VisitsList.Count == 0)
                {
                    StatusMessage = showWaiting
                        ? "لا توجد زيارات قيد الانتظار في التاريخ المحدد."
                        : "لا توجد زيارات قيد الكشف في التاريخ المحدد.";
                }
                else
                {
                    StatusMessage = string.Empty;
                }
            }
            catch (Exception)
            {
                if (requestId == _latestRequestId)
                    StatusMessage = "تعذّر تحميل زيارات الطبيب.";
            }
            finally
            {
                if (requestId == _latestRequestId)
                    IsLoading = false;
            }
        }

        // ============================================================
        // 7. تحديد متى يتفعّل زر «بدء الكشف»
        // ============================================================

        private bool CanStartVisit(object? parameter)
        {
            var visit = VisitListViewModel.VisitRow.GetVisit(parameter);

            return IsWaitingTab
                && !IsLoading
                && !_isStartingVisit
                && visit != null
                && visit.VisitId > 0
                && string.Equals(
                    visit.VisitStatus?.Trim(),
                    nameof(VisitStatus.Waiting),
                    StringComparison.OrdinalIgnoreCase
                );
        }

        // ============================================================
        // 8. بدء الكشف وفتح نافذة المريض المختار
        // ============================================================

        private async Task ExecuteStartVisitAsync(object? parameter)
        {
            var visit = VisitListViewModel.VisitRow.GetVisit(parameter);

            if (visit == null || !CanStartVisit(parameter))
                return;

            int requestId = _latestRequestId;

            _isStartingVisit = true;
            StartVisitCommand.RaiseCanExecuteChanged();
            StatusMessage = "جارٍ بدء الكشف...";

            try
            {
                var (success, data, error) =
                    await _visitService.StartVisitAsync(visit.VisitId);

                if (!success || data == null || data.VisitId != visit.VisitId)
                {
                    if (requestId == _latestRequestId)
                    {
                        StatusMessage = string.IsNullOrWhiteSpace(error)
                            ? "تعذّر تأكيد بدء الكشف لهذه الزيارة."
                            : error;
                    }

                    return;
                }

                // بعد تأكيد الخادم، نمرّر الزيارة الأصلية إلى نافذة الكشف
                // حتى تُحفظ التشخيصات باستخدام رقم زيارة المريض المختار
                visit.VisitStatus = nameof(VisitStatus.InProgress).ToLowerInvariant();

                try
                {
                    var window = new VisitExaminationView
                    {
                        DataContext = new DiagnosisListViewModel(visit),
                        Owner = Application.Current.MainWindow
                    };

                    window.ShowDialog();
                }
                catch (Exception)
                {
                    await LoadVisitsAsync();
                    StatusMessage = "تم بدء الزيارة، لكن تعذّر فتح نافذة الكشف.";
                    return;
                }

                // بعد إغلاق النافذة، نعرض الحالة الحالية للزيارات من الخادم
                await LoadVisitsAsync();
            }
            catch (Exception)
            {
                if (requestId == _latestRequestId)
                    StatusMessage = "تعذّر التحقق من بدء الكشف لهذه الزيارة.";
            }
            finally
            {
                _isStartingVisit = false;
                StartVisitCommand.RaiseCanExecuteChanged();
            }
        }
    }
}