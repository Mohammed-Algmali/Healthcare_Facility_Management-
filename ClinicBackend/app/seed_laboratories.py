# app/seed_laboratories.py
# ==============================================================================
# بذر دليل المختبرات الطبية — من نسخة الفريق (الدمج)
#
# • يملأ جدولي الدليل (tbLabTests + tbLabTestComponents) بكتالوج التحاليل
#   الواقعي: الكيمياء الحيوية، أمراض الدم، المناعة والأمصال، الهرمونات...
# • آمن للتشغيل المتكرر: التحليل الموجود بالكود نفسه لا يُلمس، والمكون
#   الموجود بالاسم نفسه داخل التحليل لا يتكرر — يضيف الناقص فقط.
# • التشغيل المستقل:  python -m app.seed_laboratories
#   أو تلقائياً ضمن python -m app.seed (مربوط في نهاية seed.py الرئيسي).
# ==============================================================================
from app.core.database import SessionLocal
from app.modules.laboratories.models import LabTest, LabTestComponent


LAB_CATALOG = [
    {
        "test_name": "Biochemistry — الكيمياء الحيوية",
        "test_code": "BIO-01",
        "test_description": "فحوصات الكيمياء الحيوية (السكر، وظائف الكلى، الدهون، وظائف الكبد، الشوارد والإنزيمات)",
        "components": [
            ("Glucose — سكر الدم", "GLU", "mg/dL", "70 - 110"),
            ("Fasting Blood Sugar (FBS) — سكر صائم", "FBS", "mg/dL", "70 - 99"),
            ("Random Blood Sugar (RBS) — سكر عشوائي", "RBS", "mg/dL", "< 140"),
            ("HbA1c — السكر التراكمي", "HBA1C", "%", "4.0 - 5.6"),
            ("Urea — اليوريا", "UREA", "mg/dL", "15 - 45"),
            ("Creatinine — الكرياتينين", "CREA", "mg/dL", "0.6 - 1.3"),
            ("Uric Acid — حمض اليوريك", "UA", "mg/dL", "3.4 - 7.0"),
            ("Total Cholesterol — الكوليسترول الكلي", "CHOL", "mg/dL", "< 200"),
            ("Triglycerides — الدهون الثلاثية", "TG", "mg/dL", "< 150"),
            ("HDL — الكوليسترول الجيد", "HDL", "mg/dL", "> 40"),
            ("LDL — الكوليسترول الضار", "LDL", "mg/dL", "< 100"),
            ("Total Bilirubin — البيليروبين الكلي", "TBIL", "mg/dL", "0.2 - 1.2"),
            ("Direct Bilirubin — البيليروبين المباشر", "DBIL", "mg/dL", "0.0 - 0.3"),
            ("ALT — إنزيم الكبد ALT", "ALT", "U/L", "7 - 56"),
            ("AST — إنزيم الكبد AST", "AST", "U/L", "10 - 40"),
            ("ALP — الفوسفاتاز القلوي", "ALP", "U/L", "44 - 147"),
            ("Total Protein — البروتين الكلي", "TP", "g/dL", "6.0 - 8.3"),
            ("Albumin — الألبومين", "ALB", "g/dL", "3.5 - 5.0"),
            ("Sodium (Na) — الصوديوم", "NA", "mmol/L", "135 - 145"),
            ("Potassium (K) — البوتاسيوم", "K", "mmol/L", "3.5 - 5.1"),
            ("Chloride (Cl) — الكلوريد", "CL", "mmol/L", "98 - 107"),
            ("Calcium (Ca) — الكالسيوم", "CA", "mg/dL", "8.5 - 10.5"),
            ("Phosphorus — الفوسفور", "PHOS", "mg/dL", "2.5 - 4.5"),
            ("Magnesium — المغنيسيوم", "MG", "mg/dL", "1.7 - 2.2"),
            ("Amylase — الأميليز", "AMY", "U/L", "30 - 110"),
            ("Lipase — الليباز", "LIP", "U/L", "10 - 140"),
            ("LDH — إنزيم نازعة هيدروجين اللاكتات", "LDH", "U/L", "140 - 280"),
            ("Total Protein/Albumin Ratio — نسبة البروتين إلى الألبومين", "TP_ALB", "Ratio", "1.2 - 2.2"),
        ],
    },
    {
        "test_name": "Hematology — أمراض الدم",
        "test_code": "HEM-01",
        "test_description": "فحوصات صورة الدم الكاملة، سرعة الترسيب، عوامل التخثر وفصيلة الدم",
        "components": [
            ("Hemoglobin (Hb) — الهيموغلوبين", "HB", "g/dL", "12.0 - 17.5"),
            ("RBC — عدد كريات الدم الحمراء", "RBC", "10^6/uL", "4.2 - 5.9"),
            ("WBC — عدد كريات الدم البيضاء", "WBC", "10^3/uL", "4.0 - 11.0"),
            ("Platelets (PLT) — الصفائح الدموية", "PLT", "10^3/uL", "150 - 450"),
            ("Hematocrit (HCT) — الهيماتوكريت", "HCT", "%", "36 - 52"),
            ("MCV — متوسط حجم كرية الدم الحمراء", "MCV", "fL", "80 - 100"),
            ("MCH — متوسط كمية الهيموغلوبين في الكرية", "MCH", "pg", "27 - 33"),
            ("MCHC — متوسط تركيز الهيموغلوبين في الكريات", "MCHC", "g/dL", "32 - 36"),
            ("RDW — تباين أحجام كريات الدم الحمراء", "RDW", "%", "11.5 - 14.5"),
            ("Neutrophils — العدلات", "NEUT", "%", "40 - 70"),
            ("Lymphocytes — الخلايا اللمفاوية", "LYMPH", "%", "20 - 45"),
            ("Monocytes — الخلايا الوحيدة", "MONO", "%", "2 - 10"),
            ("Eosinophils — الخلايا الحمضية", "EOS", "%", "1 - 6"),
            ("Basophils — الخلايا القاعدية", "BASO", "%", "0 - 2"),
            ("ESR — سرعة ترسيب الدم", "ESR", "mm/hr", "0 - 20"),
            ("Reticulocyte Count — عدد الخلايا الشبكية", "RETIC", "%", "0.5 - 2.5"),
            ("PT — زمن البروثرومبين", "PT", "sec", "11 - 13.5"),
            ("INR — النسبة المعيارية الدولية", "INR", "Ratio", "0.8 - 1.2"),
            ("APTT — زمن الثرومبوبلاستين الجزئي المنشط", "APTT", "sec", "25 - 35"),
            ("Blood Group — فصيلة الدم", "BG", None, "A / B / AB / O"),
            ("Rh Factor — عامل ريسوس", "RH", None, "Positive / Negative"),
            ("Peripheral Blood Smear — لطاخة الدم المحيطية", "PBS", None, "Normal Morphology"),
        ],
    },
    {
        "test_name": "Immunological Diseases — المناعة والأمصال",
        "test_code": "IMM-01",
        "test_description": "الفحوصات المناعية، الروماتيزم، الفيروسات، والأجسام المضادة",
        "components": [
            ("CRP — البروتين المتفاعل C", "CRP", "mg/L", "< 6.0"),
            ("Rheumatoid Factor (RF) — العامل الروماتويدي", "RF", "IU/mL", "< 14"),
            ("ASO — مضاد الستربتوليزين O", "ASO", "IU/mL", "< 200"),
            ("ANA — الأجسام المضادة للنواة", "ANA", None, "Negative"),
            ("Anti-dsDNA — أجسام مضادة للحمض النووي مزدوج السلسلة", "DSDNA", "IU/mL", "< 30"),
            ("HBsAg — مستضد سطح التهاب الكبد B", "HBSAG", None, "Non-Reactive"),
            ("Anti-HBs — الأجسام المضادة لسطح التهاب الكبد B", "AHBS", "mIU/mL", "> 10"),
            ("Anti-HCV — الأجسام المضادة لالتهاب الكبد C", "AHCV", None, "Non-Reactive"),
            ("HIV Ag/Ab — فحص مستضد/أجسام مضادة لفيروس HIV", "HIV", None, "Non-Reactive"),
            ("VDRL/RPR — فحوصات تحرّي الزهري", "VDRL", None, "Non-Reactive"),
            ("Dengue NS1 — مستضد حمى الضنك NS1", "DNS1", None, "Negative"),
            ("Dengue IgM — أجسام مضادة IgM للضنك", "DIGM", None, "Negative"),
            ("Dengue IgG — أجسام مضادة IgG للضنك", "DIGG", None, "Negative"),
            ("H. pylori Antibody — أجسام مضادة لجرثومة المعدة", "HPYL_AB", None, "Negative"),
            ("ASO Titre — عيار ASO", "ASO_T", "IU/mL", "< 200"),
            ("Immunoglobulin IgG — الغلوبولين المناعي IgG", "IGG", "mg/dL", "700 - 1600"),
            ("Immunoglobulin IgM — الغلوبولين المناعي IgM", "IGM", "mg/dL", "40 - 230"),
            ("Immunoglobulin IgA — الغلوبولين المناعي IgA", "IGA", "mg/dL", "70 - 400"),
            ("C3 — المتممة C3", "C3", "mg/dL", "90 - 180"),
            ("C4 — المتممة C4", "C4", "mg/dL", "10 - 40"),
            ("Anti-CCP — الأجسام المضادة للببتيد السيتروليني", "ACCP", "U/mL", "< 20"),
        ],
    },
    {
        "test_name": "Hormones & Vitamins — الهرمونات والفيتامينات",
        "test_code": "HRM-01",
        "test_description": "فحوصات الغدة الدرقية، الهرمونات التناسلية، الغدة الكظرية، والفيتامينات",
        "components": [
            ("TSH — الهرمون المحفز للغدة الدرقية", "TSH", "uIU/mL", "0.4 - 4.0"),
            ("Free T3 — ثلاثي يودوثيرونين الحر", "FT3", "pg/mL", "2.3 - 4.2"),
            ("Free T4 — الثيروكسين الحر", "FT4", "ng/dL", "0.8 - 1.8"),
            ("Total T3 — ثلاثي يودوثيرونين الكلي", "TT3", "ng/dL", "80 - 200"),
            ("Total T4 — الثيروكسين الكلي", "TT4", "ug/dL", "5.0 - 12.0"),
            ("FSH — الهرمون المنبه للجريب", "FSH", "mIU/mL", "1.5 - 12.4"),
            ("LH — الهرمون اللوتيني", "LH", "mIU/mL", "1.7 - 8.6"),
            ("Prolactin (PRL) — هرمون الحليب", "PRL", "ng/mL", "4.0 - 23.0"),
            ("Estradiol (E2) — الإستراديول", "E2", "pg/mL", "15 - 350"),
            ("Progesterone — البروجستيرون", "PROG", "ng/mL", "0.2 - 25.0"),
            ("Testosterone — التستوستيرون", "TESTO", "ng/dL", "300 - 1000"),
            ("Free Testosterone — التستوستيرون الحر", "FTESTO", "pg/mL", "5.0 - 21.0"),
            ("Cortisol — الكورتيزول", "CORT", "ug/dL", "6.2 - 19.4"),
            ("ACTH — الهرمون الموجه لقشر الكظر", "ACTH", "pg/mL", "7.2 - 63.3"),
            ("PTH — هرمون الغدة جار الدرقية", "PTH", "pg/mL", "15 - 65"),
            ("Growth Hormone (GH) — هرمون النمو", "GH", "ng/mL", "0.05 - 3.0"),
            ("Insulin — الإنسولين", "INS", "uIU/mL", "2.6 - 24.9"),
            ("C-Peptide — الببتيد C", "CPEP", "ng/mL", "1.1 - 4.4"),
            ("Beta-hCG — هرمون الحمل", "BHCG", "mIU/mL", "< 5.0"),
            ("AMH — الهرمون المضاد لمولر", "AMH", "ng/mL", "1.0 - 4.0"),
            ("DHEA-S — كبريتات ديهيدرو إيبي أندروستيرون", "DHEAS", "ug/dL", "80 - 560"),
            ("Vitamin D (25-OH) — فيتامين د", "VITD", "ng/mL", "30 - 100"),
            ("Vitamin B12 — فيتامين ب12", "VITB12", "pg/mL", "200 - 900"),
            ("Ferritin — الفيريتين", "FERR", "ng/mL", "30 - 400"),
        ],
    },
    {
        "test_name": "Urine Analysis — تحليل البول العام",
        "test_code": "URN-01",
        "test_description": "الفحص الفيزيائي والكيميائي والمجهري لعينة البول",
        "components": [
            ("Color — اللون", "U_COL", None, "Yellow"),
            ("Appearance — المظهر", "U_APP", None, "Clear"),
            ("Specific Gravity — الكثافة النوعية", "U_SG", None, "1.005 - 1.030"),
            ("pH — درجة الحموضة", "U_PH", None, "4.5 - 8.0"),
            ("Protein — البروتين", "U_PROT", None, "Negative"),
            ("Glucose — الجلوكوز", "U_GLU", None, "Negative"),
            ("Ketones — الكيتونات", "U_KET", None, "Negative"),
            ("Bilirubin — البيليروبين", "U_BIL", None, "Negative"),
            ("Urobilinogen — اليوروبيلينوجين", "U_URO", "mg/dL", "0.2 - 1.0"),
            ("Blood — الدم", "U_BLD", None, "Negative"),
            ("Nitrite — النتريت", "U_NIT", None, "Negative"),
            ("Leukocyte Esterase — إنزيم كريات الدم البيضاء", "U_LEU", None, "Negative"),
            ("RBCs — كريات الدم الحمراء في الرواسب", "U_RBC", "/HPF", "0 - 2"),
            ("WBCs — كريات الدم البيضاء في الرواسب", "U_WBC", "/HPF", "0 - 5"),
            ("Epithelial Cells — الخلايا الطلائية", "U_EPI", "/HPF", "Few"),
            ("Casts — الأسطوانات البولية", "U_CAST", "/LPF", "Nil"),
            ("Crystals — البلورات", "U_CRYS", None, "Nil"),
            ("Bacteria — البكتيريا", "U_BAC", None, "Nil"),
            ("Yeast — الخمائر", "U_YST", None, "Nil"),
            ("Mucus — المخاط", "U_MUC", None, "Nil"),
            ("Pus Cells — الخلايا الصديدية", "U_PUS", "/HPF", "0 - 5"),
        ],
    },
    {
        "test_name": "Stool Analysis — تحليل البراز العام",
        "test_code": "STL-01",
        "test_description": "الفحص الفيزيائي والمجهري والطفليات ومستضدات البراز",
        "components": [
            ("Color — اللون", "S_COL", None, "Brown"),
            ("Consistency — القوام", "S_CON", None, "Formed"),
            ("Mucus — المخاط", "S_MUC", None, "Nil"),
            ("Blood — الدم الظاهر", "S_BLD", None, "Nil"),
            ("Occult Blood — الدم الخفي", "S_OCC", None, "Negative"),
            ("RBCs — كريات الدم الحمراء", "S_RBC", "/HPF", "Nil"),
            ("WBCs — كريات الدم البيضاء", "S_WBC", "/HPF", "0 - 2"),
            ("Undigested Food — بقايا الطعام غير المهضوم", "S_UND", None, "Nil"),
            ("Fat Globules — كريات الدهون", "S_FAT", None, "Nil"),
            ("Starch Granules — حبيبات النشا", "S_STR", None, "Nil"),
            ("Muscle Fibers — ألياف عضلية", "S_MUS", None, "Nil"),
            ("Parasite Eggs — بيوض الطفيليات", "S_EGG", None, "Not Seen"),
            ("Parasite Cysts — أكياس الطفيليات", "S_CYS", None, "Not Seen"),
            ("Giardia — الجيارديا", "S_GIA", None, "Not Seen"),
            ("Entamoeba histolytica — المتحولة الحالة للنسج", "S_ENT", None, "Not Seen"),
            ("Ova and Parasites (O&P) — فحص البيوض والطفيليات", "S_OP", None, "Negative"),
            ("Stool Culture — مزرعة البراز", "S_CUL", None, "No Pathogen Isolated"),
            ("H. pylori Stool Antigen — مستضد جرثومة المعدة في البراز", "S_HPYL", None, "Negative"),
            ("Fecal Calprotectin — كالبروتكتين البراز", "S_CALP", "ug/g", "< 50"),
        ],
    },
    {
        "test_name": "Histology & Pathology — علم الأنسجة والأمراض",
        "test_code": "HIS-01",
        "test_description": "الفحص العياني والمجهري للعينات النسيجية والأورام",
        "components": [
            ("Specimen Type — نوع العينة", "H_SPEC_T", None, None),
            ("Specimen Site — موضع أخذ العينة", "H_SPEC_S", None, None),
            ("Tissue Description — وصف النسيج", "H_TISS", None, None),
            ("Gross Examination — الفحص العياني", "H_GROSS", None, None),
            ("Microscopic Examination — الفحص المجهري", "H_MICRO", None, None),
            ("Histological Type — النوع النسيجي", "H_TYPE", None, None),
            ("Tumor Site — موضع الورم", "H_TSITE", None, None),
            ("Tumor Size — حجم الورم", "H_TSIZE", "cm", None),
            ("Tumor Grade — درجة الورم", "H_TGRADE", None, None),
            ("Tumor Stage — مرحلة الورم", "H_TSTAGE", None, None),
            ("Surgical Margins — هوامش الاستئصال", "H_MARG", None, "Free of Tumor"),
            ("Lymph Node Status — حالة العقد اللمفاوية", "H_LN", None, None),
            ("Immunohistochemistry — الكيمياء المناعية النسيجية", "H_IHC", None, None),
            ("Final Histopathology Diagnosis — التشخيص النسيجي النهائي", "H_DIAG", None, None),
            ("Pathologist Notes — ملاحظات اختصاصي علم الأمراض", "H_NOTE", None, None),
        ],
    },
    {
        "test_name": "Specialized & Microbiology Tests — الفحوصات التخصصية والمزارع",
        "test_code": "SPC-01",
        "test_description": "مؤشرات القلب، المزارع البكتيرية، تحليل السائل المنوي، الحديد، وغازات الدم",
        "components": [
            ("Troponin I — تروبونين I", "TROP_I", "ng/mL", "< 0.04"),
            ("Troponin T — تروبونين T", "TROP_T", "ng/L", "< 14"),
            ("CK-MB — إنزيم CK-MB", "CKMB", "U/L", "< 25"),
            ("D-Dimer — دي دايمر", "DDIM", "ng/mL", "< 500"),
            ("Procalcitonin — بروكالسيتونين", "PCT", "ng/mL", "< 0.05"),
            ("Lactate — اللاكتات", "LACT", "mmol/L", "0.5 - 2.2"),
            ("Blood Culture — مزرعة الدم", "BLD_CUL", None, "No Growth"),
            ("Urine Culture — مزرعة البول", "URN_CUL", None, "No Significant Growth"),
            ("Sputum Culture — مزرعة البلغم", "SPT_CUL", None, "Normal Flora"),
            ("Wound Culture — مزرعة الجروح", "WND_CUL", None, "No Growth"),
            ("Antibiotic Sensitivity — حساسية المضادات الحيوية", "AB_SENS", None, None),
            ("Semen Analysis — تحليل السائل المنوي", "SEM_AN", None, None),
            ("Semen Count — عدد الحيوانات المنوية", "SEM_CNT", "million/mL", ">= 15"),
            ("Semen Motility — حركة الحيوانات المنوية", "SEM_MOT", "%", ">= 40"),
            ("Semen Morphology — أشكال الحيوانات المنوية", "SEM_MOR", "%", ">= 4"),
            ("G6PD — إنزيم G6PD", "G6PD", "U/g Hb", "4.6 - 13.5"),
            ("Hb Electrophoresis — رحلان الهيموغلوبين", "HB_ELEC", None, "Normal Pattern"),
            ("Serum Iron — الحديد في المصل", "IRON", "ug/dL", "60 - 170"),
            ("TIBC — السعة الرابطة الكلية للحديد", "TIBC", "ug/dL", "250 - 450"),
            ("Transferrin Saturation — تشبع الترانسفيرين", "TSAT", "%", "20 - 50"),
            ("Blood Gas Analysis — تحليل غازات الدم", "ABG", None, "pH 7.35 - 7.45"),
            ("Ammonia — الأمونيا", "NH3", "umol/L", "15 - 45"),
            ("Osmolality — الأسمولالية", "OSMO", "mOsm/kg", "275 - 295"),
            ("Quantitative Beta-hCG — قياس كمي لهرمون الحمل", "Q_BHCG", "mIU/mL", "< 5.0"),
            ("Urine Pregnancy Test — اختبار الحمل في البول", "UPT", None, "Negative"),
        ],
    },
]


