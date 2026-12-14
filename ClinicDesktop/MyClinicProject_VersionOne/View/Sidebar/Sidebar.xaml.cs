using System.Windows.Controls;

namespace MyClinicProject_VersionOne.View.Sidebar
{
    /// <summary>
    /// الكود الخلفي لعنصر القائمة الجانبية (Sidebar.xaml):
    /// يقتصر دوره في نمط MVVM على تهيئة مكونات الواجهة وربطها بـ SidebarViewModel
    /// دون تمرير أي نوع حساب ثابت (AccountType)، لأن القائمة تُبنى ديناميكياً من صلاحيات UserSession.
    /// </summary>
    public partial class Sidebar : UserControl
    {
        public Sidebar()
        {
            // تهيئة عناصر الواجهة المعرّفة داخل ملف Sidebar.xaml
            InitializeComponent();

            // ربط القائمة الجانبية بنموذج العرض الديناميكي الذي يقرأ الصلاحيات الفعلية من UserSession مباشرة
            DataContext = new SidebarViewModel();
        }
    }
}