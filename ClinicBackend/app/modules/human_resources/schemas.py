
from typing import Optional, List
from datetime import date, time, datetime
from pydantic import BaseModel
from app.modules.users.schemas import EmployeeUserCreate ,EmployeeUserUpdate




class EmployeeDetailsCreate(BaseModel):
    MedicalLicenseNumber: Optional[str] = None    # ترخيص مزاولة المهنة
    Specialization: Optional[str] = None          # التخصص (باطنية، جراحة...)
    Qualification: Optional[str] = None           # المؤهل العلمي
    EmergencyContactPhone: Optional[str] = None   # هاتف الطوارئ
    Notes: Optional[str] = None

# ==============================================================================
# 4. المخطط المجمع الكامل الذي سيتم إرساله من الواجهات (Request Body)
# ==============================================================================
class EmployeeRegisterRequest(BaseModel):
    User: EmployeeUserCreate                      # بيانات الحساب الأساسية
    Employee: EmployeeDetailsCreate               # البيانات المهنية والطبية


#===============================================================================
#هذا كلاس الاستجابه لانشاء موظف جديد
#===============================================================================
class EmployeeRegisterResponse(BaseModel):


    """
    مخطط الرد بعد نجاح تسجيل الموظف:
    يجمع البيانات الأساسية التي تولدت في قاعدة البيانات للموظف وحسابه.
    """
    EmployeeId: int                         # الرقم الوظيفي المتولد في tbEmployees
    UserId: int                             # رقم المستخدم المتولد في جدول Users
    FacilityId: Optional[int] = None        # رقم المنشأة التي أُضيف إليها
    UserFullName: str                       # اسم الموظف الكامل
    Username: str                           # اسم الدخول
    RoleId: int                             # رقم الدور (طبيب، استقبال...)
    Specialization: Optional[str] = None    # التخصص (إذا كان طبيباً)
    MedicalLicenseNumber: Optional[str] = None # رقم الترخيص المهني
    EmployeeStatus: str = "Active"          # حالة الحساب (Active)
    EmployeeCreatedAt: datetime             # تاريخ ووقت الإضافة

    class Config:
        from_attributes = True  # للسماح بقراءة البيانات مباشرة من كائنات SQLAlchemy ORM


#==================================================================================
#هذا الكلاسات الخاصه ب التعديل 
#==================================================================================

#هذا كلاس تعديل بيانات الموظف المهنيه

class EmployeeDetailsUpdate(BaseModel):
    MedicalLicenseNumber: Optional[str] = None    # ترخيص مزاولة المهنة
    Specialization: Optional[str] = None          # التخصص (باطنية، جراحة...)
    Qualification: Optional[str] = None           # المؤهل العلمي
    EmergencyContactPhone: Optional[str] = None   # هاتف الطوارئ
    Notes: Optional[str] = None
    EmployeeStatus: str = "Active" 

#هذا كلاس تعديل بيانات الموظف المشترك والذي يضم 
#EmployeeUserUpdate من مجلد المستخدمين والذي يحتوي علي البيانات الاساسيه
#EmployeeDetailsUpdate هذا الكلاس من هذا الملف الذي يحتوي على البيانات الوظيفيه للموظف
class EmployeeUpdateRequest(BaseModel):
    User:EmployeeUserUpdate
    Employee:EmployeeDetailsUpdate
    
    

# 4. مخطط الاستجابة الشاملة (يُرجع كل الحقول لتعبئة نافذة التعديل عند الفتح وبعد الحفظ)
class EmployeeDetailResponse(EmployeeUserUpdate, EmployeeDetailsUpdate):
    EmployeeId: int
    UserId: int
    FacilityId: Optional[int] = None
    EmployeeCreatedAt: Optional[datetime] = None

    class Config:
        from_attributes = True












