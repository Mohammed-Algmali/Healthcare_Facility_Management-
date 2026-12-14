from typing import Optional                                          # استيراد النوع الاختياري
from sqlalchemy.orm import Session                                   # استيراد جلسة SQLAlchemy
from sqlalchemy import select                                        # استيراد select لبناء الاستعلامات
from app.core.BaseRepository import BaseRepository                   # استيراد المستودع الأساسي
from app.modules.human_resources.models import Employee, Shift, EmployeeShift # استيراد موديلات الموارد البشرية
from app.modules.users.models import User, Role, UserFacility        # استيراد المستخدم والدور وجدول العضويات


class EmployeeRepository(BaseRepository[Employee]):                  # مستودع جدول الموظفين
    """مستودع الموظفين مع ربط المنشأة والدور عبر tbUserFacilities"""

    def __init__(self, db: Session):                                 # مشيد المستودع
        super().__init__(Employee, db)                               # تمرير موديل Employee والجلسة

    def get_employees_with_user_and_role(self, facility_id: Optional[int] = None): # دالة جلب الموظفين مع أدوارهم
        """جلب بيانات الموظفين مع حساباتهم وأدوارهم في المنشأة عبر جدول tbUserFacilities"""
        statement = (
            select(
                Employee.EmployeeId,                                 # الرقم الوظيفي
                User.UserId,                                         # رقم المستخدم
                User.UserFullName,                                   # الاسم الكامل
                User.Username,                                       # اسم الدخول
                User.UserPhone,                                      # رقم الهاتف
                User.UserEmail,                                      # البريد الإلكتروني
                Role.RoleName,                                       # اسم الدور في المنشأة
                Employee.Specialization,                             # التخصص
                Employee.MedicalLicenseNumber,                       # رقم الترخيص المهني
                Employee.EmployeeStatus,                             # حالة الموظف
                Employee.EmployeeCreatedAt,                          # تاريخ الإضافة
            )
            .join(User, User.UserId == Employee.UserId)              # ربط الموظف بحساب المستخدم
            .join(UserFacility, UserFacility.user_id == User.UserId) # ربط المستخدم بعضويته في المنشأة
            .outerjoin(Role, Role.RoleId == UserFacility.role_id)    # جلب اسم الدور من العضوية
            .where(UserFacility.is_active == True)                   # العضويات النشطة فقط
        )

        if facility_id:                                              # عزل البيانات حسب المنشأة
            statement = statement.where(UserFacility.facility_id == facility_id) # حصر النتائج بالمنشأة الحالية

        return self.db.execute(statement).all()                      # تنفيذ وإرجاع القائمة


class ShiftRepository(BaseRepository[Shift]):                        # مستودع جدول الورديات
    """مستودع فترات الدوام والورديات"""

    def __init__(self, db: Session):                                 # مشيد المستودع
        super().__init__(Shift, db)                                  # تمرير موديل Shift والجلسة

    def get_by_name(
        self, shift_name: str, facility_id: int, exclude_shift_id: Optional[int] = None
    ) -> Optional[Shift]:                                            # دالة فحص تكرار اسم الوردية
        """فحص هل اسم الوردية موجود مسبقاً في هذه المنشأة لمنع التكرار"""
        statement = (
            select(Shift)
            .where(Shift.FacilityId == facility_id)                  # حصر البحث داخل المنشأة
            .where(Shift.ShiftName == shift_name.strip())            # مطابقة اسم الوردية
        )
        if exclude_shift_id is not None:                             # استثناء الوردية الحالية عند التعديل
            statement = statement.where(Shift.ShiftId != exclude_shift_id) # استثناء المعرف
        return self.db.scalars(statement).first()                    # إرجاع السجل أو None


class EmployeeShiftRepository(BaseRepository[EmployeeShift]):        # مستودع إسناد المناوبات
    """مستودع إدارة إسناد المناوبات للموظفين (tbEmployeeShifts)"""

    def __init__(self, db: Session):                                 # مشيد المستودع
        super().__init__(EmployeeShift, db)                          # تمرير موديل EmployeeShift والجلسة

    def get_assignments_by_facility(self, facility_id: int):         # دالة جلب مناوبات المنشأة
        """جلب جميع المناوبات المسندة لموظفي منشأة معينة عبر tbUserFacilities"""
        stmt = (
            select(EmployeeShift, User.UserFullName, Employee.Specialization) # الحقول المطلوبة للعرض
            .join(Employee, EmployeeShift.EmployeeId == Employee.EmployeeId) # ربط المناوبة بالموظف
            .join(User, Employee.UserId == User.UserId)              # ربط الموظف بالمستخدم
            .join(UserFacility, UserFacility.user_id == User.UserId) # ربط المستخدم بالمنشأة
            .where(
                UserFacility.facility_id == facility_id,             # حصر النتائج على المنشأة الحالية
                UserFacility.is_active == True,                      # العضوية نشطة
            )
            .order_by(EmployeeShift.EmployeeShiftId.desc())          # ترتيب تنازلي بالأحدث
        )
        return self.db.execute(stmt).all()                           # تنفيذ وإرجاع القائمة