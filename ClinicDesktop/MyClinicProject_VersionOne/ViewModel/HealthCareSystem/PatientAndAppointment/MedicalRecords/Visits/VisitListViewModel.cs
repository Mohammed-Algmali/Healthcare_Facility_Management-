/*using System;
using System.Collections.ObjectModel;
using System.Threading.Tasks;
using System.Windows;

using MyClinicProject_VersionOne.Command;
using MyClinicProject_VersionOne.Model.Enums;
using MyClinicProject_VersionOne.Model.HealthCareSystem.PatientAndAppointment.MedicalRecords.Visits;
using MyClinicProject_VersionOne.Services;

namespace MyClinicProject_VersionOne.ViewModel.HealthCareSystem.PatientAndAppointment.MedicalRecords.Visits
{
    public class VisitListViewModel : ViewModelBase
    {
        private readonly VisitService _visitService;




        private DateTime? _selectedDate = DateTime.Today;
        private bool _isLoading;
        private bool _isCheckingIn;
        private int _latestRequestId;
        private string _statusMessage = string.Empty;

        // بيانات صف واحد في جدول زيارات الاستقبال أو الطبيب
        public class VisitRow : ViewModelBase
        {
            public VisitListItemModel Visit { get; }

            public VisitRow(VisitListItemModel visit)
            {
                Visit = visit;
            }

            // الحقول التي تعرضها أعمدة الجدول
            public long? PatientId => Visit.PatientId;
            public string PatientName => Visit.PatientName;
            public string RecordNumber => Visit.RecordNumber;
            public string DoctorName => Visit.DoctorName;
            public decimal? AppointmentFee => Visit.AppointmentFee;
            public DateTime AppointmentDate => Visit.AppointmentDate;
            public DateTime? VisitCheckinTime => Visit.VisitCheckinTime;
            public string VisitType => Visit.VisitType;

            // تستخدم الواجهة هذه القيمة لتلوين الحالة وإظهار الأزرار
            public string StatusKey =>
                Visit.VisitStatus?.Trim().ToLowerInvariant() ?? string.Empty;

            // النص الذي يظهر في عمود «حالة الزيارة»
            public string VisitStatusText => StatusKey switch
            {
                "scheduled" => "لم يحضر بعد",
                "waiting" => "قيد الانتظار",
                "inprogress" => "قيد الكشف",
                "completed" => "مكتملة",
                "cancelled" => "ملغاة",
                _ => "غير محددة"
            };

            // يظهر زر إعادة الطباعة بعد حضور المريض
            public bool CanReprint =>
                StatusKey == "waiting" ||
                StatusKey == "inprogress" ||
                StatusKey == "completed";

            // تحديث الصف بعد أن يؤكد الخادم نجاح تغيير الحالة
            public void SetStatus(VisitStatus status)
            {
                Visit.VisitStatus = status.ToString().ToLowerInvariant();

                OnPropertyChanged(nameof(StatusKey));
                OnPropertyChanged(nameof(VisitStatusText));
                OnPropertyChanged(nameof(CanReprint));
            }

            // زر الجدول قد يمرر الصف كاملًا أو الزيارة الموجودة بداخله
            public static VisitListItemModel? GetVisit(object? parameter)
            {
                return parameter switch
                {
                    VisitRow row => row.Visit,
                    VisitListItemModel visit => visit,
                    _ => null
                };
            }
        }

        // قائمة الزيارات المعروضة في جدول الاستقبال
        public ObservableCollection<VisitRow> VisitsList { get; }

        public RelayCommand RefreshCommand { get; }
        public RelayCommand ConfirmCheckInCommand { get; }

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

                VisitsList.Clear();
                _ = LoadVisitsAsync();
            }
        }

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
                ConfirmCheckInCommand.RaiseCanExecuteChanged();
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

        public VisitListViewModel()
        {
            _visitService = new VisitService();
            VisitsList = new ObservableCollection<VisitRow>();

            RefreshCommand = new RelayCommand(
                executeAsync: _ => LoadVisitsAsync(),
                canExecute: _ => !IsLoading && !_isCheckingIn && SelectedDate.HasValue
            );

            ConfirmCheckInCommand = new RelayCommand(
                executeAsync: ExecuteConfirmCheckInAsync,
                canExecute: CanConfirmCheckIn
            );

            // عرض زيارات اليوم عند فتح الشاشة
            _ = LoadVisitsAsync();
        }

        private async Task LoadVisitsAsync()
        {
            int requestId = ++_latestRequestId;

            if (SelectedDate is not DateTime date)
            {
                IsLoading = false;
                StatusMessage = "اختر تاريخ الموعد.";
                return;
            }

            IsLoading = true;
            StatusMessage = string.Empty;

            try
            {
                var (success, visits, error) =
                    await _visitService.GetVisitsByDateAsync(date);

                // إذا تغيّر التاريخ أثناء الطلب، نتجاهل نتيجة الطلب السابق
                if (requestId != _latestRequestId)
                    return;

                if (!success || visits == null)
                {
                    StatusMessage = string.IsNullOrWhiteSpace(error)
                        ? "تعذر تحميل زيارات العيادة."
                        : error;
                    return;
                }

                VisitsList.Clear();

                foreach (var visit in visits)
                    VisitsList.Add(new VisitRow(visit));

                if (VisitsList.Count == 0)
                    StatusMessage = "لا توجد زيارات في التاريخ المحدد.";
            }
            catch (Exception)
            {
                if (requestId == _latestRequestId)
                    StatusMessage = "تعذر تحميل زيارات العيادة.";
            }
            finally
            {
                if (requestId == _latestRequestId)
                    IsLoading = false;
            }
        }

        // يتفعّل زر الحضور للزيارة المجدولة فقط
        private bool CanConfirmCheckIn(object? parameter)
        {
            var visit = VisitRow.GetVisit(parameter);

            return !IsLoading
                && !_isCheckingIn
                && visit != null
                && visit.VisitId > 0
                && string.Equals(
                    visit.VisitStatus?.Trim(),
                    nameof(VisitStatus.Scheduled),
                    StringComparison.OrdinalIgnoreCase
                );
        }

        private async Task ExecuteConfirmCheckInAsync(object? parameter)
        {
            var visit = VisitRow.GetVisit(parameter);

            if (visit == null ||
                !CanConfirmCheckIn(parameter) ||
                SelectedDate is not DateTime date)
            {
                return;
            }

            _isCheckingIn = true;
            RefreshCommand.RaiseCanExecuteChanged();
            ConfirmCheckInCommand.RaiseCanExecuteChanged();
            StatusMessage = string.Empty;

            try
            {
                var (success, data, error) =
                    await _visitService.ConfirmCheckInAsync(visit.VisitId);

                if (!success || data == null)
                {
                    string message = string.IsNullOrWhiteSpace(error)
                        ? "تعذر تأكيد حضور المريض."
                        : error;

                    if (SelectedDate == date)
                        StatusMessage = message;

                    MessageBox.Show(
                        message,
                        "تأكيد الحضور",
                        MessageBoxButton.OK,
                        MessageBoxImage.Warning
                    );
                    return;
                }

                if (SelectedDate != date)
                    return;

                // تحديث الصف بعد نجاح الحفظ حتى لو تعذر إعادة تحميل الجدول
                foreach (var row in VisitsList)
                {
                    if (row.Visit.VisitId == visit.VisitId)
                    {
                        row.SetStatus(VisitStatus.Waiting);
                        break;
                    }
                }

                await LoadVisitsAsync();

                if (SelectedDate == date && string.IsNullOrEmpty(StatusMessage))
                {
                    StatusMessage =
                        $"تم تأكيد حضور المريض للموعد رقم {data.AppointmentId}.";
                }
            }
            finally
            {
                _isCheckingIn = false;
                RefreshCommand.RaiseCanExecuteChanged();
                ConfirmCheckInCommand.RaiseCanExecuteChanged();
            }
        }
    }
}*/