class EmployeeListItemResponse(BaseModel):
    """
    البيانات المعادة لكل موظف لعرضها في جدول الـ DataGrid
    """
    EmployeeId: int                         # الرقم الوظيفي
    UserFullName: str                       # الاسم الكامل
    Username: str                           # اسم الدخول
    UserPhone: str                          # الهاتف
    UserEmail: str                          # البريد
    RoleName: str                           # اسم الدور (طبيب، ممرض، استقبال)
    Specialization: Optional[str] = None    # التخصص الطبي
    MedicalLicenseNumber: Optional[str] = None # ترخيص المزاولة
    EmployeeStatus: str                     # الحالة (Active / Inactive)
  

    class Config:
        from_attributes = True









  
 

class ShiftBase(BaseModel):
    """
    الخصائص المشتركة لأي وردية عمل في المنشأة الطبية
    """
    ShiftName: str 
    StartTime: time 
    EndTime: time 
    GracePeriodMinutes: int 
    TotalHours:float
    ShiftType:Optional[str] = "صباحيه"


# ==============================================================================
# 2. مخطط إنشاء وردية جديدة (ShiftCreate - Request Body)
# ==============================================================================
class ShiftCreate(ShiftBase):
    """
    البيانات التي تُرسل من شاشة 'إضافة وردية جديدة' في WPF
    ملاحظة: رقم المنشأة (FacilityId) اختياري هنا؛ لأن السيرفر يستخرجه تلقائياً من توكن المستخدم
    """
    FacilityId: Optional[int] = None


# ==============================================================================
# 2. مخطط تعدسيل وردية  (ShiftUpdate - Request Body)
# ==============================================================================

class ShiftUpdateRequest(ShiftBase):
    ShiftStatus: Optional[str] = None



class ShiftResponse(ShiftBase):

    """
    البيانات المعادة للواجهة بعد حفظ الوردية أو عند جلب قائمة الورديات
    تتضمن المفتاح الأساسي المتولد في قاعدة البيانات
    """
    ShiftId: int
    FacilityId: int
    ShiftStatus: Optional[str] = None

    class Config:
        from_attributes = True  # للسماح بقراءة البيانات مباشرة من كائنات SQLAlchemy ORM












# ==============================================================================
# 2.مخطط الاستجابه لجلب جميع الوظائف من قاعده البيانات للعرض
# ==============================================================================

class ShiftListItemResponse(ShiftBase):
    ShiftId:int
    ShiftStatus:str

    class Config:
        from_attributes = True










class EmployeeShiftCreate(BaseModel):
    EmployeeId: int                      # رقم الموظف
    ShiftId: int                         # رقم المناوبة (صباحي/مسائي/ليلي)
    WorkDays: List[str]                  # أيام العمل، مثل: ["Sat", "Sun", "Mon", "Wed"]
    EffectiveFrom: date                  # تاريخ بداية السريان
    EffectiveTo: Optional[date] = None   # تاريخ الانتهاء (اختياري)
    Notes: Optional[str] = None

#////////////////////////////////////////////////////////////////////
#                       مخطط التعديل
#//////////////////////////////////////////////////////
class EmployeeShiftUpdate(BaseModel):
    ShiftId: Optional[int] = None
    WorkDays: Optional[List[str]] = None
    EffectiveFrom: Optional[date] = None
    EffectiveTo: Optional[date] = None
    Status: Optional[str] = None
    Notes: Optional[str] = None


# 3. مخطط الاستجابة للعرض في جدول DataGrid
class EmployeeShiftResponse(BaseModel):
    EmployeeShiftId: int
    EmployeeId: int
    EmployeeName: Optional[str] = None   # اسم الموظف
    Specialization: Optional[str] = None # تخصص الموظف
    ShiftId: int
    ShiftName: Optional[str] = None      # اسم المناوبة
    ShiftType: Optional[str] = None      # نوع الوردية (Morning / Evening / Night)
    StartTime: Optional[time] = None     # وقت البداية
    EndTime: Optional[time] = None       # وقت النهاية
    WorkDays: List[str]                  # قائمة الأيام
    EffectiveFrom: date
    EffectiveTo: Optional[date] = None
    Status: str
    Notes: Optional[str] = None
    CreatedAt: Optional[datetime] = None

    class Config:
        from_attributes = True






        