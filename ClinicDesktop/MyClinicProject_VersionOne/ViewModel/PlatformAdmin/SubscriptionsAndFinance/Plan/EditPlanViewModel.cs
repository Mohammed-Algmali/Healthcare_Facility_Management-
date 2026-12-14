using System;
using System.Collections.ObjectModel;
using System.Globalization;
using System.Linq;
using System.Threading.Tasks;
using System.Windows;

namespace MyClinicProject_VersionOne.ViewModel.PlatformAdmin.SubscriptionsAndFinance.Plan
{
    /// <summary>
    /// نموذج العرض (ViewModel) الخاص بنافذة تعديل باقة اشتراك موجودة وأسعارها (EditPlanView).
    /// يتولى تعبئة البيانات الحالية للباقة، التحقق من المدخلات، وتحديث الباقة وأسعارها الثلاثة في الخادم.
    /// </summary>
    public class EditPlanViewModel : ViewModelBase
    {
        private readonly SubscriptionService _subscriptionService;      // خدمة الاتصال بـ FastAPI
        private readonly PlanResponseModel _originalPlan;               // نسخة الباقة الأصلية قبل التعديل

        /// <summary>
        /// الباقة المحدّثة المرجعة من الخادم بعد نجاح الحفظ (لتحديث البطاقة في PlanListViewModel محلياً).
        /// </summary>
        public PlanResponseModel? UpdatedPlan { get; private set; }

        /// <summary>
        /// خيارات حالة الباقة المتاحة في القائمة المنسدلة.
        /// </summary>
        public ObservableCollection<string> StatusOptions { get; } = new() { "Active", "Inactive" };

        #region خصائص بيانات الباقة القابلة للتعديل

        private string _planName = string.Empty;
        /// <summary>اسم الباقة المعدّل.</summary>
        public string PlanName { get => _planName; set { _planName = value; OnPropertyChanged(); } }

        private string _planDescription = string.Empty;
        /// <summary>وصف الباقة ومميزاتها.</summary>
        public string PlanDescription { get => _planDescription; set { _planDescription = value; OnPropertyChanged(); } }

        private int _allowedBranches = 1;
        /// <summary>الحد الأقصى لعدد الفروع المسموح بها.</summary>
        public int AllowedBranches { get => _allowedBranches; set { _allowedBranches = value; OnPropertyChanged(); } }

        private string _planStatus = "Active";
        /// <summary>حالة الباقة (نشطة Active أو موقوفة Inactive).</summary>
        public string PlanStatus { get => _planStatus; set { _planStatus = value; OnPropertyChanged(); } }

        private string _monthlyPriceText = "0";
        /// <summary>قيمة السعر الشهري (بالدولار) كنص للتحقق من صحتها.</summary>
        public string MonthlyPriceText { get => _monthlyPriceText; set { _monthlyPriceText = value; OnPropertyChanged(); } }

        private string _quarterlyPriceText = "0";
        /// <summary>قيمة السعر ربع السنوي كنص للتحقق من صحتها.</summary>
        public string QuarterlyPriceText { get => _quarterlyPriceText; set { _quarterlyPriceText = value; OnPropertyChanged(); } }

        private string _annuallyPriceText = "0";
        /// <summary>قيمة السعر السنوي كنص للتحقق من صحتها.</summary>
        public string AnnuallyPriceText { get => _annuallyPriceText; set { _annuallyPriceText = value; OnPropertyChanged(); } }

        private bool _isLoading;
        /// <summary>مؤشر حالة الإرسال للخادم (يعطّل زر الحفظ أثناء التنفيذ).</summary>
        public bool IsLoading { get => _isLoading; private set { _isLoading = value; OnPropertyChanged(); } }

        #endregion

        #region الأوامر (Commands)

        /// <summary>أمر حفظ التعديلات وإرسالها للخادم ثم إغلاق النافذة.</summary>
        public RelayCommand SaveCommand { get; }

        /// <summary>أمر إلغاء التعديلات وإغلاق النافذة بدون حفظ.</summary>
        public RelayCommand CancelCommand { get; }

        #endregion

        /// <summary>
        /// المُنشئ الأساسي: يستقبل خدمة الاشتراكات والباقة المختارة ويملأ الحقول والأسعار تلقائياً.
        /// </summary>
        public EditPlanViewModel(SubscriptionService subscriptionService, PlanResponseModel selectedPlan)
        {
            _subscriptionService = subscriptionService;
            _originalPlan = selectedPlan;

            // تعبئة بيانات الباقة الأساسية من السجل المحدد
            PlanName = selectedPlan.PlanName;
            PlanDescription = selectedPlan.PlanDescription ?? string.Empty;
            AllowedBranches = selectedPlan.AllowedBranches;
            PlanStatus = selectedPlan.PlanStatus;

            // تعبئة حقول الأسعار الثلاثة من قائمة أسعار الباقة
            MonthlyPriceText = GetCyclePriceText(selectedPlan, "Monthly");
            QuarterlyPriceText = GetCyclePriceText(selectedPlan, "Quarterly");
            AnnuallyPriceText = GetCyclePriceText(selectedPlan, "Annually");

            SaveCommand = new RelayCommand(async param => await ExecuteSaveAsync(param), _ => !IsLoading);
            CancelCommand = new RelayCommand(param => CloseWindow(param, false));
        }

