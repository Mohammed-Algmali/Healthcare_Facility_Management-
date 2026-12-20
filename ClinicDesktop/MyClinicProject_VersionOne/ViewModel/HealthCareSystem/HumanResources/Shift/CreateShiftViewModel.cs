
using System;
using System.Collections.ObjectModel;
using System.Threading.Tasks;
using System.Windows;
using MyClinicProject_VersionOne.Helpers;

namespace MyClinicProject_VersionOne.ViewModel.HealthCareSystem.HumanResources.Shift
{
    /// <summary>
    /// نموذج العرض الخاص بإنشاء وردية جديدة.
    /// مسؤول عن إدخال البيانات والتحقق منها وإرسالها إلى الباك إند.
    /// </summary>
    public class CreateShiftViewModel : ViewModelBase
    {
        // خدمة الاتصال المسؤولة عن إرسال طلبات الورديات إلى خادم FastAPI
        private readonly ShiftService _shiftService;

        // =====================================================================
        // 1. المتغيرات الخاصة لتخزين القيم في الذاكرة
        // =====================================================================

        private bool _isLoading = false;
        private string _statusMessage = string.Empty;
        private bool _isSuccess = false;

        private string _shiftName = string.Empty;
        private string _startTime = "08:00:00";
        private string _endTime = "14:00:00";
        private int _gracePeriodMinutes = 15;
        private double _totalHours = 6.0;
        private string _selectedShiftType = "صباحية";

        // =====================================================================
        // 2. خصائص البيانات المرتبطة بالواجهة
        // =====================================================================

        /// <summary>
        /// اسم الوردية.
        /// </summary>
        public string ShiftName
        {
            get => _shiftName;
            set
            {
                _shiftName = value ?? string.Empty;
                OnPropertyChanged();
                SaveShiftCommand?.RaiseCanExecuteChanged();
            }
        }

        /// <summary>
        /// وقت بداية الوردية.
        /// </summary>
        public string StartTime
        {
            get => _startTime;
            set
            {
                _startTime = value ?? string.Empty;
                OnPropertyChanged();
                CalculateTotalHours();
            }
        }

        /// <summary>
        /// وقت نهاية الوردية.
        /// </summary>
        public string EndTime
        {
            get => _endTime;
            set
            {
                _endTime = value ?? string.Empty;
                OnPropertyChanged();
                CalculateTotalHours();
            }
        }

        /// <summary>
        /// عدد دقائق السماح بالتأخير.
        /// </summary>
        public int GracePeriodMinutes
        {
            get => _gracePeriodMinutes;
            set
            {
                _gracePeriodMinutes = value;
                OnPropertyChanged();
            }
        }

        /// <summary>
        /// إجمالي ساعات العمل المحسوبة تلقائياً.
        /// </summary>
        public double TotalHours
        {
            get => _totalHours;
            set
            {
                _totalHours = value;
                OnPropertyChanged();
            }
        }

        /// <summary>
        /// نوع الوردية المختار.
        /// </summary>
        public string SelectedShiftType
        {
            get => _selectedShiftType;
            set
            {
                if (_selectedShiftType != value)
                {
                    _selectedShiftType = value;
                    OnPropertyChanged();
                }
            }
        }

        /// <summary>
        /// مؤشر التحميل أثناء الاتصال بالسيرفر.
        /// </summary>
        public bool IsLoading
        {
            get => _isLoading;
            set
            {
                _isLoading = value;
                OnPropertyChanged();
                SaveShiftCommand?.RaiseCanExecuteChanged();
            }
        }

        /// <summary>
        /// رسالة نتيجة عملية إنشاء الوردية.
        /// </summary>
        public string StatusMessage
        {
            get => _statusMessage;
            set
            {
                _statusMessage = value;
                OnPropertyChanged();
            }
        }

        /// <summary>
        /// تحديد نجاح أو فشل عملية إنشاء الوردية.
        /// </summary>
        public bool IsSuccess
        {
            get => _isSuccess;
            set
            {
                _isSuccess = value;
                OnPropertyChanged();
            }
        }

        /// <summary>
        /// دالة يتم استدعاؤها عند نجاح الإنشاء لإغلاق نافذة الإضافة.
        /// تقوم شاشة القائمة بربطها مع DialogResult.
        /// </summary>
        public Action? CloseWithSuccess { get; set; }

        // =====================================================================
        // 3. القوائم والأوامر
        // =====================================================================

        /// <summary>
        /// أنواع الورديات المتاحة.
        /// </summary>
        public ObservableCollection<string> ShiftTypesList { get; set; }

        /// <summary>
        /// أمر حفظ الوردية الجديدة.
        /// </summary>
        public RelayCommand SaveShiftCommand { get; }

        /// <summary>
        /// أمر إلغاء إنشاء الوردية وإغلاق النافذة.
        /// </summary>
        public RelayCommand CancelCommand { get; }

        /// <summary>
        /// أمر إعادة ضبط حقول النموذج.
        /// </summary>
        public RelayCommand ResetFormCommand { get; }

        // =====================================================================
        // 4. المُنشئ
        // =====================================================================

