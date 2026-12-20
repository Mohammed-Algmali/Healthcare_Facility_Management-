from typing import Optional
from sqlalchemy import select, func
from sqlalchemy.orm import Session, joinedload
from app.core.BaseRepository import BaseRepository
from app.modules.human_resources.models import Employee,Shift,EmployeeShift
from app.modules.users.models import User, Role, UserFacility


class EmployeeRepository(BaseRepository[Employee]):
    """
    مستودع الموظفين.

    مسؤول عن جلب سجلات الموظفين وربطها بحسابات المستخدمين
    والأدوار وعضويات المنشآت.
    """

    def __init__(self, db: Session):
        # تهيئة المستودع الأساسي وربطه بجدول الموظفين
        super().__init__(Employee, db)

    # ==========================================================================
    # 1. جلب قائمة الموظفين
        # ==========================================================================
    def get_employees_with_user_and_role(self, facility_id: int):
        """
        جلب جميع موظفي المنشأة المحددة الذين يمتلكون عضوية نشطة.

        لا يتم تصفية الموظفين حسب EmployeeStatus،
        حتى تظهر الحالات النشطة وغير النشطة والموقوفة.

        يتم إرجاع UserFacilityId لتحديد عضوية الموظف
        التي سيتم ربط إسناد المناوبة بها.
        """

        statement = (
            select(
                # رقم عضوية المستخدم في المنشأة
                UserFacility.user_facility_id.label("UserFacilityId"),

                # بيانات الموظف وحسابه
                Employee.EmployeeId,
                User.UserFullName,
                User.Username,
                User.UserPhone,
                User.UserEmail,
                Role.RoleName,
                Employee.Specialization,
                Employee.MedicalLicenseNumber,
                Employee.EmployeeStatus,
            )

            # ربط الموظف بحساب المستخدم الخاص به
            .join(
                User,
                User.UserId == Employee.UserId,
            )

            # ربط حساب المستخدم بعضويته في المنشأة
            .join(
                UserFacility,
                UserFacility.user_id == User.UserId,
            )

            # جلب اسم الدور مع السماح بعدم وجود دور مرتبط
            .outerjoin(
                Role,
                Role.RoleId == UserFacility.role_id,
            )

            # حصر النتائج في المنشأة المحددة والعضويات النشطة فقط
            .where(
                UserFacility.facility_id == facility_id,
                UserFacility.is_active.is_(True),
            )

            # ترتيب الموظفين من الأحدث إضافة إلى الأقدم
            .order_by(Employee.EmployeeCreatedAt.desc())
        )

        # تنفيذ الاستعلام وإرجاع النتائج
        return self.db.execute(statement).all()
    # ==========================================================================
    # 2. جلب موظف داخل منشأة محددة
    # ==========================================================================

    def get_employee_by_id_in_facility(
        self,
        employee_id: int,
        facility_id: int,
    ) -> Optional[Employee]:
        """
        جلب سجل الموظف بشرط انتمائه إلى المنشأة المحددة
        وامتلاكه عضوية نشطة فيها.

        يمنع هذا الاستعلام الوصول إلى موظف تابع لمنشأة أخرى
        بمجرد معرفة EmployeeId.
        """

        statement = (
            select(Employee)

            # ربط الموظف بعضوية حسابه في المنشأة
            .join(
                UserFacility,
                UserFacility.user_id == Employee.UserId,
            )

            # التحقق من رقم الموظف والمنشأة ونشاط العضوية
            .where(
                Employee.EmployeeId == employee_id,
                UserFacility.facility_id == facility_id,
                UserFacility.is_active.is_(True),
            )
        )

        # إرجاع سجل الموظف أو None إذا لم يكن ضمن المنشأة
        return self.db.execute(statement).scalars().first()

    # ==========================================================================
    # 3. جلب عضوية المستخدم في منشأة محددة
    # ==========================================================================

    def get_active_membership_by_user_and_facility(
        self,
        user_id: int,
        facility_id: int,
    ) -> Optional[UserFacility]:
        """
        جلب العضوية النشطة للمستخدم داخل المنشأة المحددة.

        يُستخدم هذا الاستعلام للوصول إلى الدور المرتبط بالعضوية
        الصحيحة دون التأثير على عضوياته في منشآت أخرى.
        """

        statement = (
            select(UserFacility)

            # مطابقة المستخدم والمنشأة والعضوية النشطة
            .where(
                UserFacility.user_id == user_id,
                UserFacility.facility_id == facility_id,
                UserFacility.is_active.is_(True),
            )

            # تفضيل العضوية الافتراضية عند وجود أكثر من سجل
            .order_by(UserFacility.is_default.desc())
        )

        # إرجاع العضوية أو None إذا لم توجد
        return self.db.execute(statement).scalars().first()


































# ==============================================================================
# 2. مستودع الورديات (ShiftRepository)
# ==============================================================================