        /// <summary>
        /// دالة مساعدة لاستخراج قيمة السعر الخاص بدورة معينة (أو إرجاع "0" إن لم يكن موجوداً).
        /// </summary>
        private static string GetCyclePriceText(PlanResponseModel plan, string cycle)
        {
            var price = plan.Prices.FirstOrDefault(p =>
                string.Equals(p.BillingCycle, cycle, StringComparison.OrdinalIgnoreCase));
            return price != null ? price.PriceAmount.ToString("0.##", CultureInfo.InvariantCulture) : "0";
        }

        /// <summary>
        /// التحقق من المدخلات ثم إرسال تحديث الباقة وتحديث/إضافة الأسعار الثلاثة إلى FastAPI.
        /// </summary>
        private async Task ExecuteSaveAsync(object? parameter)
        {
            if (string.IsNullOrWhiteSpace(PlanName))
            {
                MessageBox.Show("يرجى إدخال اسم الباقة.", "تنبيه", MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

            // تحويل الحقول الفارغة إلى "0" لدعم الباقات المجانية
            string mText = string.IsNullOrWhiteSpace(MonthlyPriceText) ? "0" : MonthlyPriceText.Trim();
            string qText = string.IsNullOrWhiteSpace(QuarterlyPriceText) ? "0" : QuarterlyPriceText.Trim();
            string aText = string.IsNullOrWhiteSpace(AnnuallyPriceText) ? "0" : AnnuallyPriceText.Trim();

            if (!decimal.TryParse(mText, NumberStyles.Any, CultureInfo.InvariantCulture, out decimal monthly) || monthly < 0 ||
                !decimal.TryParse(qText, NumberStyles.Any, CultureInfo.InvariantCulture, out decimal quarterly) || quarterly < 0 ||
                !decimal.TryParse(aText, NumberStyles.Any, CultureInfo.InvariantCulture, out decimal annually) || annually < 0)
            {
                MessageBox.Show("يرجى إدخال قيم أسعار صحيحة (0 أو أكبر).", "تنبيه", MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

            IsLoading = true;
            try
            {
                // 1. إرسال تحديث بيانات الباقة الأساسية
                var updateModel = new PlanUpdateModel
                {
                    PlanName = PlanName.Trim(),
                    PlanDescription = string.IsNullOrWhiteSpace(PlanDescription) ? null : PlanDescription.Trim(),
                    AllowedBranches = AllowedBranches,
                    PlanStatus = PlanStatus
                };

                var (success, updatedPlan, error) = await _subscriptionService.UpdatePlanAsync(_originalPlan.PlanId, updateModel);
                if (!success || updatedPlan == null)
                {
                    MessageBox.Show(error ?? "تعذر تحديث بيانات الباقة.", "خطأ", MessageBoxButton.OK, MessageBoxImage.Error);
                    return;
                }

                // 2. تحديث الأسعار الموجودة أو إضافتها إن لم تكن موجودة
                await UpsertPriceAsync("Monthly", monthly, updatedPlan);
                await UpsertPriceAsync("Quarterly", quarterly, updatedPlan);
                await UpsertPriceAsync("Annually", annually, updatedPlan);

                UpdatedPlan = updatedPlan;
                MessageBox.Show("تم تحديث الباقة وأسعارها بنجاح.", "نجاح", MessageBoxButton.OK, MessageBoxImage.Information);
                CloseWindow(parameter, true);
            }
            finally
            {
                IsLoading = false;
            }
        }

        /// <summary>
        /// تحديث السعر إذا كان مسجلاً مسبقاً في الباقة (وتغيرت قيمته)، أو إضافته كسعر جديد إن لم يكن موجوداً.
        /// </summary>
        private async Task UpsertPriceAsync(string cycle, decimal amount, PlanResponseModel updatedPlan)
        {
            var existing = updatedPlan.Prices.FirstOrDefault(p =>
                string.Equals(p.BillingCycle, cycle, StringComparison.OrdinalIgnoreCase));

            if (existing != null)
            {
                if (existing.PriceAmount != amount)
                {
                    var (ok, res, _) = await _subscriptionService.UpdatePlanPriceAsync(
                        existing.PlanPriceId,
                        new PlanPriceUpdateModel { PriceAmount = amount });

                    if (ok && res != null)
                        existing.PriceAmount = res.PriceAmount;
                }
            }
            else
            {
                var (ok, res, _) = await _subscriptionService.AddPlanPriceAsync(new PlanPriceCreateModel
                {
                    PlanId = updatedPlan.PlanId,
                    BillingCycle = cycle,
                    PriceAmount = amount,
                    CurrencyCode = "USD",
                    PriceStatus = "Active"
                });

                if (ok && res != null)
                    updatedPlan.Prices.Add(res);
            }
        }

        /// <summary>
        /// إغلاق النافذة عبر CommandParameter بدون أي كود في الخلفية (Code-Behind).
        /// </summary>
        private static void CloseWindow(object? parameter, bool dialogResult)
        {
            if (parameter is Window window)
            {
                window.DialogResult = dialogResult;
                window.Close();
            }
        }
    }
}