using System;
using System.Collections.ObjectModel;
using System.Threading.Tasks;
using System.Windows;

using MyClinicProject_VersionOne.Command;
using MyClinicProject_VersionOne.Model.Enums;
using MyClinicProject_VersionOne.Model.HealthCareSystem.PatientAndAppointment.MedicalRecords.Visits;
using MyClinicProject_VersionOne.Services;

namespace MyClinicProject_VersionOne.ViewModel.HealthCareSystem.PatientAndAppointment.MedicalRecords.Visits
{
    public class VisitListViewModel : ViewModelBase
    {
        private readonly VisitService _visitService;

        // خدمة طباعة فاتورة الموعد
        private readonly AppointmentInvoiceService _invoiceService;

        private DateTime? _selectedDate = DateTime.Today;
        private bool _isLoading;
        private bool _isCheckingIn;
        private int _latestRequestId;
        private string _statusMessage = string.Empty;

        // بيانات صف واحد في جدول زيارات الاستقبال أو الطبيب
        public class VisitRow : ViewModelBase
        {
            public VisitListItemModel Visit { get; }

            public VisitRow(VisitListItemModel visit)
            {
                Visit = visit;
            }

            // الحقول التي تعرضها أعمدة الجدول
            public long? PatientId => Visit.PatientId;
            public string PatientName => Visit.PatientName;
            public string RecordNumber => Visit.RecordNumber;
            public string DoctorName => Visit.DoctorName;
            public decimal? AppointmentFee => Visit.AppointmentFee;
            public DateTime AppointmentDate => Visit.AppointmentDate;
            public DateTime? VisitCheckinTime => Visit.VisitCheckinTime;
            public string VisitType => Visit.VisitType;