class ShiftRepository(BaseRepository[Shift]):
    """
    مستودع الورديات.

    مسؤول عن عمليات الوصول إلى جدول tbShifts،
    مع توفير استعلامات تحافظ على عزل بيانات المنشآت.
    """

    def __init__(self, db: Session):
        # تهيئة المستودع الأساسي وربطه بجدول الورديات
        super().__init__(Shift, db)

    # --------------------------------------------------------------------------
    # 1. جلب جميع ورديات منشأة محددة
    # --------------------------------------------------------------------------

    def get_all_by_facility(
        self,
        facility_id: int,
    ) -> list[Shift]:
        """
        جلب جميع الورديات التابعة للمنشأة المحددة فقط.

        لا تستخدم هذه الدالة get_all الموروثة؛
        لأن get_all تعتمد على skip وlimit وليس FacilityId.
        """

        statement = (
            select(Shift)
            .where(
                Shift.FacilityId == facility_id
            )
            .order_by(
                Shift.ShiftId.desc()
            )
        )

        # تنفيذ الاستعلام وإرجاع كائنات الورديات
        return list(
            self.db.scalars(statement).all()
        )

    # --------------------------------------------------------------------------
    # 2. جلب وردية محددة داخل منشأة محددة
    # --------------------------------------------------------------------------

    def get_by_id_in_facility(
        self,
        shift_id: int,
        facility_id: int,
    ) -> Optional[Shift]:
        """
        جلب وردية محددة بشرط تطابق:
        - رقم الوردية.
        - رقم المنشأة المالكة لها.

        يمنع الوصول إلى وردية منشأة أخرى بمجرد معرفة ShiftId.
        """

        statement = (
            select(Shift)
            .where(
                Shift.ShiftId == shift_id,
                Shift.FacilityId == facility_id,
            )
        )

        # إرجاع الوردية أو None إذا لم توجد ضمن المنشأة
        return self.db.scalars(statement).first()

    # --------------------------------------------------------------------------
    # 3. البحث عن وردية بالاسم داخل منشأة محددة
    # --------------------------------------------------------------------------

    def get_by_name(
        self,
        shift_name: str,
        facility_id: int,
        exclude_shift_id: Optional[int] = None,
    ) -> Optional[Shift]:
        """
        التحقق من وجود اسم الوردية داخل المنشأة نفسها.

        تتم مقارنة الاسم بعد:
        - إزالة المسافات الخارجية.
        - توحيد حالة الأحرف الإنجليزية.

        يمكن استثناء الوردية الحالية عند تعديل اسمها.
        """

        # تنظيف الاسم وتوحيد حالة الأحرف
        normalized_name = shift_name.strip().lower()

        statement = (
            select(Shift)
            .where(
                Shift.FacilityId == facility_id,
                func.lower(func.trim(Shift.ShiftName))
                == normalized_name,
            )
        )

        # استثناء الوردية الحالية عند فحص الاسم أثناء التعديل
        if exclude_shift_id is not None:
            statement = statement.where(
                Shift.ShiftId != exclude_shift_id
            )

        # إرجاع الوردية الموجودة أو None
        return self.db.scalars(statement).first()
















#\\\\\\\\\\\\\\\\\\\\\\\\\\\\\\\\\\\\\\\\\\\\\\\\\\\\\\\\\\\\\\\\\\\\\\\\\\\\\\\\\\\\\\\\\\\\\\\\\\\\\\\\\\\\\


class EmployeeShiftRepository(BaseRepository[EmployeeShift]):
    """مستودع إدارة إسناد المناوبات للموظفين (tbEmployeeShifts)"""

    def __init__(self, db: Session):
        super().__init__(EmployeeShift, db)

    def get_assignments_by_facility(self, facility_id: int):
        """
        جلب جميع إسنادات المناوبات التابعة لمنشأة معينة
        مع التحميل المسبق للوردية والعضوية والحساب والملف الوظيفي
        لمنع مشكلة استعلامات N+1.
        """

        stmt = (
            select(
                EmployeeShift,
                User.UserFullName,
                Employee.Specialization,
            )
            # تحميل مسبق للعلاقات المستخدمة داخل EmployeeShiftService
            .options(
                joinedload(EmployeeShift.shift),
                joinedload(EmployeeShift.user_facility)
                .joinedload(UserFacility.user)
                .joinedload(User.employee),
            )
            # ربط الإسناد بعضوية الموظف المحددة مباشرة
            .join(
                UserFacility,
                UserFacility.user_facility_id == EmployeeShift.UserFacilityId,
            )
            # جلب حساب المستخدم المرتبط بعضوية المنشأة
            .join(
                User,
                User.UserId == UserFacility.user_id,
            )
            # الوصول إلى البيانات المهنية للموظف
            .join(
                Employee,
                Employee.UserId == User.UserId,
            )
            # عزل النتائج حسب المنشأة والعضويات النشطة
            .where(
                UserFacility.facility_id == facility_id,
                UserFacility.is_active.is_(True),
            )
            # ترتيب الإسنادات من الأحدث إلى الأقدم
            .order_by(EmployeeShift.EmployeeShiftId.desc())
        )

        # تنفيذ الاستعلام وإرجاع إسنادات المناوبات مع بيانات الموظفين
        return self.db.execute(stmt).all()

    def get_assignments_by_user_facility(
        self,
        user_facility_id: int,
        exclude_employee_shift_id: Optional[int] = None,
        only_active: bool = False,
    ) -> list[EmployeeShift]:
        """
        جلب إسنادات عضوية موظف محددة داخل منشأة واحدة.

        تستخدمها الخدمة لفحص تداخل المناوبات مع التحميل المسبق للوردية،
        وإمكانية استثناء الإسناد الجاري تعديله.
        """

        statement = (
            select(EmployeeShift)
            # تحميل الوردية مسبقاً لأن فحص التداخل يقرأ existing.shift لكل سجل
            .options(joinedload(EmployeeShift.shift))
            .where(
                EmployeeShift.UserFacilityId == user_facility_id
            )
        )

        # خيار تصفية الإسنادات النشطة فقط عند الحاجة
        if only_active:
            statement = statement.where(
                EmployeeShift.Status == "Active"
            )

        # عند التعديل نستثني السجل الحالي من فحص التداخل
        if exclude_employee_shift_id is not None:
            statement = statement.where(
                EmployeeShift.EmployeeShiftId != exclude_employee_shift_id
            )

        return list(self.db.scalars(statement).all())