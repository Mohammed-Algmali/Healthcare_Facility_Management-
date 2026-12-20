from typing import Optional, List, Literal
from datetime import datetime, date, time

from pydantic import ConfigDict,field_validator,model_validator

from app.core.BaseSchema import BaseSchema, BaseResponseSchema
from app.core.Validators import ClinicValidators
from app.modules.users.schemas import (
    EmployeeUserCreate,
    EmployeeUserUpdate,
)


# ==============================================================================
# 1. مخطط البيانات المهنية والطبية عند إنشاء موظف جديد
# ==============================================================================

class EmployeeDetailsCreate(BaseSchema):
    """
    البيانات المهنية والطبية الاختيارية عند تسجيل موظف جديد.
    """

    # رقم ترخيص مزاولة المهنة
    MedicalLicenseNumber: ClinicValidators.optional_text(
        max_len=50,
        field_name="رقم ترخيص مزاولة المهنة",
    ) = None

    # التخصص الطبي للموظف
    Specialization: ClinicValidators.optional_text(
        max_len=100,
        field_name="التخصص الطبي",
    ) = None

    # المؤهل العلمي
    Qualification: ClinicValidators.optional_text(
        max_len=100,
        field_name="المؤهل العلمي",
    ) = None

    # رقم هاتف الطوارئ
    EmergencyContactPhone: ClinicValidators.phone(
        required=False,
        min_len=6,
        max_len=20,
        starts_with=None,
        allow_plus=True,
        field_name="رقم هاتف الطوارئ",
    ) = None

    # الملاحظات الإدارية
    Notes: ClinicValidators.optional_text(
        max_len=500,
        field_name="الملاحظات",
    ) = None


# ==============================================================================
# 2. مخطط طلب تسجيل موظف جديد
# ==============================================================================

class EmployeeRegisterRequest(BaseSchema):
    """
    المخطط المجمع الذي يستقبل بيانات حساب الموظف
    والبيانات المهنية والطبية في طلب واحد.
    """

    # بيانات حساب المستخدم من وحدة المستخدمين
    User: EmployeeUserCreate

    # البيانات المهنية والطبية من وحدة الموارد البشرية
    Employee: EmployeeDetailsCreate


# ==============================================================================
# 3. مخطط الاستجابة بعد تسجيل موظف جديد
# ==============================================================================

class EmployeeRegisterResponse(BaseResponseSchema):
    """
    البيانات المعادة بعد نجاح تسجيل الموظف وحسابه وعضويته.
    """

    EmployeeId: int
    UserId: int

    # رقم المنشأة التي تم تسجيل الموظف فيها
    FacilityId: Optional[int] = None

    UserFullName: str
    Username: str
    RoleId: int

    Specialization: Optional[str] = None
    MedicalLicenseNumber: Optional[str] = None

    # الحالة الافتراضية للموظف الجديد
    EmployeeStatus: str = "Active"

    EmployeeCreatedAt: datetime


# ==============================================================================
# 4. مخطط عرض الموظفين في القائمة الرئيسية
# ==============================================================================

class EmployeeListItemResponse(BaseResponseSchema):
    """
    البيانات المعادة لكل موظف عند عرض قائمة الموظفين في DataGrid.
    """
    # رقم عضوية الموظف في المنشأة، لاستخدامه في إسناد المناوبات
    UserFacilityId: int

    # البيانات الأساسية للموظف
    EmployeeId: int
    UserFullName: str
    Username: str
    UserPhone: str
    UserEmail: str

    # البيانات المهنية
    RoleName: Optional[str] = None
    Specialization: Optional[str] = None
    MedicalLicenseNumber: Optional[str] = None

   
    EmployeeStatus: str          # الحالة الوظيفية دون تصفية الحالات


# ==============================================================================
# 5. مخطط تعديل البيانات المهنية والطبية للموظف
# ==============================================================================