            // تستخدم الواجهة هذه القيمة لتلوين الحالة وإظهار الأزرار
            public string StatusKey =>
                Visit.VisitStatus?.Trim().ToLowerInvariant()
                ?? string.Empty;

            // النص الذي يظهر في عمود حالة الزيارة
            public string VisitStatusText => StatusKey switch
            {
                "scheduled" => "لم يحضر بعد",
                "waiting" => "قيد الانتظار",
                "inprogress" => "قيد الكشف",
                "completed" => "مكتملة",
                "cancelled" => "ملغاة",
                _ => "غير محددة"
            };

            // يظهر زر إعادة الطباعة بعد حضور المريض
            public bool CanReprint =>
                StatusKey == "waiting" ||
                StatusKey == "inprogress" ||
                StatusKey == "completed";

            // تحديث الصف بعد أن يؤكد الخادم نجاح تغيير الحالة
            public void SetStatus(VisitStatus status)
            {
                Visit.VisitStatus =
                    status.ToString().ToLowerInvariant();

                OnPropertyChanged(nameof(StatusKey));
                OnPropertyChanged(nameof(VisitStatusText));
                OnPropertyChanged(nameof(CanReprint));
            }

            // زر الجدول قد يمرر الصف كاملًا أو الزيارة الموجودة بداخله
            public static VisitListItemModel? GetVisit(object? parameter)
            {
                return parameter switch
                {
                    VisitRow row => row.Visit,
                    VisitListItemModel visit => visit,
                    _ => null
                };
            }
        }

        // قائمة الزيارات المعروضة في جدول الاستقبال
        public ObservableCollection<VisitRow> VisitsList { get; }

        // الأوامر
        public RelayCommand RefreshCommand { get; }
        public RelayCommand ConfirmCheckInCommand { get; }
        public RelayCommand PrintInvoiceCommand { get; }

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

                VisitsList.Clear();

