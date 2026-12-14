using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Linq;
using System.Threading.Tasks;
using System.Windows;
using System.Globalization;

namespace MyClinicProject_VersionOne.ViewModel.PlatformAdmin.SubscriptionsAndFinance.Plan
{
    
        /// <summary>
        /// كلاس مساعد يمثل بطاقة الباقة الواحدة في الشاشة لعرض السعر والدورة المحسوبين ديناميكياً.
        /// </summary>
        public class PlanCardItem : ViewModelBase
        {
            public PlanResponseModel Model { get; }                           // الموديل الأصلي القادم من الخادم

            public long PlanId => Model.PlanId;
            public string PlanName => Model.PlanName;
            public string? PlanDescription => Model.PlanDescription;
            public int AllowedBranches => Model.AllowedBranches;
            public string PlanStatus => Model.PlanStatus;

            private string _displayPriceText = "مجاناً";
            /// <summary>السعر المنسّق بالعملة والدورة المختارة حالياً.</summary>
            public string DisplayPriceText
            {
                get => _displayPriceText;
                set { _displayPriceText = value; OnPropertyChanged(); }
            }

            private string _displayCycleLabel = "الفوترة: شهرياً";
            /// <summary>وصف دورة الفوترة الظاهر تحت السعر.</summary>
            public string DisplayCycleLabel
            {
                get => _displayCycleLabel;
                set { _displayCycleLabel = value; OnPropertyChanged(); }
            }

            public PlanCardItem(PlanResponseModel model)
            {
                Model = model;
            }
        }

        /// <summary>
        /// نموذج العرض لشاشة إدارة وعرض الباقات (مطابق لتصميم البطاقات التفاعلي).
        /// </summary>
        public class PlanListViewModel : ViewModelBase
        {
            private readonly SubscriptionService _subscriptionService;
            private List<PlanResponseModel> _allPlans = new();

            /// <summary>قائمة البطاقات المعروضة في الواجهة.</summary>
            public ObservableCollection<PlanCardItem> Plans { get; } = new();

            private string _selectedCycle = "Monthly";
            /// <summary>دورة الفوترة المختارة حالياً (Monthly, Quarterly, Annually).</summary>
            public string SelectedCycle
            {
                get => _selectedCycle;
                set
                {
                    if (_selectedCycle == value) return;
                    _selectedCycle = value;
                    OnPropertyChanged();
                    UpdateDisplayedPrices();
                }
            }

            private string _selectedCurrency = "USD";
            /// <summary>العملة المختارة للعرض (USD, SAR, YER).</summary>
            public string SelectedCurrency
            {
                get => _selectedCurrency;
                set
                {
                    if (_selectedCurrency == value) return;
                    _selectedCurrency = value;
                    OnPropertyChanged();
                    UpdateDisplayedPrices();
                }
            }

            private string _selectedPlanBannerText = string.Empty;
            /// <summary>نص ملخص الباقة المختارة يظهر أسفل الشاشة عند النقر على اختيار الباقة.</summary>
            public string SelectedPlanBannerText
            {
                get => _selectedPlanBannerText;
                private set { _selectedPlanBannerText = value; OnPropertyChanged(); }
            }

            private bool _isLoading;
            public bool IsLoading
            {
                get => _isLoading;
                private set { _isLoading = value; OnPropertyChanged(); }
            }

            public RelayCommand ChangeCycleCommand { get; }
            public RelayCommand ChangeCurrencyCommand { get; }
            public RelayCommand OpenCreatePlanCommand { get; }
            public RelayCommand EditPlanCommand { get; }
            public RelayCommand SelectPlanCommand { get; }

            public PlanListViewModel()
            {
                _subscriptionService = new SubscriptionService();

                ChangeCycleCommand = new RelayCommand(param =>
                {
                    if (param is string cycle) SelectedCycle = cycle;
                });

                ChangeCurrencyCommand = new RelayCommand(param =>
                {
                    if (param is string curr) SelectedCurrency = curr;
                });

                OpenCreatePlanCommand = new RelayCommand(_ => ExecuteOpenCreatePlan());
                EditPlanCommand = new RelayCommand(param => ExecuteOpenEditPlan(param));
                SelectPlanCommand = new RelayCommand(param => ExecuteSelectPlan(param));

                _ = LoadPlansAsync();
            }

            /// <summary>جلب الباقات مع أسعارها من خادم FastAPI.</summary>
            public async Task LoadPlansAsync()
            {
                IsLoading = true;
                try
                {
                    var (success, data, error) = await _subscriptionService.GetAllPlansAsync();
                    if (success && data != null)
                    {
                        _allPlans = data;
                        Plans.Clear();
                        foreach (var p in _allPlans)
                            Plans.Add(new PlanCardItem(p));

                        UpdateDisplayedPrices();
                    }
                    else
                    {
                        MessageBox.Show(error ?? "تعذر جلب قائمة الباقات.", "خطأ", MessageBoxButton.OK, MessageBoxImage.Error);
                    }
                }
                finally
                {
                    IsLoading = false;
                }
            }