class EmployeeDetailsUpdate(BaseSchema):
    """
    مخطط تعديل البيانات المهنية والطبية للموظف.

    لا يتم تعيين حالة افتراضية؛ لأن الحالة الحالية يجب أن تصل
    من الواجهة صراحةً عند إرسال نموذج التعديل الكامل.
    """

   
    MedicalLicenseNumber: Optional[str] = None           # رقم ترخيص مزاولة المهنة
    Specialization: Optional[str] = None                 # التخصص الطبي
    Qualification: Optional[str] = None                  # المؤهل العلمي
    EmergencyContactPhone: Optional[str] = None          # هاتف الطوارئ
    Notes: Optional[str] = None                         # الملاحظات الإدارية
    EmployeeStatus: str                                 # حالة الموظف، وهي مطلوبة عند إرسال طلب التعديل


# ==============================================================================
# 6. مخطط طلب تعديل الموظف
# ==============================================================================

class EmployeeUpdateRequest(BaseSchema):
    """
    مخطط مشترك لتعديل الموظف، يجمع بيانات جدول المستخدمين
    وبيانات جدول الموظفين في طلب واحد.
    """

    # بيانات الحساب من وحدة المستخدمين
    User: EmployeeUserUpdate

    # البيانات المهنية من وحدة الموارد البشرية
    Employee: EmployeeDetailsUpdate


# ==============================================================================
# 7. مخطط الاستجابة الشاملة لتفاصيل الموظف
# ==============================================================================

class EmployeeDetailResponse(EmployeeUserUpdate,EmployeeDetailsUpdate,):
    """
    الاستجابة الشاملة لتفاصيل الموظف.

    تستخدم الوراثة لتجميع:
    - بيانات الحساب من EmployeeUserUpdate.
    - البيانات المهنية من EmployeeDetailsUpdate.

    وتُرجع البيانات في استجابة واحدة لتعبئة نافذة التفاصيل والتعديل.
    """

    
    model_config = ConfigDict(from_attributes=True)         # تفعيل قراءة البيانات مباشرة من كائنات SQLAlchemy
    EmployeeId: int                                         # المعرفات الأساسية
    UserId: int
    FacilityId: Optional[int] = None                        # المنشأة المرتبط بها الموظف
    EmployeeCreatedAt: Optional[datetime] = None             # تاريخ إنشاء السجل الوظيفي
  
 














#\\\\\\\\\\\\\\\\\\\\\\\\\\\\\\\\\\\\\\\\\\\\\\\\\\\\\\\\\\\\\\\\\\\\\\\\\\\\\\\\\\\\\\\\\\\\\\\\\\\\\\\\\\\\\\\\\\\\\\\\\\\




# ==============================================================================
# 1. أنواع الحقول المشتركة للورديات (Shift Field Types)
# ==============================================================================

# توحيد قواعد التحقق من البيانات لتستخدمها مخططات الإنشاء والتعديل
ShiftNameType = ClinicValidators.required_text(
    min_len=2,
    max_len=100,
    field_name="اسم الوردية",
)

GracePeriodType = ClinicValidators.int_range(
    min_val=0,
    required=True,
    field_name="فترة السماح بالدقائق",
)

TotalHoursType = ClinicValidators.float_range(
    min_val=0.01,
    required=True,
    field_name="إجمالي ساعات الوردية",
)

ShiftTypeField = ClinicValidators.required_text(
    min_len=2,
    max_len=50,
    field_name="نوع الوردية",
)

ShiftStatusType = ClinicValidators.required_text(
    min_len=2,
    max_len=50,
    field_name="حالة الوردية",
)


# ==============================================================================
# 2. المخطط الأب للوردية (ShiftBase)
# ==============================================================================

class ShiftBase(BaseSchema):
    """
    المخطط الأب الذي يحتوي على الخصائص المشتركة للوردية.

    ترث منه مخططات:
    - ShiftCreate: إنشاء وردية.
    - ShiftUpdateRequest: تعديل وردية.
    - ShiftResponse: الاستجابة الكاملة.
    - ShiftListItemResponse: بيانات قائمة الورديات.
    """

    # اسم الوردية
    ShiftName: ShiftNameType

    # وقت بداية الوردية
    StartTime: time

    # وقت نهاية الوردية
    EndTime: time

    # فترة السماح بالدقائق
    GracePeriodMinutes: GracePeriodType

    # إجمالي ساعات العمل
    TotalHours: TotalHoursType

    # نوع الوردية
    ShiftType: ShiftTypeField = "صباحيه"


# ==============================================================================
# 3. مخطط إنشاء وردية (ShiftCreate)
# ==============================================================================