                _ = LoadVisitsAsync();
            }
        }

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
                ConfirmCheckInCommand.RaiseCanExecuteChanged();
                PrintInvoiceCommand.RaiseCanExecuteChanged();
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

        // Constructor
        public VisitListViewModel()
        {
            _visitService = new VisitService();

            _invoiceService = new AppointmentInvoiceService();

            VisitsList = new ObservableCollection<VisitRow>();

            // تحديث قائمة الزيارات
            RefreshCommand = new RelayCommand(
                executeAsync: _ => LoadVisitsAsync(),
                canExecute: _ =>
                    !IsLoading &&
                    !_isCheckingIn &&
                    SelectedDate.HasValue
            );

            // تأكيد حضور المريض
            ConfirmCheckInCommand = new RelayCommand(
                executeAsync: ExecuteConfirmCheckInAsync,
                canExecute: CanConfirmCheckIn
            );

            // إعادة طباعة فاتورة الموعد
            PrintInvoiceCommand = new RelayCommand(
                executeAsync: ExecutePrintInvoiceAsync,
                canExecute: CanPrintInvoice
            );

            // عرض زيارات اليوم عند فتح الشاشة
            _ = LoadVisitsAsync();
        }

        // ==========================================
        // تحميل زيارات العيادة
        // ==========================================

        private async Task LoadVisitsAsync()
        {
            int requestId = ++_latestRequestId;

            if (SelectedDate is not DateTime date)
            {
                IsLoading = false;

                StatusMessage = "اختر تاريخ الموعد.";

                return;
            }

            IsLoading = true;

            StatusMessage = string.Empty;

            try
            {
                var (success, visits, error) =
                    await _visitService.GetVisitsByDateAsync(date);

                // إذا تغيّر التاريخ أثناء الطلب،
                // نتجاهل نتيجة الطلب السابق
                if (requestId != _latestRequestId)
                    return;

                if (!success || visits == null)
                {
                    StatusMessage = string.IsNullOrWhiteSpace(error)
                        ? "تعذر تحميل زيارات العيادة."
                        : error;

                    return;
                }

                VisitsList.Clear();

                foreach (var visit in visits)
                {
                    VisitsList.Add(new VisitRow(visit));
                }

                if (VisitsList.Count == 0)
                {
                    StatusMessage =
                        "لا توجد زيارات في التاريخ المحدد.";
                }
            }
            catch (Exception)
            {
                if (requestId == _latestRequestId)
                {
                    StatusMessage =
                        "تعذر تحميل زيارات العيادة.";
                }
            }
            finally
            {
                if (requestId == _latestRequestId)
                {
                    IsLoading = false;
                }
            }
        }

        // ==========================================
        // تأكيد حضور المريض
        // ==========================================

        // يتفعّل زر الحضور للزيارة المجدولة فقط
        private bool CanConfirmCheckIn(object? parameter)
        {
            var visit = VisitRow.GetVisit(parameter);

            return !IsLoading
                && !_isCheckingIn
                && visit != null
                && visit.VisitId > 0
                && string.Equals(
                    visit.VisitStatus?.Trim(),
                    nameof(VisitStatus.Scheduled),
                    StringComparison.OrdinalIgnoreCase
                );
        }

        private async Task ExecuteConfirmCheckInAsync(object? parameter)
        {
            var visit = VisitRow.GetVisit(parameter);

            if (visit == null ||
                !CanConfirmCheckIn(parameter) ||
                SelectedDate is not DateTime date)
            {
                return;
            }

            _isCheckingIn = true;

            RefreshCommand.RaiseCanExecuteChanged();
            ConfirmCheckInCommand.RaiseCanExecuteChanged();
            PrintInvoiceCommand.RaiseCanExecuteChanged();

            StatusMessage = string.Empty;

            try
            {
                var (success, data, error) =
                    await _visitService.ConfirmCheckInAsync(
                        visit.VisitId);

                // التحقق من نجاح تأكيد الحضور
                if (!success || data == null)
                {
                    string message = string.IsNullOrWhiteSpace(error)
                        ? "تعذر تأكيد حضور المريض."
                        : error;

                    if (SelectedDate == date)
                    {
                        StatusMessage = message;
                    }

                    MessageBox.Show(
                        message,
                        "تأكيد الحضور",
                        MessageBoxButton.OK,
                        MessageBoxImage.Warning
                    );

                    return;
                }

                // تحديث الجدول إذا لم يتغير التاريخ المحدد
                if (SelectedDate == date)
                {
                    // تحديث الصف بعد نجاح الحفظ
                    // حتى لو تعذر إعادة تحميل الجدول
                    foreach (var row in VisitsList)
                    {
                        if (row.Visit.VisitId == visit.VisitId)
                        {
                            row.SetStatus(VisitStatus.Waiting);

                            break;
                        }
                    }

                    // إعادة تحميل قائمة الزيارات
                    await LoadVisitsAsync();

                    if (SelectedDate == date &&
                        string.IsNullOrEmpty(StatusMessage))
                    {
                        StatusMessage =
                            $"تم تأكيد حضور المريض للموعد رقم {data.AppointmentId}.";
                    }
                }

                // ======================================
                // فتح الفاتورة تلقائيًا بعد نجاح الحضور
                // ======================================

                await PrintInvoiceAsync(visit);
            }
            finally
            {
                _isCheckingIn = false;

                RefreshCommand.RaiseCanExecuteChanged();
                ConfirmCheckInCommand.RaiseCanExecuteChanged();
                PrintInvoiceCommand.RaiseCanExecuteChanged();
            }
        }

        // ==========================================
        // طباعة فاتورة الموعد
        // ==========================================

        // السماح بإعادة الطباعة بعد تأكيد حضور المريض
        private bool CanPrintInvoice(object? parameter)
        {
            var visit = VisitRow.GetVisit(parameter);

            if (visit == null ||
                visit.VisitId <= 0 ||
                IsLoading ||
                _isCheckingIn)
            {
                return false;
            }

            string status =
                visit.VisitStatus?.Trim().ToLowerInvariant()
                ?? string.Empty;

            return status == "waiting"
                || status == "inprogress"
                || status == "completed";
        }

        // تنفيذ أمر إعادة طباعة الفاتورة
        private async Task ExecutePrintInvoiceAsync(object? parameter)
        {
            var visit = VisitRow.GetVisit(parameter);

            if (visit == null || !CanPrintInvoice(parameter))
            {
                return;
            }

            await PrintInvoiceAsync(visit);
        }

        // تجهيز الفاتورة ومعالجة أخطاء الطباعة
        private async Task PrintInvoiceAsync(VisitListItemModel visit)
        {
            try
            {
                await _invoiceService.PrintInvoiceAsync(visit);
            }
            catch (Exception ex)
            {
                MessageBox.Show(
                    ex.Message,
                    "طباعة الفاتورة",
                    MessageBoxButton.OK,
                    MessageBoxImage.Warning
                );
            }
        }
    }
}
