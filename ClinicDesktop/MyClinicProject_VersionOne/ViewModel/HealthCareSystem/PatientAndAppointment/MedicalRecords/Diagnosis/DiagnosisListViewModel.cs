using System;
using System.Collections.ObjectModel;
using System.Threading.Tasks;
using MyClinicProject_VersionOne.Services;
using MyClinicProject_VersionOne.Command;
using System.Collections.Generic;
using MyClinicProject_VersionOne.Model.HealthCareSystem.PatientAndAppointment.MedicalRecords.Diagnosis;
using MyClinicProject_VersionOne.Model.HealthCareSystem.PatientAndAppointment.MedicalRecords.Visits;

namespace MyClinicProject_VersionOne.ViewModel.HealthCareSystem.PatientAndAppointment.MedicalRecords.Diagnosis
{
    public class DiagnosisListViewModel : ViewModelBase
    {
        private readonly DiagnosisService _diagnosisService;


        // اسم المريض الذي سيظهر أعلى نافذة الكشف.
        public string PatientName { get; } = string.Empty;

        // رقم الملف الطبي للمريض صاحب الزيارة.
        public string RecordNumber { get; } = string.Empty;
        // ============================================================
        // 1. القوائم المعروضة في تبويب التشخيصات
        // ============================================================

        // كتالوج التشخيصات الذي يختار منه الطبيب في الـ ComboBox.
        public ObservableCollection<DiagnosisListModel> Diagnoses { get; }

        // التشخيصات المحفوظة للزيارة الحالية والمعروضة في الـ DataGrid.
        public ObservableCollection<PatientDiagnosisListModel> VisitDiagnoses { get; }

        // أنواع التشخيص: المفتاح يُرسل إلى FastAPI والنص العربي يظهر للطبيب.
        public IReadOnlyDictionary<string, string> DiagnosisTypes { get; } =
            new Dictionary<string, string>
            {
            { "Preliminary", "أولي" },
            { "Final", "نهائي" },
            { "Differential", "تفريقي" }
            };

        // حالات التشخيص التي يختار منها الطبيب أثناء الكشف.
        public IReadOnlyDictionary<string, string> DiagnosisStatuses { get; } =
            new Dictionary<string, string>
            {
            { "Active", "نشط" },
            { "Stable", "مستقر" },
            { "Resolved", "تم الشفاء" }
            };

        // ============================================================
        // 2. بيانات الزيارة وحقول إدخال التشخيص
        // ============================================================

        private long _visitId;

        // ترسل نافذة الكشف رقم الزيارة إلى هذه الخاصية عند فتح التبويب.
        public long VisitId
        {
            get => _visitId;
            set
            {
                if (_visitId == value)
                    return;

                _visitId = value;

                // عند الانتقال لزيارة أخرى، نفرّغ بيانات الزيارة السابقة من الشاشة.
                VisitDiagnoses.Clear();
                ResetDiagnosisForm();
                SaveMessage = string.Empty;

                OnPropertyChanged();
                AddDiagnosisCommand.RaiseCanExecuteChanged();
            }
        }

        private int? _selectedDiagnosisId;

        // رقم التشخيص المختار من الكتالوج.
        public int? SelectedDiagnosisId
        {
            get => _selectedDiagnosisId;
            set
            {
                if (_selectedDiagnosisId == value)
                    return;

                _selectedDiagnosisId = value;
                OnPropertyChanged();
                AddDiagnosisCommand.RaiseCanExecuteChanged();
            }
        }

        private string _selectedDiagnosisType = "Preliminary";

        // قيمة Tag لنوع التشخيص المختار: Preliminary أو Final أو Differential.
        public string SelectedDiagnosisType
        {
            get => _selectedDiagnosisType;
            set
            {
                if (_selectedDiagnosisType == value)
                    return;

                _selectedDiagnosisType = value;
                OnPropertyChanged();
                AddDiagnosisCommand.RaiseCanExecuteChanged();
            }
        }

        private string _selectedDiagnosisStatus = "Active";

        // قيمة Tag لحالة التشخيص المختارة: Active أو Stable أو Resolved.
        public string SelectedDiagnosisStatus
        {
            get => _selectedDiagnosisStatus;
            set
            {
                if (_selectedDiagnosisStatus == value)
                    return;

                _selectedDiagnosisStatus = value;
                OnPropertyChanged();
                AddDiagnosisCommand.RaiseCanExecuteChanged();
            }
        }

        private string _diagnosisNotes = string.Empty;

        // الملاحظات اختيارية وتخص التشخيص الجاري إدخاله.
        public string DiagnosisNotes
        {
            get => _diagnosisNotes;
            set
            {
                _diagnosisNotes = value ?? string.Empty;
                OnPropertyChanged();
            }
        }

        // ============================================================
        // 3. حالة الحفظ ورسالة الواجهة
        // ============================================================

        private bool _isSaving;