            /// <summary>تحديث السعر الظاهر داخل كل بطاقة عند تغيير الدورة أو العملة.</summary>
            private void UpdateDisplayedPrices()
            {
                decimal rate = SelectedCurrency switch
                {
                    "SAR" => 3.75m,
                    "YER" => 530m,
                    _ => 1m
                };

                string currLabel = SelectedCurrency switch
                {
                    "SAR" => "ر.س",
                    "YER" => "ر.ي",
                    _ => "USD"
                };

                string cycleLabel = SelectedCycle switch
                {
                    "Quarterly" => "الفوترة: كل 3 أشهر",
                    "Annually" => "الفوترة: سنوياً",
                    _ => "الفوترة: شهرياً"
                };

                foreach (var card in Plans)
                {
                    // البحث عن السعر المطابق للدورة المختارة، أو أخذ أول سعر متاح
                    var matchedPrice = card.Model.Prices.FirstOrDefault(
                        pr => string.Equals(pr.BillingCycle, SelectedCycle, StringComparison.OrdinalIgnoreCase))
                        ?? card.Model.Prices.FirstOrDefault();

                    if (matchedPrice == null || matchedPrice.PriceAmount == 0)
                    {
                        card.DisplayPriceText = "مجاناً";
                        card.DisplayCycleLabel = "تجربة مجانية متكاملة";
                    }
                    else
                    {
                        decimal converted = matchedPrice.PriceAmount * rate;
                        string format = SelectedCurrency == "YER" ? "N0" : "N2";
                        card.DisplayPriceText = $"{converted.ToString(format, CultureInfo.InvariantCulture)} {currLabel}";
                        card.DisplayCycleLabel = cycleLabel;
                    }
            }
            }

            private void ExecuteOpenCreatePlan()
            {
                var vm = new CreatePlanViewModel(_subscriptionService);
                var win = new CreatePlanView
                {
                    Owner = Application.Current.MainWindow,
                    DataContext = vm
                };

                if (win.ShowDialog() == true && vm.CreatedPlan != null)
                {
                    _allPlans.Insert(0, vm.CreatedPlan);
                    Plans.Insert(0, new PlanCardItem(vm.CreatedPlan));
                    UpdateDisplayedPrices();
                }
            }

        /// <summary>
        /// فتح نافذة تعديل الباقة المحددة، وتحديث بياناتها وسعرها محلياً في القائمة عند نجاح الحفظ
        /// دون الحاجة لإعادة جلب جميع الباقات من الخادم.
        /// </summary>
        private void ExecuteOpenEditPlan(object? parameter)
        {
            // التأكد من أن العنصر الممرّر هو بطاقة باقة صالحة
            if (parameter is not PlanCardItem card) return;

            // تهيئة ViewModel التعديل ببيانات الباقة الحالية وربطه بنافذة EditPlanView
            var vm = new EditPlanViewModel(_subscriptionService, card.Model);
            var win = new EditPlanView
            {
                Owner = Application.Current.MainWindow,
                DataContext = vm
            };

            // إذا تم الحفظ بنجاح وأُغلقت النافذة بـ DialogResult = true
            if (win.ShowDialog() == true && vm.UpdatedPlan != null)
            {
                // 1. تحديث الباقة في القائمة الأصلية المخفية (_allPlans)
                int rawIdx = _allPlans.FindIndex(p => p.PlanId == vm.UpdatedPlan.PlanId);
                if (rawIdx >= 0) _allPlans[rawIdx] = vm.UpdatedPlan;

                // 2. استبدال البطاقة في القائمة المعروضة (Plans) لتظهر التعديلات فوراً في الواجهة
                int uiIdx = Plans.ToList().FindIndex(c => c.PlanId == vm.UpdatedPlan.PlanId);
                if (uiIdx >= 0) Plans[uiIdx] = new PlanCardItem(vm.UpdatedPlan);

                // 3. إعادة حساب الأسعار المعروضة حسب العملة والدورة المختارة حالياً
                UpdateDisplayedPrices();
            }
        }

        private void ExecuteSelectPlan(object? parameter)
            {
                if (parameter is not PlanCardItem card) return;
                SelectedPlanBannerText = $"تم اختيار: {card.PlanName} — {card.DisplayPriceText} ({card.DisplayCycleLabel}) — الحد الأقصى للفروع: {card.AllowedBranches}";
            }
        }
 }