def seed_laboratory_catalog():
    """تعبئة جدولي دليل المختبرات (tbLabTests و tbLabTestComponents) بالبيانات الأولية"""
    db = SessionLocal()                                              # فتح جلسة اتصال بقاعدة البيانات
    try:
        added_tests = 0                                              # عداد الأقسام المضافة
        added_components = 0                                         # عداد المكونات المضافة

        for test_data in LAB_CATALOG:
            existing_test = (
                db.query(LabTest)
                .filter(LabTest.test_code == test_data["test_code"]) # التحقق من عدم تكرار الكود
                .first()
            )

            if not existing_test:
                existing_test = LabTest(
                    test_name=test_data["test_name"],
                    test_code=test_data["test_code"],
                    test_description=test_data["test_description"],  # باستخدام الاسم المصحح للعمود
                )
                db.add(existing_test)                                # إضافة التحليل الرئيسي
                db.flush()                                           # توليد lab_test_id فوراً لربط المكونات به
                added_tests += 1

            for comp_name, comp_code, unit, ref_range in test_data["components"]:
                existing_comp = (
                    db.query(LabTestComponent)
                    .filter(
                        LabTestComponent.lab_test_id == existing_test.lab_test_id,
                        LabTestComponent.component_name == comp_name, # منع تكرار المكون داخل نفس التحليل
                    )
                    .first()
                )
                if not existing_comp:
                    new_comp = LabTestComponent(
                        lab_test_id=existing_test.lab_test_id,
                        component_name=comp_name,
                        component_code=comp_code,
                        unit=unit,
                        default_reference_range=ref_range,
                    )
                    db.add(new_comp)                                 # إضافة المكون لجدول tbLabTestComponents
                    added_components += 1

        db.commit()                                                  # تثبيت جميع السجلات في قاعدة البيانات
        print("=" * 55)
        print("تمت تعبئة دليل المختبرات بنجاح:")
        print(f" - عدد الأقسام/التحاليل المضافة: {added_tests}")
        print(f" - عدد المكونات/المؤشرات المضافة: {added_components}")
        print("=" * 55)

    except Exception as e:
        db.rollback()                                                # التراجع عند حدوث أي خطأ
        print(f"حدث خطأ أثناء تعبئة البيانات: {e}")
    finally:
        db.close()                                                   # إغلاق الجلسة في جميع الحالات


if __name__ == "__main__":
    seed_laboratory_catalog()                                        # تشغيل البذر عند استدعاء الملف مباشرة