        // الواجهة تربط IsEnabled بهذه الخاصية لمنع تكرار الضغط أثناء الحفظ.
        public bool CanEditDiagnosis => !_isSaving;

        private string _saveMessage = string.Empty;

        public string SaveMessage
        {
            get => _saveMessage;
            private set
            {
                _saveMessage = value;
                OnPropertyChanged();
            }
        }

        public RelayCommand AddDiagnosisCommand { get; }

        // ============================================================
        // 4. تهيئة الخدمة والقوائم وأمر الإضافة
        // ============================================================

        public DiagnosisListViewModel()
        {
            _diagnosisService = new DiagnosisService();

            Diagnoses = new ObservableCollection<DiagnosisListModel>();
            VisitDiagnoses = new ObservableCollection<PatientDiagnosisListModel>();

            AddDiagnosisCommand = new RelayCommand(
                executeAsync: _ => AddDiagnosisAsync(),
                canExecute: _ => CanAddDiagnosis()
            );

            // تعبئة قائمة أسماء التشخيصات عند فتح التبويب.
            _ = LoadDiagnosesAsync();
        }

        // تجهيز بيانات المريض وربط التشخيصات بالزيارة التي فتحها الطبيب.
        public DiagnosisListViewModel(VisitListItemModel visit) : this()
        {
            PatientName = visit.PatientName;
            RecordNumber = visit.RecordNumber;
            VisitId = visit.VisitId;
        }
        // ============================================================
        // 5. تحميل كتالوج التشخيصات من FastAPI
        // ============================================================

        private async Task LoadDiagnosesAsync()
        {
            try
            {
                var (success, diagnoses, error) =
                    await _diagnosisService.GetDiagnosesAsync();

                if (!success || diagnoses == null)
                {
                    SaveMessage = string.IsNullOrWhiteSpace(error)
                        ? "تعذّر تحميل قائمة التشخيصات."
                        : error;
                    return;
                }

                Diagnoses.Clear();

                foreach (var diagnosis in diagnoses)
                    Diagnoses.Add(diagnosis);
            }
            catch (Exception)
            {
                SaveMessage = "تعذّر الاتصال بالخادم لتحميل قائمة التشخيصات.";
            }
        }

        // ============================================================
        // 6. تحديد متى يتفعّل زر «إضافة تشخيص»
        // ============================================================

        private bool CanAddDiagnosis()
        {
            return !_isSaving
                && VisitId > 0
                && SelectedDiagnosisId is > 0
                && !string.IsNullOrWhiteSpace(SelectedDiagnosisType)
                && !string.IsNullOrWhiteSpace(SelectedDiagnosisStatus);
        }

        // ============================================================
        // 7. حفظ التشخيص للزيارة الحالية وإظهار الصف في الجدول
        // ============================================================

        private async Task AddDiagnosisAsync()
        {
            if (!CanAddDiagnosis() || SelectedDiagnosisId is not int diagnosisId)
                return;

            var request = new PatientDiagnosisCreateModel
            {
                VisitId = VisitId,
                DiagnosisCatalogId = diagnosisId,
                DiagnosisType = SelectedDiagnosisType,
                Status = SelectedDiagnosisStatus,
                Notes = string.IsNullOrWhiteSpace(DiagnosisNotes)
                    ? null
                    : DiagnosisNotes.Trim()
            };

            SetSavingState(true);
            SaveMessage = string.Empty;

            try
            {
                var (success, saved, error) =
                    await _diagnosisService.CreatePatientDiagnosisAsync(request);

                // إذا تغيّرت الزيارة أثناء الطلب، يخص هذا الرد الزيارة السابقة.
                if (VisitId != request.VisitId)
                    return;

                if (!success || saved == null)
                {
                    SaveMessage = string.IsNullOrWhiteSpace(error)
                        ? "تعذّر حفظ التشخيص."
                        : error;
                    return;
                }

                // نضيف الصف الذي أعاده السيرفر بعد نجاح الحفظ.
                VisitDiagnoses.Add(saved);

                ResetDiagnosisForm();
                SaveMessage = "تمت إضافة التشخيص.";
            }
            catch (Exception)
            {
                if (VisitId == request.VisitId)
                    SaveMessage = "تعذّر إكمال طلب حفظ التشخيص.";
            }
            finally
            {
                SetSavingState(false);
            }
        }

        // تحديث حالة حقول الإدخال وزر الإضافة عند بدء الحفظ وانتهائه.
        private void SetSavingState(bool isSaving)
        {
            _isSaving = isSaving;
            OnPropertyChanged(nameof(CanEditDiagnosis));
            AddDiagnosisCommand.RaiseCanExecuteChanged();
        }

        // تجهيز الحقول لتسجيل تشخيص آخر مع الاحتفاظ برقم الزيارة الحالية.
        private void ResetDiagnosisForm()
        {
            SelectedDiagnosisId = null;
            SelectedDiagnosisType = "Preliminary";
            SelectedDiagnosisStatus = "Active";
            DiagnosisNotes = string.Empty;
        }
    }
}