class ShiftCreate(ShiftBase):
    """
    مخطط استقبال بيانات إنشاء وردية جديدة.

    يرث الحقول المشتركة من ShiftBase.
    لا يستقبل حالة الوردية؛ لأن الخادم ينشئها بحالة Active.
    """

    # رقم المنشأة المستهدفة.
    # يجب أن يتحقق الخادم من السماح باختيارها حسب DataScope.
    FacilityId: Optional[
        ClinicValidators.positive_id(
            required=False,
            field_name="رقم المنشأة",
        )
    ] = None


# ==============================================================================
# 4. مخطط التعديل الجزئي للوردية (ShiftUpdateRequest)
# ==============================================================================

class ShiftUpdateRequest(ShiftBase):
    """
    مخطط التعديل الجزئي للوردية.

    جميع الحقول اختيارية حتى تتمكن الواجهة من إرسال
    الحقول التي تغيرت فقط دون إعادة إرسال بقية البيانات.

    يتم استخدام:
        model_dump(exclude_unset=True)

    للحصول على الحقول التي أرسلها العميل فقط.
    """

    ShiftName: Optional[ShiftNameType] = None              # اسم الوردية
    StartTime: Optional[time] = None                       # وقت بداية الوردية
    EndTime: Optional[time] = None                         # وقت نهاية الوردية
    GracePeriodMinutes: Optional[GracePeriodType] = None   # فترة السماح   
    TotalHours: Optional[TotalHoursType] = None            # إجمالي ساعات العمل
    ShiftType: Optional[ShiftTypeField] = None             # نوع الوردية
    ShiftStatus: Optional[ShiftStatusType] = None          # حالة الوردية

    @model_validator(mode="after")
    def validate_partial_update(self):
        """
        التحقق من طلب التعديل الجزئي.

        1. يجب إرسال حقل واحد على الأقل.
        2. لا يسمح بإرسال None للحقول الموجودة في الطلب.
        3. الحقل غير المرسل يبقى خارج بيانات التحديث.
        """

        # الحقول التي أرسلها العميل فعلياً
        provided_fields = self.model_fields_set

        # منع طلب تعديل فارغ
        if not provided_fields:
            raise ValueError(
                "يجب إرسال حقل واحد على الأقل لتعديل الوردية."
            )

        # جميع حقول الوردية الحالية غير قابلة للقيمة الفارغة
        for field_name in provided_fields:

            if getattr(self, field_name) is None:
                raise ValueError(
                    f"لا يمكن إرسال قيمة فارغة للحقل: {field_name}"
                )

        return self


# ==============================================================================
# 5. مخطط الاستجابة الكاملة للوردية (ShiftResponse)
# ==============================================================================

class ShiftResponse(ShiftBase):
    """
    الاستجابة الكاملة عند إنشاء وردية أو جلب تفاصيلها.

    ترث بيانات الوردية الأساسية من ShiftBase.
    """

    # المعرف الذي أنشأته قاعدة البيانات
    ShiftId: int

    # المنشأة المالكة للوردية
    FacilityId: int

    # حالة الوردية
    ShiftStatus: str = "Active"

    # السماح بتحويل كائن SQLAlchemy إلى استجابة Pydantic
    model_config = ConfigDict(from_attributes=True)


# ==============================================================================
# 6. مخطط عرض قائمة الورديات (ShiftListItemResponse)
# ==============================================================================

class ShiftListItemResponse(ShiftBase):
    """
    البيانات المعادة للواجهة عند عرض قائمة الورديات.

    يحتوي على الحقول اللازمة لعرض الوردية في DataGrid.
    """

    ShiftId: int      # رقم الوردية
    ShiftStatus: str  # حالة الوردية

    # تفعيل القراءة من كائنات SQLAlchemy
    model_config = ConfigDict(from_attributes=True)








# ==============================================================================
# 1. المخطط الأب المشترك لإسناد المناوبات
# ==============================================================================

