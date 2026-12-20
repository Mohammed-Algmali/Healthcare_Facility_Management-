from enum import Enum

class AllergySeverity(str, Enum):
    """درجات شدة الحساسية لدى المريض"""
    MILD = "Mild"          # خفيفة
    MODERATE = "Moderate"  # متوسطة
    SEVERE = "Severe"      # شديدة


class MedicalFileStatus(str, Enum):
    """حالة الملف الطبي للمريض"""
    ACTIVE = "Active"        # ملف نشط
    ARCHIVED = "Archived"    # ملف مؤرشف



class SmokingStatus(str, Enum):
    """حالة التدخين المسجلة في الملف الطبي"""
    SMOKER = "مدخن"
    NON_SMOKER = "غير مدخن"


class BloodGroup(str, Enum):
    """فصيلة دم المريض وعامل الريزوس"""
    A_POSITIVE = "A+"
    A_NEGATIVE = "A-"
    B_POSITIVE = "B+"
    B_NEGATIVE = "B-"
    AB_POSITIVE = "AB+"
    AB_NEGATIVE = "AB-"
    O_POSITIVE = "O+"
    O_NEGATIVE = "O-"


class ChronicDiseaseStatus(str, Enum):
    """حالات المرض المزمن لدى المريض"""
    CONTROLLED = "Controlled"      # تحت السيطرة
    ACTIVE = "Active"              # نشط
    UNCONTROLLED = "Uncontrolled"  # غير منضبط









# نوع التشخيص الذي يختاره الطبيب أثناء الكشف.
class DiagnosisType(str, Enum):
    PRELIMINARY = "Preliminary"     # أولي
    FINAL = "Final"                 # نهائي
    DIFFERENTIAL = "Differential"   # تفريقي


# حالة التشخيص المسجّل للمريض.
class DiagnosisStatus(str, Enum):
    ACTIVE = "Active"               # نشط
    STABLE = "Stable"               # مستقر
    RESOLVED = "Resolved"           # تم الشفاء