        public CreateShiftViewModel()
        {
            // تهيئة خدمة الورديات
            _shiftService = new ShiftService();

            // تعبئة قائمة أنواع الورديات
            ShiftTypesList = new ObservableCollection<string>
            {
                "صباحية",
                "مسائية",
                "ليلية"
            };

            // ربط أمر الحفظ بدالة التنفيذ غير المتزامنة
            SaveShiftCommand = new RelayCommand(
                executeAsync: async param => await ExecuteSaveShiftAsync(),
                canExecute: param => CanSaveShift()
            );

            // ربط أمر الإلغاء
            CancelCommand = new RelayCommand(param =>
            {
                // إعادة ضبط النموذج
                ResetForm();

                // إغلاق نافذة الإنشاء عند استلام النافذة كمعامل
                if (param is Window window)
                {
                    window.Close();
                }
            });

            // ربط أمر إعادة ضبط الحقول
            ResetFormCommand = new RelayCommand(
                execute: param => ResetForm()
            );
        }

        // =====================================================================
        // 5. التحقق من إمكانية الحفظ
        // =====================================================================

        /// <summary>
        /// لا يسمح بالحفظ إذا كان الاسم فارغاً أو كانت العملية قيد التنفيذ.
        /// </summary>
        private bool CanSaveShift()
        {
            return !IsLoading &&
                   !string.IsNullOrWhiteSpace(ShiftName);
        }

        // =====================================================================
        // 6. إنشاء وردية جديدة
        // =====================================================================

        /// <summary>
        /// تجميع بيانات الوردية وإرسالها إلى الباك إند.
        /// </summary>
        private async Task ExecuteSaveShiftAsync()
        {
            // إعادة تهيئة رسائل العملية
            StatusMessage = string.Empty;
            IsSuccess = false;

            // تفعيل مؤشر التحميل وتعطيل زر الحفظ
            IsLoading = true;

            try
            {
                // تجهيز بيانات طلب إنشاء الوردية
                var newShift = new ShiftCreateRequestModel
                {
                    ShiftName = ShiftName.Trim(),
                    StartTime = StartTime.Trim(),
                    EndTime = EndTime.Trim(),
                    GracePeriodMinutes = GracePeriodMinutes,
                    TotalHours = TotalHours,
                    ShiftType = SelectedShiftType
                };

                // إرسال الطلب إلى الباك إند
                var (success, data, error) =
                    await _shiftService.CreateShiftAsync(newShift);

                if (success && data != null)
                {
                    // تسجيل نجاح العملية
                    IsSuccess = true;

                    // تحديد رسالة النجاح
                    StatusMessage =
                        $"تم حفظ الوردية ({data.ShiftName}) بنجاح.";

                    // عرض إشعار النجاح الموحد
                    ToastNotificationWindow.ShowToast(
                        StatusMessage,
                        isError: false
                    );

                    // إغلاق نافذة الإنشاء وإبلاغ شاشة القائمة بنجاح الحفظ
                    CloseWithSuccess?.Invoke();
                }
                else
                {
                    // تحديد فشل العملية
                    IsSuccess = false;

                    // الاحتفاظ برسالة الخطأ القادمة من الخدمة
                    StatusMessage = string.IsNullOrWhiteSpace(error)
                        ? "تعذر حفظ الوردية الجديدة."
                        : error;

                    // عرض إشعار الخطأ الموحد
                    ToastNotificationWindow.ShowToast(
                        StatusMessage,
                        isError: true
                    );
                }
            }
            catch
            {
                // التعامل مع الأخطاء غير المتوقعة
                IsSuccess = false;

                StatusMessage =
                    "حدث خطأ غير متوقع أثناء محاولة حفظ الوردية.";

                // عرض إشعار الخطأ الموحد
                ToastNotificationWindow.ShowToast(
                    StatusMessage,
                    isError: true
                );
            }
            finally
            {
                // إيقاف مؤشر التحميل في جميع الحالات
                IsLoading = false;
            }
        }

        // =====================================================================
        // 7. حساب إجمالي ساعات العمل
        // =====================================================================

        /// <summary>
        /// حساب الفرق بين وقت البداية والنهاية،
        /// مع دعم الورديات التي تتجاوز منتصف الليل.
        /// </summary>
        private void CalculateTotalHours()
        {
            if (TimeSpan.TryParse(StartTime, out var start) &&
                TimeSpan.TryParse(EndTime, out var end))
            {
                // إذا كان وقت النهاية أقل من البداية، فالوردية تمتد لليوم التالي
                var duration = end >= start
                    ? (end - start).TotalHours
                    : (end.Add(TimeSpan.FromHours(24)) - start).TotalHours;

                TotalHours = Math.Round(duration, 2);
            }
        }

        // =====================================================================
        // 8. إعادة ضبط النموذج
        // =====================================================================

        /// <summary>
        /// إعادة الحقول إلى قيمها الافتراضية.
        /// </summary>
        public void ResetForm()
        {
            ShiftName = string.Empty;
            StartTime = "08:00:00";
            EndTime = "14:00:00";
            GracePeriodMinutes = 15;
            TotalHours = 6.0;
            SelectedShiftType = "صباحية";
            StatusMessage = string.Empty;
            IsSuccess = false;
        }
    }
}