class EmployeeShiftBase(BaseSchema):
    """
    المخطط الأب الذي يحتوي على الحقول المشتركة لإسناد المناوبات.
    ترث منه مخططات الإنشاء والتعديل والاستجابة.
    """

    # معرف الوردية المرتبطة بالإسناد
    ShiftId: int

    # أيام العمل الأسبوعية
    WorkDays: List[str]

    # تاريخ بداية سريان الإسناد
    EffectiveFrom: date

    # تاريخ انتهاء الإسناد، ويكون فارغاً إذا كان مستمراً
    EffectiveTo: Optional[date] = None

    # الملاحظات الإدارية
    Notes: Optional[str] = None

    @field_validator("WorkDays", mode="before")
    @classmethod
    def convert_work_days(cls, value):
        """
        تحويل الأيام المخزنة كنص في قاعدة البيانات إلى قائمة.
        مثال: Sat,Sun,Mon تصبح ["Sat", "Sun", "Mon"].
        """

        if isinstance(value, str):
            return [
                day.strip()
                for day in value.split(",")
                if day.strip()
            ]

        return value


# ==============================================================================
# 2. مخطط إنشاء إسناد مناوبة
# ==============================================================================

class EmployeeShiftCreate(EmployeeShiftBase):
    """
    مخطط استقبال بيانات إنشاء إسناد مناوبة جديد.
    يرث الحقول المشتركة ويحدد عضوية الموظف المستهدفة.
    """

    # معرف عضوية الموظف داخل المنشأة
    UserFacilityId: int


# ==============================================================================
# 3. مخطط تعديل إسناد مناوبة
# ==============================================================================

class EmployeeShiftUpdate(EmployeeShiftBase):
    """
    مخطط التعديل الجزئي لإسناد المناوبة.
    جميع الحقول قابلة للتعديل بصورة اختيارية.
    """

    # الحقول التي يمكن تعديلها
    ShiftId: Optional[int] = None
    WorkDays: Optional[List[str]] = None
    EffectiveFrom: Optional[date] = None
    Status: Optional[str] = None

    @model_validator(mode="after")
    def validate_partial_update(self):
        """
        التحقق من طلب التعديل:

        1. يجب إرسال حقل واحد على الأقل.
        2. لا يسمح بإرسال None للحقول غير القابلة للإفراغ.
        3. يسمح بإرسال None لتفريغ تاريخ الانتهاء والملاحظات.
        4. الحقول غير المرسلة لا تتأثر بالتعديل.
        """

        # الحقول التي أرسلها العميل فعلياً
        provided_fields = self.model_fields_set

        # منع طلب تعديل فارغ
        if not provided_fields:
            raise ValueError(
                "يجب إرسال حقل واحد على الأقل لتعديل إسناد المناوبة."
            )

        # السماح بإفراغ تاريخ الانتهاء والملاحظات
        nullable_fields = {"EffectiveTo", "Notes"}

        # التحقق من بقية الحقول المرسلة
        for field_name in provided_fields:

            if field_name in nullable_fields:
                continue

            if getattr(self, field_name) is None:
                raise ValueError(
                    f"لا يمكن إرسال قيمة فارغة للحقل: {field_name}"
                )

        return self


# ==============================================================================
# 4. مخطط الاستجابة الشاملة لإسناد المناوبة
# ==============================================================================

class EmployeeShiftResponse(EmployeeShiftBase):
    """
    مخطط الاستجابة عند عرض إسنادات المناوبات.

    يجمع بيانات الإسناد وبيانات الموظف والوردية
    اللازمة لعرضها في واجهة WPF.
    """

    # المعرف الأساسي لسجل الإسناد
    EmployeeShiftId: int

    # معرف عضوية الموظف داخل المنشأة
    UserFacilityId: int

    # معرف الموظف الإضافي للعرض عند توفره،
    # وليس مرجع العلاقة في جدول إسنادات المناوبات
    EmployeeId: Optional[int] = None

    # بيانات الموظف
    EmployeeName: Optional[str] = None
    Specialization: Optional[str] = None

    # بيانات الوردية
    ShiftName: Optional[str] = None
    ShiftType: Optional[str] = None
    StartTime: Optional[time] = None
    EndTime: Optional[time] = None

    # حالة الإسناد
    Status: str

    # تاريخ إنشاء سجل الإسناد
    CreatedAt: Optional[datetime] = None

    # السماح بقراءة البيانات مباشرة من كائنات SQLAlchemy
    model_config = ConfigDict(from_attributes=True)
