
from datetime import date, datetime, timedelta
from typing import List, Optional
from sqlalchemy.orm import Session
from decimal import Decimal

# الكلاس الأساسي للخدمات
from app.core.BaseService import BaseService

# الاستثناءات المستخدمة مباشرة داخل الخدمة
from app.core.exceptions import ForbiddenException

# الأدوات والخدمات المساعدة
from app.modules.auth.utils import get_password_hash
from app.modules.facilities.models import Facility

# الموديلات
from app.modules.human_resources.models import Employee
from app.modules.users.models import User, UserFacility

# مستودعات الموارد البشرية
from app.modules.human_resources.repository import (
    EmployeeRepository,
    ShiftRepository,
    EmployeeShiftRepository,
)

# مخططات الموارد البشرية
from app.modules.human_resources.schemas import (
    EmployeeRegisterRequest,
    EmployeeRegisterResponse,
    EmployeeListItemResponse,
    EmployeeUpdateRequest,
    EmployeeDetailResponse,

    # مخططات إدارة الورديات
    ShiftCreate,
    ShiftUpdateRequest,
    ShiftResponse,
    ShiftListItemResponse,

    # مخططات إسناد المناوبات
    EmployeeShiftCreate,
    EmployeeShiftUpdate,
    EmployeeShiftResponse,
)

# المستودعات والوحدات الأخرى
from app.modules.medical_records.repository import MedicalFileRepository
from app.modules.users.repository import UserRepository, RoleRepository




class EmployeeService(BaseService):
    """خدمة إدارة الموظفين والأطباء وربطهم بالمنشأة والدور عبر tbUserFacilities."""

    def __init__(self, db: Session):
        super().__init__(db)
        self.employee_repo = EmployeeRepository(db)
        self.user_repo = UserRepository(db)
        self.role_repo = RoleRepository(db)
        self.medical_file_repo = MedicalFileRepository(db)

        
    def register_employee(
        self,
        data: EmployeeRegisterRequest,
        current_user_facility_id: int,
        data_scope: Optional[str] = "ASSIGNED",
    ) -> EmployeeRegisterResponse:
        """
        تسجيل موظف جديد وربطه بالمنشأة والدور في جدول tbUserFacilities،
        مع التحقق من نطاق الصلاحية وملكية الدور وإنشاء الملف الطبي.
        """

        # =========================================================
        # 1. تحديد نطاق البيانات والمنشأة المستهدفة
        # =========================================================

        self.ensure_condition(
            current_user_facility_id is not None,
            "لا يمكن تحديد المنشأة الحالية للمستخدم.",
        )

        # توحيد قيمة نطاق البيانات سواء وصلت كنص أو Enum
        scope_value = getattr(data_scope, "value", data_scope)
        normalized_scope = str(scope_value or "ASSIGNED").strip().upper()

        if normalized_scope == "ALL":

            # لا يسمح بنطاق ALL إلا لمستخدم تابع للمنصة
            current_facility = self.ensure_exists(
                lambda fid: self.db.get(Facility, fid),
                current_user_facility_id,
                "منشأة المستخدم الحالي",
            )

            current_facility_type = str(
                getattr(current_facility.FacilityType, "value",
                        current_facility.FacilityType)
            ).strip().casefold()

            if current_facility_type != "platform":
                raise ForbiddenException(
                    "نطاق ALL متاح فقط للمستخدمين التابعين للمنصة."
                )

            # تحديد المنشأة التي سيتم تسجيل الموظف فيها
            target_facility_id = (
                data.User.FacilityId
                if data.User.FacilityId is not None
                else current_user_facility_id
            )

        elif normalized_scope == "ASSIGNED":

            # منع المستخدم من اختيار منشأة خارج منشأته
            if (
                data.User.FacilityId is not None
                and data.User.FacilityId != current_user_facility_id
            ):
                raise ForbiddenException(
                    "لا يمكنك تسجيل موظف في منشأة أخرى خارج نطاق منشأتك."
                )

            target_facility_id = current_user_facility_id

        else:
            raise ForbiddenException(
                "نطاق البيانات المسموح به غير صالح."
            )

        # =========================================================
        # 2. التحقق من وجود المنشأة المستهدفة ونشاطها
        # =========================================================

        facility = self.ensure_exists(
            lambda fid: self.db.get(Facility, fid),
            target_facility_id,
            "المنشأة الطبية",
        )

        self.ensure_condition(
            str(facility.FacilityStatus).strip().casefold() == "active",
            "لا يمكن إضافة موظف إلى منشأة غير نشطة.",
        )

        # =========================================================
        # 3. التحقق من الدور الوظيفي وملكيته
        # =========================================================

        # التأكد من وجود الدور
        role = self.ensure_exists(
            self.role_repo.get_by_id,
            data.User.RoleId,
            "الدور الوظيفي",
        )

        # التأكد من أن الدور نشط
        self.ensure_condition(
            str(role.RoleStatus).strip().casefold() == "active",
            "الدور الوظيفي المحدد غير نشط حالياً.",
        )

        # يجب أن يكون الدور تابعاً للمنشأة المستهدفة نفسها.
        # لا يسمح بإسناد دور منشأة أخرى أو دور المنصة إلى منشأة طبية.
        if role.FacilityId != target_facility_id:
            raise ForbiddenException(
                "لا يمكن إسناد هذا الدور؛ لأنه لا يتبع المنشأة المحددة."
            )

        # =========================================================
        # 4. التحقق من عدم تكرار بيانات الحساب
        # =========================================================

        # منع تكرار اسم المستخدم
        self.ensure_unique(
            self.user_repo.get_by_username,
            data.User.Username,
            "اسم المستخدم",
        )

        # منع تكرار البريد الإلكتروني
        if data.User.UserEmail:
            self.ensure_unique(
                lambda email: self.db.query(User)
                .filter(User.UserEmail == email)
                .first(),
                data.User.UserEmail,
                "البريد الإلكتروني",
            )

        # منع تكرار رقم الهاتف
        if data.User.UserPhone:
            self.ensure_unique(
                lambda phone: self.db.query(User)
                .filter(User.UserPhone == phone)
                .first(),
                data.User.UserPhone,
                "رقم الهاتف",
            )

        # =========================================================
        # 5. التحقق من عدم تكرار الترخيص المهني
        # =========================================================

        if data.Employee.MedicalLicenseNumber:
            self.ensure_unique(
                lambda license_number: self.db.query(Employee)
                .filter(
                    Employee.MedicalLicenseNumber == license_number
                )
                .first(),
                data.Employee.MedicalLicenseNumber,
                "رقم ترخيص مزاولة المهنة",
            )

        # =========================================================
        # 6. تنفيذ الإنشاءات ضمن معاملة واحدة
        # =========================================================

        def _create_employee_transaction():

            # تجهيز بيانات المستخدم
            user_dict = data.User.model_dump()

            # استخراج كلمة المرور والدور ورقم المنشأة من بيانات الحساب
            plain_password = user_dict.pop("Password")
            role_id = user_dict.pop("RoleId")
            user_dict.pop("FacilityId", None)

            # تشفير كلمة المرور قبل تخزينها
            user_dict["Password"] = get_password_hash(plain_password)
            user_dict["UserStatus"] = "Active"

            # -----------------------------------------------------
            # إنشاء حساب المستخدم
            # -----------------------------------------------------

            new_user = self.user_repo.create_without_commit(user_dict)

            # -----------------------------------------------------
            # إنشاء عضوية المستخدم في المنشأة وربط الدور بها
            # -----------------------------------------------------

            self.db.add(
                UserFacility(
                    user_id=new_user.UserId,
                    facility_id=target_facility_id,
                    role_id=role_id,
                    is_active=True,
                    is_default=True,
                )
            )

            # -----------------------------------------------------
            # إنشاء السجل الوظيفي
            # -----------------------------------------------------

            emp_dict = data.Employee.model_dump()

            emp_dict["UserId"] = new_user.UserId
            emp_dict["EmployeeStatus"] = "Active"

            new_employee = self.employee_repo.create_without_commit(
                emp_dict
            )

            # -----------------------------------------------------
            # إنشاء ملف طبي خاص بالمستخدم داخل المنشأة
            # -----------------------------------------------------

            # يتكون الرقم من رقم المنشأة ورقم المستخدم
            generated_record_num = (
                f"MRN-{target_facility_id}-{new_user.UserId:06d}"
            )

            self.medical_file_repo.create_without_commit(
                {
                    "user_id": new_user.UserId,
                    "facility_id": target_facility_id,
                    "record_num": generated_record_num,
                    "status": "Active",
                    "notes": "ملف طبي مهني تم إنشاؤه تلقائياً للموظف عند التعيين",
                }
            )

            return new_user, new_employee, role_id

        # تنفيذ العملية وحفظ جميع السجلات أو التراجع عنها جميعاً
        new_user, new_employee, role_id = self.run_in_transaction(
            _create_employee_transaction,
            "تسجيل موظف جديد",
        )

        # تحديث الكائنات بعد الحفظ
        self.db.refresh(new_user)
        self.db.refresh(new_employee)

        # =========================================================
        # 7. تجهيز الاستجابة
        # =========================================================

        return EmployeeRegisterResponse(
            EmployeeId=new_employee.EmployeeId,
            UserId=new_user.UserId,
            FacilityId=target_facility_id,
            UserFullName=new_user.UserFullName,
            Username=new_user.Username,
            RoleId=role_id,
            Specialization=new_employee.Specialization,
            MedicalLicenseNumber=new_employee.MedicalLicenseNumber,
            EmployeeStatus=new_employee.EmployeeStatus,
            EmployeeCreatedAt=new_employee.EmployeeCreatedAt,
        )



    def get_all_employees(
            self,
            current_user_facility_id: int,
        ) -> List[EmployeeListItemResponse]:
            """
            جلب قائمة موظفي المنشأة التي ينتمي إليها المستخدم الحالي.
            """

            # التأكد من تحديد منشأة المستخدم الحالي
            self.ensure_condition(
                current_user_facility_id is not None,
                "لا يمكن تحديد المنشأة الحالية للمستخدم.",
            )

            # جلب موظفي المنشأة الحالية فقط
            results = self.employee_repo.get_employees_with_user_and_role(
                current_user_facility_id
            )

            # تحويل نتائج الاستعلام إلى مخطط الاستجابة
            return [
                EmployeeListItemResponse(
                    # رقم عضوية الموظف في المنشأة
                    UserFacilityId=row.UserFacilityId,

                    # البيانات الأساسية
                    EmployeeId=row.EmployeeId,
                    UserFullName=row.UserFullName,
                    Username=row.Username,
                    UserPhone=row.UserPhone,
                    UserEmail=row.UserEmail,

                    # البيانات المهنية
                    RoleName=row.RoleName or "غير محدد",
                    Specialization=row.Specialization,
                    MedicalLicenseNumber=row.MedicalLicenseNumber,

                    # الحالة الوظيفية
                    EmployeeStatus=row.EmployeeStatus,
                )
                for row in results
            ]



        # ==========================================================================
    # جلب تفاصيل موظف داخل المنشأة الحالية
    # ==========================================================================

    def get_employee_by_id(
        self,
        employee_id: int,
        current_user_facility_id: int,
    ) -> EmployeeDetailResponse:
        """
        جلب التفاصيل الكاملة لموظف محدد ضمن المنشأة الحالية.

        يتم التأكد من وجود عضوية نشطة للموظف في المنشأة،
        لمنع الوصول إلى موظفي منشآت أخرى.
        """

        # التأكد من تحديد المنشأة الحالية للمستخدم
        self.ensure_condition(
            current_user_facility_id is not None,
            "لا يمكن تحديد المنشأة الحالية للمستخدم.",
        )

        # جلب الموظف بشرط انتمائه إلى المنشأة وامتلاكه عضوية نشطة
        employee = self.ensure_exists(
            lambda _: self.employee_repo.get_employee_by_id_in_facility(
                employee_id,
                current_user_facility_id,
            ),
            employee_id,
            "الموظف",
        )

        # جلب حساب المستخدم المرتبط بالموظف
        user = self.ensure_exists(
            self.user_repo.get_by_id,
            employee.UserId,
            "حساب المستخدم المرتبط بالموظف",
        )

        # بناء الاستجابة باستخدام بيانات العضوية في المنشأة الحالية
        return self._build_employee_detail_response(
            user,
            employee,
            current_user_facility_id,
        )




        # ==========================================================================
    # تعديل بيانات الموظف وحسابه وفق نظام الصلاحيات
    # ==========================================================================

    def update_employee(
        self,
        employee_id: int,
        data: EmployeeUpdateRequest,
        update_access: dict,
    ) -> EmployeeDetailResponse:
        """
        تحديث بيانات الموظف وحسابه وفق الصلاحيات الممنوحة.

        يتم:
        1. تحديد نطاق المنشأة.
        2. جلب الموظف من المنشأة الحالية فقط.
        3. تحديد الحقول التي تغيرت فعلياً.
        4. التحقق من allowed_fields.
        5. التحقق من تكرار البيانات الفريدة.
        6. تحديث الدور في عضوية المنشأة الحالية فقط.
        7. تنفيذ جميع التغييرات ضمن معاملة واحدة.
        """

        # ==================================================================
        # 1. استخراج وتوحيد نطاق الصلاحية
        # ==================================================================

        raw_scope = update_access.get("data_scope")

        # دعم قيمة Enum أو النص العادي
        if hasattr(raw_scope, "value"):
            raw_scope = raw_scope.value

        normalized_scope = (
            str(raw_scope).strip().upper()
            if raw_scope is not None
            else ""
        )

        # التأكد من أن نطاق الصلاحية صحيح
        if normalized_scope not in ("ALL", "ASSIGNED"):
            raise ForbiddenException(
                "نطاق صلاحية تعديل الموظف غير صالح."
            )

        # أخذ المنشأة من سياق الصلاحيات، وليس من بيانات العميل
        facility_id = update_access.get("facility_id")

        self.ensure_condition(
            facility_id is not None,
            "لا يمكن تحديد المنشأة المرتبطة بصلاحية المستخدم.",
        )

        # في وحدة الموظفين يبقى التعديل محصوراً بمنشأة المستخدم الحالية.
        # نطاق ALL لا يوسع هذا المسار ليشمل موظفي المنشآت الأخرى.

        # ==================================================================
        # 2. تنفيذ التعديل داخل معاملة واحدة
        # ==================================================================

        def operation():

            # --------------------------------------------------------------
            # جلب الموظف ضمن المنشأة الحالية والعضوية النشطة فقط
            # --------------------------------------------------------------

            employee = self.ensure_exists(
                lambda _: self.employee_repo.get_employee_by_id_in_facility(
                    employee_id,
                    facility_id,
                ),
                employee_id,
                "الموظف",
            )

            # جلب حساب المستخدم المرتبط بالموظف
            user = self.ensure_exists(
                self.user_repo.get_by_id,
                employee.UserId,
                "حساب المستخدم المرتبط بالموظف",
            )

            # جلب عضوية الموظف النشطة في المنشأة الحالية فقط
            membership = self.ensure_exists(
                lambda _: self.employee_repo.get_active_membership_by_user_and_facility(
                    user.UserId,
                    facility_id,
                ),
                user.UserId,
                "عضوية الموظف في المنشأة الحالية",
            )

            # --------------------------------------------------------------
            # استخراج البيانات المرسلة من مخططي المستخدم والموظف
            # --------------------------------------------------------------

            # استخراج بيانات الحساب دون رقم الدور؛ لأنه محفوظ في UserFacility
            user_update_dict = data.User.model_dump(
                exclude_unset=True
            )

            requested_role_id = user_update_dict.pop(
                "RoleId",
                membership.role_id,
            )

            # استخراج البيانات المهنية للموظف
            employee_update_dict = data.Employee.model_dump(
                exclude_unset=True
            )

            # --------------------------------------------------------------
            # مقارنة بيانات الحساب مع البيانات الموجودة في قاعدة البيانات
            # --------------------------------------------------------------

            changed_user_fields = {
                field: new_value
                for field, new_value in user_update_dict.items()
                if getattr(user, field) != new_value
            }

            # --------------------------------------------------------------
            # مقارنة البيانات المهنية مع سجل الموظف
            # --------------------------------------------------------------

            changed_employee_fields = {
                field: new_value
                for field, new_value in employee_update_dict.items()
                if getattr(employee, field) != new_value
            }

            # التحقق مما إذا كان الدور الوظيفي قد تغير
            role_changed = membership.role_id != requested_role_id

            # --------------------------------------------------------------
            # تجميع أسماء الحقول التي تغيرت فعلياً
            # --------------------------------------------------------------

            changed_fields = (
                set(changed_user_fields.keys())
                | set(changed_employee_fields.keys())
            )

            # إضافة RoleId إذا تغير الدور داخل العضوية
            if role_changed:
                changed_fields.add("RoleId")

            # إذا لم تتغير أي قيمة، نعيد البيانات دون تعديل
            if not changed_fields:
                return employee, user

            # ==================================================================
            # 3. التحقق من صلاحيات تعديل الحقول المتغيرة فقط
            # ==================================================================

            # يجب أن يحتوي سياق الصلاحيات على allowed_fields
            if "allowed_fields" not in update_access:
                raise ForbiddenException(
                    "لم يتم تحديد صلاحيات تعديل حقول الموظف."
                )

            # لا نسمح بتعديل أي حقل إذا لم تُحدد صلاحيات الحقول
            raw_allowed_fields = update_access["allowed_fields"]

            allowed_fields = set(raw_allowed_fields or [])

            # استخراج الحقول التي لا يمتلك المستخدم صلاحية تعديلها
            forbidden_fields = changed_fields - allowed_fields

            if forbidden_fields:
                raise ForbiddenException(
                    "غير مسموح لك بتعديل الحقول التالية: "
                    + ", ".join(sorted(forbidden_fields))
                )

            # ==================================================================
            # 4. فحص تكرار البيانات الفريدة عند تغيرها فقط
            # ==================================================================

            # فحص اسم المستخدم مع استثناء الحساب الحالي
            if "Username" in changed_user_fields:
                self.ensure_unique(
                    lambda value: self.db.query(User)
                    .filter(
                        User.Username == value,
                        User.UserId != user.UserId,
                    )
                    .first(),
                    changed_user_fields["Username"],
                    "اسم المستخدم",
                )

            # فحص البريد الإلكتروني مع استثناء الحساب الحالي
            if "UserEmail" in changed_user_fields:
                self.ensure_unique(
                    lambda value: self.db.query(User)
                    .filter(
                        User.UserEmail == value,
                        User.UserId != user.UserId,
                    )
                    .first(),
                    changed_user_fields["UserEmail"],
                    "البريد الإلكتروني",
                )

            # فحص رقم الهاتف مع استثناء الحساب الحالي
            if "UserPhone" in changed_user_fields:
                self.ensure_unique(
                    lambda value: self.db.query(User)
                    .filter(
                        User.UserPhone == value,
                        User.UserId != user.UserId,
                    )
                    .first(),
                    changed_user_fields["UserPhone"],
                    "رقم الهاتف",
                )

            # فحص رقم الترخيص المهني عند تغييره فقط
            if (
                "MedicalLicenseNumber" in changed_employee_fields
                and changed_employee_fields["MedicalLicenseNumber"]
            ):
                self.ensure_unique(
                    lambda value: self.db.query(Employee)
                    .filter(
                        Employee.MedicalLicenseNumber == value,
                        Employee.EmployeeId != employee.EmployeeId,
                    )
                    .first(),
                    changed_employee_fields["MedicalLicenseNumber"],
                    "رقم ترخيص مزاولة المهنة",
                )

            # ==================================================================
            # 5. التحقق من الدور الجديد عند تغييره
            # ==================================================================

            if role_changed:

                # التأكد من وجود الدور المحدد
                role = self.ensure_exists(
                    self.role_repo.get_by_id,
                    requested_role_id,
                    "الدور الوظيفي",
                )

                # التأكد من أن الدور نشط
                role_status = getattr(
                    role.RoleStatus,
                    "value",
                    role.RoleStatus,
                )

                self.ensure_condition(
                    str(role_status).strip().casefold() == "active",
                    "الدور الوظيفي المحدد غير نشط حالياً.",
                )

                # منع إسناد دور تابع لمنشأة أخرى
                if role.FacilityId != facility_id:
                    raise ForbiddenException(
                        "لا يمكن إسناد دور لا يتبع المنشأة الحالية."
                    )

            # ==================================================================
            # 6. تطبيق التغييرات على جدول المستخدمين
            # ==================================================================

            if changed_user_fields:

                # إنشاء مخطط جزئي يحتوي على الحقول المتغيرة فقط.
                # القيم سبق التحقق منها بواسطة EmployeeUserUpdate.
                user_patch = type(data.User).model_construct(
                    _fields_set=set(changed_user_fields),
                    **changed_user_fields,
                )

                # تطبيق التعديلات باستخدام آلية BaseService الموحدة
                self.apply_patch(
                    user,
                    user_patch,
                    self.user_repo,
                )

            # ==================================================================
            # 7. تطبيق التغييرات على جدول الموظفين
            # ==================================================================

            if changed_employee_fields:

                # إنشاء مخطط جزئي للحقول المهنية المتغيرة فقط
                employee_patch = type(data.Employee).model_construct(
                    _fields_set=set(changed_employee_fields),
                    **changed_employee_fields,
                )

                # تطبيق التعديلات باستخدام آلية BaseService الموحدة
                self.apply_patch(
                    employee,
                    employee_patch,
                    self.employee_repo,
                )

            # ==================================================================
            # 8. تحديث الدور في عضوية المنشأة الحالية فقط
            # ==================================================================

            if role_changed:

                # تحديث role_id في العضوية التي حددناها بالمنشأة الحالية
                membership.role_id = requested_role_id

            # إرجاع الكائنات بعد تجهيز التغييرات للحفظ
            return employee, user

        # ==================================================================
        # 9. حفظ جميع التغييرات داخل معاملة واحدة
        # ==================================================================

        employee, user = self.run_in_transaction(
            operation,
            "تعديل بيانات الموظف",
        )

        # تحديث الكائنات بعد نجاح الحفظ
        self.db.refresh(user)
        self.db.refresh(employee)

        # بناء الاستجابة النهائية بعد التعديل
        return self._build_employee_detail_response(
            user,
            employee,
            facility_id,
        )


        # ==========================================================================
    # بناء استجابة تفاصيل الموظف
    # ==========================================================================

    def _build_employee_detail_response(
        self,
        user,
        employee,
        facility_id: int,
    ) -> EmployeeDetailResponse:
        """
        تجميع بيانات الحساب والموظف والدور من عضوية المنشأة المحددة.

        تستخدم مخطط EmployeeDetailResponse الموروث لجمع
        بيانات المستخدم والبيانات المهنية في استجابة واحدة.
        """

        # جلب عضوية المستخدم النشطة في المنشأة الحالية فقط
        membership = self.ensure_exists(
            lambda _: self.employee_repo.get_active_membership_by_user_and_facility(
                user.UserId,
                facility_id,
            ),
            user.UserId,
            "عضوية الموظف في المنشأة الحالية",
        )

        # التأكد من وجود دور مرتبط بالعضوية
        self.ensure_condition(
            membership.role_id is not None,
            "لا يوجد دور وظيفي مرتبط بالموظف في المنشأة الحالية.",
        )

        # بناء الاستجابة باستخدام مخطط التفاصيل الموروث
        return EmployeeDetailResponse(
            # بيانات تعريف الموظف
            EmployeeId=employee.EmployeeId,
            UserId=user.UserId,

            # بيانات العضوية الحالية
            FacilityId=facility_id,
            RoleId=membership.role_id,

            # بيانات حساب المستخدم
            UserFullName=user.UserFullName,
            Username=user.Username,
            UserEmail=user.UserEmail,
            UserPhone=user.UserPhone,
            gender=user.gender,
            birth_date=user.birth_date,
            UserAddress=user.UserAddress,
            UserStatus=user.UserStatus,

            # بيانات الموظف المهنية والطبية
            MedicalLicenseNumber=employee.MedicalLicenseNumber,
            Specialization=employee.Specialization,
            Qualification=employee.Qualification,
            EmergencyContactPhone=employee.EmergencyContactPhone,
            Notes=employee.Notes,
            EmployeeStatus=employee.EmployeeStatus,

            # تاريخ إنشاء سجل الموظف
            EmployeeCreatedAt=employee.EmployeeCreatedAt,
        )
















#\\\\\\\\\\\\\\\\\\\\\\\\\\\\\\\\\\\\\\\\\\\\\\\\\\\\\\\\\\\\\\\\\\\\\\\\\\\\\\\\\\\\\\\\\\\\\\\\\\\\\\\\\\\\\







# ==============================================================================
# خدمة إدارة الورديات (ShiftService)
# ==============================================================================

class ShiftService(BaseService):
    """
    خدمة إدارة الورديات.

    المسؤوليات:
    1. إنشاء ورديات المنشأة وفق نطاق الصلاحية.
    2. جلب الورديات مع عزل بيانات المنشآت.
    3. جلب تفاصيل وردية داخل المنشأة المسموح بها.
    4. تحديد الحقول التي تغيرت فعلياً.
    5. التحقق من صلاحيات FIELD باستخدام allowed_fields.
    6. فحص صحة البيانات وعدم تكرار اسم الوردية.
    7. حفظ التعديلات داخل معاملة واحدة.
    """

    # الحالات المعتمدة للوردية
    VALID_SHIFT_STATUSES = {"ACTIVE", "INACTIVE"}

    def __init__(self, db: Session):
        # الاستفادة من وظائف BaseService المشتركة
        super().__init__(db)

        # تهيئة مستودع الورديات
        self.shift_repo = ShiftRepository(db)

    # ==========================================================================
    # 1. دوال التحقق المساعدة
    # ==========================================================================

    @staticmethod
    def _normalize_scope(data_scope) -> str:
        """
        توحيد نطاق الصلاحية سواء وصل كنص أو Enum.
        """

        raw_scope = getattr(data_scope, "value", data_scope)

        return str(raw_scope or "").strip().upper()

    @staticmethod
    def _normalize_enum_value(value) -> str:
        """
        تحويل قيمة Enum أو النص إلى نص موحد للمقارنة.
        """

        return str(
            getattr(value, "value", value)
        ).strip()

    def _validate_shift_values(
        self,
        start_time,
        end_time,
        grace_period_minutes,
        total_hours,
    ) -> bool:
        """
        التحقق من القيم الأساسية للوردية.

        يعيد True إذا كانت الوردية تمتد إلى اليوم التالي،
        وFalse إذا كانت تنتهي في اليوم نفسه.
        """

        # منع تحديد وقت بداية ونهاية متطابقين
        self.ensure_condition(
            start_time != end_time,
            "وقت بداية الوردية ووقت نهايتها لا يمكن أن يكونا متطابقين.",
        )

        # منع فترة سماح سالبة
        self.ensure_condition(
            grace_period_minutes >= 0,
            "فترة السماح لا يمكن أن تكون قيمة سالبة.",
        )

        # تحويل إجمالي الساعات إلى Decimal للتحقق الدقيق
        normalized_hours = Decimal(str(total_hours))

        # التحقق من أن إجمالي الساعات أكبر من صفر ولا يتجاوز 24 ساعة
        self.ensure_condition(
            Decimal("0") < normalized_hours <= Decimal("24"),
            "إجمالي ساعات الوردية يجب أن يكون أكبر من صفر ولا يتجاوز 24 ساعة.",
        )

        # تحديد ما إذا كانت الوردية ليلية وتمتد لليوم التالي
        return end_time < start_time

    def _ensure_active_facility(self, facility_id: int):
        """
        التحقق من وجود المنشأة المستهدفة وأنها نشطة.
        """

        facility = self.ensure_exists(
            lambda fid: self.db.get(Facility, fid),
            facility_id,
            "المنشأة المستهدفة",
        )

        facility_status = self._normalize_enum_value(
            facility.FacilityStatus
        ).casefold()

        self.ensure_condition(
            facility_status == "active",
            "لا يمكن إنشاء وردية لمنشأة غير نشطة.",
        )

        return facility

    # ==========================================================================
    # 2. إنشاء وردية جديدة (Create Shift)
    # ==========================================================================

    def create_shift(
        self,
        data: ShiftCreate,
        current_user_facility_id: int,
        data_scope: Optional[str] = "ASSIGNED",
    ) -> ShiftResponse:
        """
        إنشاء وردية جديدة وربطها بالمنشأة المستهدفة.

        النطاقات:
        - ASSIGNED: الإنشاء داخل منشأة المستخدم فقط.
        - ALL: يسمح لمستخدم المنصة بتحديد المنشأة المستهدفة.

        لا يتم أخذ صلاحية تحديد المنشأة من بيانات العميل وحدها؛
        بل يتم فحص نطاق الصلاحية أولاً.
        """

        # التأكد من تحديد المنشأة الحالية للمستخدم
        self.ensure_condition(
            current_user_facility_id is not None,
            "لا يمكن تحديد المنشأة الحالية للمستخدم.",
        )

        # توحيد نطاق الصلاحية
        normalized_scope = self._normalize_scope(data_scope)

        if normalized_scope == "ALL":

            # جلب منشأة المستخدم الحالي للتحقق من أنها منشأة المنصة
            current_facility = self.ensure_exists(
                lambda fid: self.db.get(Facility, fid),
                current_user_facility_id,
                "منشأة المستخدم الحالي",
            )

            current_facility_type = self._normalize_enum_value(
                current_facility.FacilityType
            ).casefold()

            # لا يسمح باستخدام ALL إلا لمنشأة المنصة
            if current_facility_type != "platform":
                raise ForbiddenException(
                    "نطاق ALL متاح فقط للمستخدمين التابعين للمنصة."
                )

            # تحديد المنشأة المستهدفة
            target_facility_id = (
                data.FacilityId
                if data.FacilityId is not None
                else current_user_facility_id
            )

        elif normalized_scope == "ASSIGNED":

            # منع المستخدم من إرسال رقم منشأة خارج منشأته
            if (
                data.FacilityId is not None
                and data.FacilityId != current_user_facility_id
            ):
                raise ForbiddenException(
                    "لا يمكنك إنشاء وردية في منشأة أخرى خارج نطاق منشأتك."
                )

            # ربط الوردية بمنشأة المستخدم الحالية
            target_facility_id = current_user_facility_id

        else:
            raise ForbiddenException(
                "نطاق صلاحية إنشاء الوردية غير صالح."
            )

        # تجهيز القيم التي ستستخدم أثناء الإنشاء
        is_overnight = self._validate_shift_values(
            start_time=data.StartTime,
            end_time=data.EndTime,
            grace_period_minutes=data.GracePeriodMinutes,
            total_hours=data.TotalHours,
        )

        def operation():

            # --------------------------------------------------------------
            # التحقق من وجود المنشأة ونشاطها
            # --------------------------------------------------------------

            self._ensure_active_facility(target_facility_id)

            # --------------------------------------------------------------
            # منع تكرار اسم الوردية داخل المنشأة نفسها
            # --------------------------------------------------------------

            self.ensure_unique(
                lambda name: self.shift_repo.get_by_name(
                    shift_name=name,
                    facility_id=target_facility_id,
                ),
                data.ShiftName,
                "اسم الوردية داخل المنشأة",
            )

            # --------------------------------------------------------------
            # تجهيز بيانات الوردية للحفظ
            # --------------------------------------------------------------

            shift_dict = data.model_dump(
                exclude={"FacilityId"}
            )

            # تحديد المنشأة من سياق الصلاحيات
            shift_dict["FacilityId"] = target_facility_id

            # تحديد الوردية الليلية من أوقات البداية والنهاية
            shift_dict["IsOvernight"] = is_overnight

            # الحالة الافتراضية عند إنشاء وردية جديدة
            shift_dict["ShiftStatus"] = "Active"

            # تخزين إجمالي الساعات بدقة عشرية
            shift_dict["TotalHours"] = Decimal(
                str(data.TotalHours)
            )

            # إنشاء الوردية دون Commit حتى تكتمل المعاملة الموحدة
            return self.shift_repo.create_without_commit(
                shift_dict
            )

        # تنفيذ الإنشاء وحفظه داخل معاملة واحدة
        new_shift = self.run_in_transaction(
            operation,
            "إنشاء وردية جديدة",
        )

        # تحديث الكائن بعد نجاح الحفظ
        self.db.refresh(new_shift)

        # إرجاع استجابة الوردية
        return ShiftResponse.model_validate(new_shift)

    # ==========================================================================
    # 3. جلب جميع ورديات المنشأة (Get All Shifts)
    # ==========================================================================

    def get_all_shifts(
        self,
        facility_id: int,
    ) -> List[ShiftListItemResponse]:
        """
        جلب جميع الورديات التابعة للمنشأة الحالية فقط.
        """

        # التأكد من تحديد المنشأة
        self.ensure_condition(
            facility_id is not None,
            "لا يمكن تحديد المنشأة المطلوب جلب وردياتها.",
        )

        # التأكد من وجود المنشأة
        self.ensure_exists(
            lambda fid: self.db.get(Facility, fid),
            facility_id,
            "المنشأة",
        )

        # جلب الورديات باستخدام استعلام مقيد برقم المنشأة
        results = self.shift_repo.get_all_by_facility(
            facility_id
        )

        # تحويل نتائج قاعدة البيانات إلى مخططات الاستجابة
        return [
            ShiftListItemResponse.model_validate(shift)
            for shift in results
        ]

    # ==========================================================================
    # 4. جلب تفاصيل وردية محددة (Get Shift Details)
    # ==========================================================================

    def get_shift_by_id(
        self,
        shift_id: int,
        facility_id: int,
    ) -> ShiftResponse:
        """
        جلب تفاصيل وردية محددة داخل المنشأة الحالية فقط.

        لا يكفي معرفة ShiftId للوصول إلى الوردية؛
        بل يجب أن يتطابق FacilityId أيضاً.
        """

        # التأكد من تحديد المنشأة
        self.ensure_condition(
            facility_id is not None,
            "لا يمكن تحديد المنشأة الحالية للمستخدم.",
        )

        # جلب الوردية بشرط تطابق رقمها ورقم المنشأة
        shift = self.ensure_exists(
            lambda sid: self.shift_repo.get_by_id_in_facility(
                shift_id=sid,
                facility_id=facility_id,
            ),
            shift_id,
            "الوردية",
        )

        # إرجاع تفاصيل الوردية
        return ShiftResponse.model_validate(shift)

    # ==========================================================================
    # 5. تعديل وردية وفق الصلاحيات (Update Shift)
    # ==========================================================================

    def update_shift(
        self,
        shift_id: int,
        data: ShiftUpdateRequest,
        update_access: dict,
    ) -> ShiftResponse:
        """
        تعديل بيانات وردية وفق صلاحيات المستخدم.

        يتم:
        1. تحديد نطاق المنشأة.
        2. جلب الوردية من المنشأة الحالية فقط.
        3. استخراج الحقول المرسلة.
        4. مقارنة القيم المرسلة بالقيم الأصلية.
        5. التحقق من allowed_fields.
        6. فحص التكرار وصحة القيم.
        7. تحديث IsOvernight عند تغيير الأوقات.
        8. تنفيذ جميع التغييرات داخل معاملة واحدة.
        """

        # ==================================================================
        # 1. التحقق من سياق الصلاحيات
        # ==================================================================

        if not isinstance(update_access, dict):
            raise ForbiddenException(
                "سياق صلاحيات تعديل الوردية غير صالح."
            )

        # استخراج نطاق الصلاحية
        normalized_scope = self._normalize_scope(
            update_access.get("data_scope")
        )

        # قبول النطاقات المعتمدة فقط
        if normalized_scope not in ("ALL", "ASSIGNED"):
            raise ForbiddenException(
                "نطاق صلاحية تعديل الوردية غير صالح."
            )

        # استخراج المنشأة من سياق الصلاحيات
        facility_id = update_access.get("facility_id")

        self.ensure_condition(
            facility_id is not None,
            "لا يمكن تحديد المنشأة المرتبطة بصلاحية المستخدم.",
        )

        # في هذه الوحدة نلتزم بعزل الوردية داخل منشأة العضوية الحالية،
        # كما هو مطبق في مسار تعديل الموظف.

        # ==================================================================
        # 2. تنفيذ التعديل داخل معاملة واحدة
        # ==================================================================

        def operation():

            # --------------------------------------------------------------
            # جلب الوردية بشرط المنشأة الحالية
            # --------------------------------------------------------------

            shift = self.ensure_exists(
                lambda sid: self.shift_repo.get_by_id_in_facility(
                    shift_id=sid,
                    facility_id=facility_id,
                ),
                shift_id,
                "الوردية",
            )

            # --------------------------------------------------------------
            # استخراج الحقول التي أرسلها العميل فقط
            # --------------------------------------------------------------

            update_dict = data.model_dump(
                exclude_unset=True
            )

            # --------------------------------------------------------------
            # مقارنة القيم المرسلة بالقيم الأصلية في قاعدة البيانات
            # --------------------------------------------------------------

            changed_fields = {
                field: new_value
                for field, new_value in update_dict.items()
                if getattr(shift, field) != new_value
            }

            # لا توجد تغييرات فعلية؛ نعيد السجل دون تحديث
            if not changed_fields:
                return shift

            # ==================================================================
            # 3. التحقق من صلاحيات الحقول المتغيرة
            # ==================================================================

            # منع متابعة التعديل إذا لم يرسل سياق الصلاحيات قائمة الحقول
            if "allowed_fields" not in update_access:
                raise ForbiddenException(
                    "لم يتم تحديد صلاحيات تعديل حقول الوردية."
                )

            # تحويل الحقول المسموحة إلى مجموعة
            raw_allowed_fields = update_access["allowed_fields"]

            allowed_fields = set(
                raw_allowed_fields or []
            )

            # تحديد الحقول التي تغيرت ولا يملك المستخدم صلاحية تعديلها
            forbidden_fields = (
                set(changed_fields.keys()) - allowed_fields
            )

            if forbidden_fields:
                raise ForbiddenException(
                    "غير مسموح لك بتعديل الحقول التالية: "
                    + ", ".join(sorted(forbidden_fields))
                )

            # ==================================================================
            # 4. التحقق من عدم تكرار اسم الوردية
            # ==================================================================

            if "ShiftName" in changed_fields:

                self.ensure_unique(
                    lambda name: self.shift_repo.get_by_name(
                        shift_name=name,
                        facility_id=shift.FacilityId,
                        exclude_shift_id=shift.ShiftId,
                    ),
                    changed_fields["ShiftName"],
                    "اسم الوردية داخل المنشأة",
                )

            # ==================================================================
            # 5. التحقق من صحة الأوقات وفترة السماح وإجمالي الساعات
            # ==================================================================

            # استخدام القيم الجديدة إذا أُرسلت، والقيم الأصلية خلاف ذلك
            new_start_time = changed_fields.get(
                "StartTime",
                shift.StartTime,
            )

            new_end_time = changed_fields.get(
                "EndTime",
                shift.EndTime,
            )

            new_grace_period = changed_fields.get(
                "GracePeriodMinutes",
                shift.GracePeriodMinutes,
            )

            new_total_hours = changed_fields.get(
                "TotalHours",
                shift.TotalHours,
            )

            # التحقق من القيم المرشحة بعد التعديل
            is_overnight = self._validate_shift_values(
                start_time=new_start_time,
                end_time=new_end_time,
                grace_period_minutes=new_grace_period,
                total_hours=new_total_hours,
            )

            # ==================================================================
            # 6. التحقق من حالة الوردية عند إرسالها
            # ==================================================================

            if "ShiftStatus" in changed_fields:

                normalized_status = str(
                    changed_fields["ShiftStatus"]
                ).strip().upper()

                if normalized_status not in self.VALID_SHIFT_STATUSES:
                    raise BusinessRuleException(
                        "حالة الوردية يجب أن تكون Active أو Inactive."
                    )

                # توحيد كتابة الحالة قبل الحفظ
                changed_fields["ShiftStatus"] = (
                    normalized_status.title()
                )

            # ==================================================================
            # 7. تجهيز مخطط جزئي بالحقول المتغيرة فقط
            # ==================================================================

            # تحويل TotalHours إلى Decimal عند تغييره
            if "TotalHours" in changed_fields:
                changed_fields["TotalHours"] = Decimal(
                    str(changed_fields["TotalHours"])
                )

            # إنشاء نسخة جزئية من مخطط التعديل تحتوي على الحقول المتغيرة فقط
            shift_patch = ShiftUpdateRequest.model_construct(
                _fields_set=set(changed_fields.keys()),
                **changed_fields,
            )

            # ==================================================================
            # 8. تطبيق التغييرات داخل الذاكرة دون Commit
            # ==================================================================

            self.apply_patch(
                db_obj=shift,
                schema_data=shift_patch,
                repo=self.shift_repo,
            )

            # ==================================================================
            # 9. تحديث IsOvernight عند تغيير أحد الوقتين
            # ==================================================================

            if (
                "StartTime" in changed_fields
                or "EndTime" in changed_fields
            ):
                # IsOvernight حقل مشتق من الوقتين؛ لا يستقبل من العميل
                # ولا يحتاج إلى صلاحية FIELD مستقلة.
                shift.IsOvernight = is_overnight

            return shift

        # ==================================================================
        # 10. تثبيت جميع التغييرات داخل معاملة واحدة
        # ==================================================================

        updated_shift = self.run_in_transaction(
            operation,
            "تعديل بيانات الوردية",
        )

        # تحديث بيانات الوردية بعد نجاح الحفظ
        self.db.refresh(updated_shift)

        # إرجاع بيانات الوردية المحدثة
        return ShiftResponse.model_validate(updated_shift)


















































class EmployeeShiftService(BaseService):
    """
    خدمة إنشاء وعرض وتعديل إسنادات المناوبات الأسبوعية للموظفين.

    تعتمد على UserFacilityId لتحديد عضوية الموظف داخل المنشأة،
    وتطبق عزل البيانات وقواعد العمل ومنع تداخل المناوبات.
    """

    # اختصارات أيام الأسبوع وأرقامها حسب datetime.weekday()
    WEEK_DAYS = {
        "Mon": 0,
        "Tue": 1,
        "Wed": 2,
        "Thu": 3,
        "Fri": 4,
        "Sat": 5,
        "Sun": 6,
    }

    def __init__(self, db: Session):
        # تهيئة الخدمة الأساسية
        super().__init__(db)

        # تهيئة المستودعات المطلوبة
        self.shift_repo = ShiftRepository(db)
        self.employee_shift_repo = EmployeeShiftRepository(db)

    # =========================================================================
    # 1. التحقق من نطاق المنشأة
    # =========================================================================

    def _ensure_facility_scope(
        self,
        current_facility_id: int,
        target_facility_id: int,
        data_scope: Optional[str],
    ) -> None:
        """
        التحقق من أن المنشأة المستهدفة تقع ضمن نطاق الصلاحية.
        """

        # دعم النطاق إذا وصل على هيئة Enum
        if hasattr(data_scope, "value"):
            data_scope = data_scope.value

        # توحيد قيمة النطاق
        normalized_scope = (
            str(data_scope).strip().upper()
            if data_scope is not None
            else "ASSIGNED"
        )

        # رفض النطاقات غير المعروفة
        self.ensure_condition(
            normalized_scope in {"ALL", "ASSIGNED"},
            "نطاق البيانات المسموح به غير صحيح.",
        )

        # نطاق ALL يسمح بالوصول إلى المنشآت المتعددة،
        # بشرط أن يكون قد صدر من PermissionService بصورة صحيحة
        if normalized_scope == "ALL":
            return

        # نطاق ASSIGNED يسمح بالوصول إلى المنشأة الحالية فقط
        self.ensure_condition(
            target_facility_id == current_facility_id,
            "غير مصرح لك بالوصول إلى بيانات هذه المنشأة.",
        )

    # =========================================================================
    # 2. جلب عضوية الموظف والتحقق منها
    # =========================================================================

    def _get_membership_context(
        self,
        user_facility_id: int,
        require_active: bool = True,
    ):
        """
        جلب عضوية الموظف وحساب المستخدم والملف الوظيفي المرتبط به.
        """

        # البحث عن عضوية الموظف باستخدام المفتاح الأساسي
        membership = self.ensure_exists(
            lambda identifier: self.db.get(UserFacility, identifier),
            user_facility_id,
            "عضوية الموظف",
        )

        # عند إنشاء إسناد جديد يجب أن تكون العضوية نشطة
        if require_active:
            self.ensure_condition(
                membership.is_active,
                "لا يمكن إسناد مناوبة إلى عضوية موظف غير نشطة.",
            )

        # جلب حساب المستخدم المرتبط بالعضوية
        user = membership.user

        self.ensure_condition(
            user is not None,
            "لا يوجد حساب مستخدم مرتبط بعضوية الموظف.",
        )

        # جلب الملف الوظيفي المرتبط بحساب المستخدم
        employee = user.employee

        self.ensure_condition(
            employee is not None,
            "لا يوجد ملف وظيفي مرتبط بحساب المستخدم.",
        )

        return membership, user, employee

    # =========================================================================
    # 3. جلب الوردية والتحقق من تبعيتها للمنشأة
    # =========================================================================

    def _get_shift(
        self,
        shift_id: int,
        facility_id: int,
    ):
        """
        جلب الوردية والتحقق من أنها تابعة للمنشأة المحددة.
        """

        shift = self.ensure_exists(
            self.shift_repo.get_by_id,
            shift_id,
            "الوردية",
        )

        # منع استخدام وردية تابعة لمنشأة أخرى
        self.ensure_condition(
            shift.FacilityId == facility_id,
            "الوردية المحددة لا تتبع منشأة الموظف.",
        )

        return shift

    # =========================================================================
    # 4. التحقق من أيام العمل
    # =========================================================================

    def _normalize_work_days(
        self,
        work_days: List[str],
    ) -> List[str]:
        """
        توحيد اختصارات أيام الأسبوع والتحقق من صحتها وعدم تكرارها.
        """

        self.ensure_condition(
            bool(work_days),
            "يجب تحديد يوم عمل واحد على الأقل.",
        )

        normalized_days = []

        for day in work_days:

            # إزالة الفراغات وتوحيد حالة الأحرف
            normalized_day = str(day).strip().title()

            # التأكد من أن اليوم من الأيام المعتمدة
            self.ensure_condition(
                normalized_day in self.WEEK_DAYS,
                f"يوم العمل غير صحيح: {day}",
            )

            # منع تكرار اليوم
            self.ensure_condition(
                normalized_day not in normalized_days,
                f"يوم العمل {normalized_day} مكرر.",
            )

            normalized_days.append(normalized_day)

        return normalized_days

    def _parse_work_days(
        self,
        stored_days: Optional[str],
    ) -> List[str]:
        """
        تحويل أيام العمل المخزنة كنص إلى قائمة.
        """

        if not stored_days:
            return []

        return self._normalize_work_days(
            [
                day.strip()
                for day in stored_days.split(",")
                if day.strip()
            ]
        )

    # =========================================================================
    # 5. التحقق من فترة السريان
    # =========================================================================

    def _validate_effective_period(
        self,
        effective_from: date,
        effective_to: Optional[date],
    ) -> None:
        """
        التحقق من صحة فترة سريان الإسناد.
        """

        self.ensure_condition(
            effective_to is None or effective_to >= effective_from,
            "تاريخ انتهاء الإسناد لا يمكن أن يسبق تاريخ بدايته.",
        )

    # =========================================================================
    # 6. إنشاء الفترات الزمنية الفعلية للوردية
    # =========================================================================

    def _build_shift_intervals(
        self,
        shift,
        work_days: List[str],
        effective_from: date,
        effective_to: Optional[date],
        first_date: date,
        last_date: date,
    ):
        """
        إنشاء الفترات الزمنية للوردية خلال نطاق التواريخ المحدد.

        تتم معالجة الورديات التي تمتد إلى اليوم التالي.
        """

        selected_days = {
            self.WEEK_DAYS[day]
            for day in work_days
        }

        intervals = []
        current_date = first_date

        while current_date <= last_date:

            # التحقق من أن تاريخ بداية الوردية ضمن فترة السريان
            is_within_period = (
                current_date >= effective_from
                and (
                    effective_to is None
                    or current_date <= effective_to
                )
            )

            # التحقق من يوم العمل
            if (
                is_within_period
                and current_date.weekday() in selected_days
            ):

                # وقت بداية الوردية
                start_at = datetime.combine(
                    current_date,
                    shift.StartTime,
                )

                # وقت نهاية الوردية
                end_at = datetime.combine(
                    current_date,
                    shift.EndTime,
                )

                # معالجة الوردية التي تمتد إلى اليوم التالي
                if (
                    shift.IsOvernight
                    or shift.EndTime <= shift.StartTime
                ):
                    end_at += timedelta(days=1)

                intervals.append((start_at, end_at))

            current_date += timedelta(days=1)

        return intervals

    # =========================================================================
    # 7. تحديد نطاق التواريخ اللازم لفحص التداخل
    # =========================================================================

    def _get_overlap_date_range(
        self,
        existing_assignment,
        effective_from: date,
        effective_to: Optional[date],
    ):
        """
        تحديد نطاق التواريخ الذي يمكن أن يحدث فيه تداخل فعلي.

        تتم مراعاة الورديات التي تعبر منتصف الليل.
        """

        existing_start = existing_assignment.EffectiveFrom
        existing_end = (
            existing_assignment.EffectiveTo
            or date.max
        )

        new_end = effective_to or date.max

        # بداية ونهاية فترة التقاطع
        common_start = max(
            existing_start,
            effective_from,
        )

        common_end = min(
            existing_end,
            new_end,
        )

        # إذا كانت فترات السريان متقاطعة
        if common_start <= common_end:

            # نبدأ من اليوم السابق لمراعاة الوردية الليلية
            first_date = common_start - timedelta(days=1)

            # سبعة أيام تكفي لتغطية دورة أسبوعية كاملة،
            # مع إضافة اليوم التالي لمراعاة الوردية الليلية
            last_date = min(
                common_end + timedelta(days=1),
                common_start + timedelta(days=7),
            )

            return first_date, last_date

        # تحديد أي الإسنادين ينتهي أولاً
        if existing_end < effective_from:
            earlier_end = existing_end
            later_start = effective_from
        else:
            earlier_end = new_end
            later_start = existing_start

        # لا يمكن حدوث تداخل زمني إذا كان الفاصل أكثر من يوم
        if (later_start - earlier_end).days > 1:
            return None

        # فحص اليوم السابق لنهاية الإسناد الأول وحتى بداية الثاني
        return (
            earlier_end - timedelta(days=1),
            later_start,
        )

    # =========================================================================
    # 8. فحص التداخل الفعلي بين إسنادين
    # =========================================================================

    def _has_time_overlap(
        self,
        existing_assignment,
        existing_shift,
        existing_days: List[str],
        new_shift,
        new_days: List[str],
        new_effective_from: date,
        new_effective_to: Optional[date],
    ) -> bool:
        """
        فحص التداخل الفعلي بين إسنادين.

        يعتمد الفحص على:
        - أيام العمل المشتركة.
        - فترة السريان.
        - أوقات بداية ونهاية الورديات.
        - الورديات الليلية.
        """

        date_range = self._get_overlap_date_range(
            existing_assignment=existing_assignment,
            effective_from=new_effective_from,
            effective_to=new_effective_to,
        )

        # لا توجد إمكانية للتداخل
        if date_range is None:
            return False

        first_date, last_date = date_range

        # إنشاء الفترات الزمنية للإسناد السابق
        existing_intervals = self._build_shift_intervals(
            shift=existing_shift,
            work_days=existing_days,
            effective_from=existing_assignment.EffectiveFrom,
            effective_to=existing_assignment.EffectiveTo,
            first_date=first_date,
            last_date=last_date,
        )

        # إنشاء الفترات الزمنية للإسناد الجديد
        new_intervals = self._build_shift_intervals(
            shift=new_shift,
            work_days=new_days,
            effective_from=new_effective_from,
            effective_to=new_effective_to,
            first_date=first_date,
            last_date=last_date,
        )

        # مقارنة الفترات الزمنية
        for existing_start, existing_end in existing_intervals:

            for new_start, new_end in new_intervals:

                # تداخل فعلي إذا تقاطعت الفترتان
                if (
                    existing_start < new_end
                    and new_start < existing_end
                ):
                    return True

        return False

    # =========================================================================
    # 9. منع تداخل المناوبات للعضوية نفسها
    # =========================================================================

    def _ensure_no_overlap(
        self,
        user_facility_id: int,
        new_shift,
        new_days: List[str],
        effective_from: date,
        effective_to: Optional[date],
        exclude_employee_shift_id: Optional[int] = None,
    ) -> None:
        """
        منع تداخل المناوبات التابعة لعضوية الموظف نفسها فقط.

        الإسنادات الملغاة لا تمنع إنشاء إسناد جديد.
        """

        # جلب إسنادات العضوية نفسها
        existing_assignments = (
            self.employee_shift_repo.get_assignments_by_user_facility(
                user_facility_id=user_facility_id,
                exclude_employee_shift_id=exclude_employee_shift_id,
            )
        )

        for existing in existing_assignments:

            # تجاهل الإسنادات الملغاة
            if existing.Status != "Active":
                continue

            # جلب الوردية المرتبطة بالإسناد السابق
            existing_shift = existing.shift

            if existing_shift is None:
                existing_shift = self.ensure_exists(
                    self.shift_repo.get_by_id,
                    existing.ShiftId,
                    "الوردية المرتبطة بالإسناد السابق",
                )

            # تحويل الأيام المخزنة إلى قائمة
            existing_days = self._parse_work_days(
                existing.WorkDays
            )

            # فحص التداخل الفعلي
            has_overlap = self._has_time_overlap(
                existing_assignment=existing,
                existing_shift=existing_shift,
                existing_days=existing_days,
                new_shift=new_shift,
                new_days=new_days,
                new_effective_from=effective_from,
                new_effective_to=effective_to,
            )

            self.ensure_condition(
                not has_overlap,
                (
                    "لا يمكن إسناد هذه الوردية؛ "
                    "توجد مناوبة أخرى متداخلة للموظف "
                    "في الأيام أو الأوقات أو فترة السريان."
                ),
            )

    # =========================================================================
    # 10. تجهيز استجابة إسناد المناوبة
    # =========================================================================

    def _build_assignment_response(
        self,
        assignment,
        user,
        employee,
        shift,
        employee_name: Optional[str] = None,
        specialization: Optional[str] = None,
    ) -> EmployeeShiftResponse:
        """
        تجهيز بيانات الاستجابة الموحدة للإنشاء والعرض والتعديل.
        """

        return EmployeeShiftResponse(
            EmployeeShiftId=assignment.EmployeeShiftId,

             # رقم عضوية الموظف في المنشأة
            UserFacilityId=assignment.UserFacilityId,

            # رقم الموظف للعرض فقط، وليس مرجع الإسناد في قاعدة البيانات
            EmployeeId=employee.EmployeeId,

            EmployeeName=(
                employee_name
                if employee_name is not None
                else user.UserFullName
            ),

            Specialization=(
                specialization
                if specialization is not None
                else employee.Specialization
            ),

            # بيانات الوردية
            ShiftId=assignment.ShiftId,
            ShiftName=shift.ShiftName if shift else None,
            ShiftType=shift.ShiftType if shift else None,
            StartTime=shift.StartTime if shift else None,
            EndTime=shift.EndTime if shift else None,

            # بيانات الإسناد
            WorkDays=self._parse_work_days(
                assignment.WorkDays
            ),

            EffectiveFrom=assignment.EffectiveFrom,
            EffectiveTo=assignment.EffectiveTo,
            Status=assignment.Status,
            Notes=assignment.Notes,
            CreatedAt=assignment.CreatedAt,
        )

    # =========================================================================
    # 11. إنشاء إسناد مناوبة جديد
    # =========================================================================

    def assign_employee_shift(
        self,
        data: EmployeeShiftCreate,
        current_facility_id: int,
        data_scope: Optional[str],
    ) -> EmployeeShiftResponse:
        """
        إنشاء إسناد مناوبة لعضوية موظف داخل نطاق المنشأة المسموح.
        """

        def operation():

            # 1. جلب عضوية الموظف والتحقق من نشاطها
            membership, user, employee = self._get_membership_context(
                user_facility_id=data.UserFacilityId,
                require_active=True,
            )

            # 2. التحقق من نطاق المنشأة
            self._ensure_facility_scope(
                current_facility_id=current_facility_id,
                target_facility_id=membership.facility_id,
                data_scope=data_scope,
            )

            # 3. جلب الوردية والتحقق من تبعيتها للمنشأة
            shift = self._get_shift(
                shift_id=data.ShiftId,
                facility_id=membership.facility_id,
            )

            # لا يسمح بإسناد وردية غير نشطة
            self.ensure_condition(
                shift.ShiftStatus == "Active",
                "لا يمكن إسناد وردية غير نشطة.",
            )

            # 4. التحقق من أيام العمل
            work_days = self._normalize_work_days(
                data.WorkDays
            )

            # 5. التحقق من فترة السريان
            self._validate_effective_period(
                effective_from=data.EffectiveFrom,
                effective_to=data.EffectiveTo,
            )

            # 6. منع تداخل المناوبات
            self._ensure_no_overlap(
                user_facility_id=membership.user_facility_id,
                new_shift=shift,
                new_days=work_days,
                effective_from=data.EffectiveFrom,
                effective_to=data.EffectiveTo,
            )

            # 7. تجهيز بيانات الحفظ
            assignment_data = {
                "UserFacilityId": membership.user_facility_id,
                "ShiftId": data.ShiftId,
                "WorkDays": ",".join(work_days),
                "EffectiveFrom": data.EffectiveFrom,
                "EffectiveTo": data.EffectiveTo,
                "Status": "Active",
                "Notes": data.Notes,
            }

            # 8. إنشاء السجل دون Commit منفصل
            new_assignment = (
                self.employee_shift_repo.create_without_commit(
                    assignment_data
                )
            )

            return new_assignment, user, employee, shift

        # تنفيذ العملية وحفظها ضمن معاملة واحدة
        assignment, user, employee, shift = self.run_in_transaction(
            operation=operation,
            operation_name="إسناد مناوبة للموظف",
        )

        # تحديث السجل بعد الحفظ
        self.db.refresh(assignment)

        # تجهيز الاستجابة
        return self._build_assignment_response(
            assignment=assignment,
            user=user,
            employee=employee,
            shift=shift,
        )

    # =========================================================================
    # 12. عرض إسنادات المناوبات
    # =========================================================================

    def get_facility_assignments(
        self,
        facility_id: int,
        current_facility_id: int,
        data_scope: Optional[str],
    ) -> List[EmployeeShiftResponse]:
        """
        جلب إسنادات المناوبات التابعة لمنشأة محددة.

        تشمل حالات الإسناد المختلفة وفق نتائج المستودع.
        """

        # التحقق من نطاق الوصول إلى المنشأة
        self._ensure_facility_scope(
            current_facility_id=current_facility_id,
            target_facility_id=facility_id,
            data_scope=data_scope,
        )

        # جلب الإسنادات مع بيانات الموظفين
        rows = self.employee_shift_repo.get_assignments_by_facility(
            facility_id
        )

        result: List[EmployeeShiftResponse] = []

        for assignment, full_name, specialization in rows:

            # جلب العضوية وحساب المستخدم والملف الوظيفي
            membership = assignment.user_facility

            user = membership.user if membership else None
            employee = user.employee if user else None

            # تجهيز الاستجابة
            result.append(
                self._build_assignment_response(
                    assignment=assignment,
                    user=user,
                    employee=employee,
                    shift=assignment.shift,
                    employee_name=full_name,
                    specialization=specialization,
                )
            )

        return result

    # =========================================================================
    # 13. تعديل إسناد مناوبة
    # =========================================================================

    def update_employee_shift(
        self,
        employee_shift_id: int,
        data: EmployeeShiftUpdate,
        update_access: dict,
    ) -> EmployeeShiftResponse:
        """
        تعديل إسناد المناوبة مع تطبيق نطاق البيانات
        والحقول المسموح بتعديلها.
        """

        def operation():

            # 1. جلب الإسناد والتحقق من وجوده
            assignment = self.ensure_exists(
                self.employee_shift_repo.get_by_id,
                employee_shift_id,
                "إسناد المناوبة",
            )

            # 2. جلب عضوية الموظف المرتبطة بالإسناد
            membership, user, employee = self._get_membership_context(
                user_facility_id=assignment.UserFacilityId,
                require_active=False,
            )

            # 3. التحقق من سياق صلاحيات التعديل
            if not isinstance(update_access, dict):
                raise ForbiddenException(
                    "لم يتم توفير سياق صلاحيات التعديل."
                )

            current_facility_id = update_access.get(
                "facility_id"
            )

            data_scope = update_access.get(
                "data_scope"
            )

            if current_facility_id is None:
                raise ForbiddenException(
                    "لم يتم تحديد المنشأة الحالية ضمن سياق الصلاحيات."
                )

            # التحقق من نطاق المنشأة
            self._ensure_facility_scope(
                current_facility_id=current_facility_id,
                target_facility_id=membership.facility_id,
                data_scope=data_scope,
            )

            # 4. استخراج الحقول المرسلة فعلياً
            update_dict = data.model_dump(
                exclude_unset=True
            )

            # تهيئة القيم قبل المقارنة
            normalized_values = {}
            database_values = {}

            for field_name, new_value in update_dict.items():

                if field_name == "WorkDays":

                    # التحقق من الأيام وتوحيدها
                    normalized_days = self._normalize_work_days(
                        new_value
                    )

                    normalized_values[field_name] = normalized_days

                    # تحويل الأيام إلى النص المخزن في قاعدة البيانات
                    database_values[field_name] = ",".join(
                        normalized_days
                    )

                else:
                    normalized_values[field_name] = new_value
                    database_values[field_name] = new_value

            # 5. تحديد الحقول التي تغيرت قيمتها فعلياً
            changed_fields = {
                field_name: normalized_values[field_name]
                for field_name in normalized_values
                if getattr(assignment, field_name)
                != database_values[field_name]
            }

            # إذا لم يحدث أي تغيير نعيد السجل كما هو
            if not changed_fields:
                return assignment, user, employee, assignment.shift

            # 6. التحقق من قائمة الحقول المسموح بتعديلها
            if "allowed_fields" not in update_access:
                raise ForbiddenException(
                    "لم يتم تحديد صلاحيات تعديل حقول المناوبة."
                )

            raw_allowed_fields = update_access["allowed_fields"]

            # الإغلاق الافتراضي: عدم وجود قائمة صريحة يعني عدم السماح
            allowed_fields = (
                set(raw_allowed_fields)
                if raw_allowed_fields is not None
                else set()
            )

            # تحديد الحقول غير المسموح بتعديلها
            forbidden_fields = (
                set(changed_fields.keys()) - allowed_fields
            )

            if forbidden_fields:
                raise ForbiddenException(
                    "غير مسموح لك بتعديل الحقول التالية: "
                    + ", ".join(sorted(forbidden_fields))
                )

            # 7. تحديد القيم النهائية بعد التعديل
            new_shift_id = changed_fields.get(
                "ShiftId",
                assignment.ShiftId,
            )

            new_work_days = changed_fields.get(
                "WorkDays",
                self._parse_work_days(assignment.WorkDays),
            )

            new_effective_from = changed_fields.get(
                "EffectiveFrom",
                assignment.EffectiveFrom,
            )

            new_effective_to = (
                changed_fields["EffectiveTo"]
                if "EffectiveTo" in changed_fields
                else assignment.EffectiveTo
            )

            new_status = changed_fields.get(
                "Status",
                assignment.Status,
            )

            # 8. التحقق من الحالة وفترة السريان
            self.ensure_condition(
                new_status in {"Active", "Cancelled"},
                "حالة الإسناد غير صحيحة.",
            )

            self._validate_effective_period(
                effective_from=new_effective_from,
                effective_to=new_effective_to,
            )

            # 9. التحقق من الوردية الجديدة
            shift = self._get_shift(
                shift_id=new_shift_id,
                facility_id=membership.facility_id,
            )

            # تجهيز مخطط التحديث بالحقول المتغيرة فقط
            patch_schema = EmployeeShiftUpdate.model_validate(
                changed_fields
            )

            # تحديد حقول الجدولة
            schedule_fields = {
                "ShiftId",
                "WorkDays",
                "EffectiveFrom",
                "EffectiveTo",
            }

            schedule_changed = bool(
                schedule_fields.intersection(
                    changed_fields.keys()
                )
            )

            def validate_update(db_obj, schema_data):
                """
                التحقق من قواعد العمل قبل تطبيق التعديل.
                """

                # لا نسمح بتفعيل الإسناد إذا كانت العضوية غير نشطة
                if new_status == "Active":

                    if (
                        schedule_changed
                        or db_obj.Status != "Active"
                    ):

                        self.ensure_condition(
                            membership.is_active,
                            "لا يمكن تفعيل مناوبة لعضوية موظف غير نشطة.",
                        )

                        # لا يمكن تفعيل إسناد لوردية غير نشطة
                        self.ensure_condition(
                            shift.ShiftStatus == "Active",
                            "لا يمكن تفعيل إسناد مرتبط بورديّة غير نشطة.",
                        )

                        # منع التداخل مع الإسنادات الأخرى
                        self._ensure_no_overlap(
                            user_facility_id=membership.user_facility_id,
                            new_shift=shift,
                            new_days=new_work_days,
                            effective_from=new_effective_from,
                            effective_to=new_effective_to,
                            exclude_employee_shift_id=employee_shift_id,
                        )

            # 10. تطبيق التحديث باستخدام BaseService
            self.apply_patch(
                db_obj=assignment,
                schema_data=patch_schema,
                repo=self.employee_shift_repo,
                validate=validate_update,
            )

            # إعادة تخزين الأيام كنص بعد تطبيق التحديث
            if "WorkDays" in changed_fields:
                assignment.WorkDays = ",".join(new_work_days)

            return assignment, user, employee, shift

        # تنفيذ التعديل وحفظه داخل معاملة واحدة
        assignment, user, employee, shift = self.run_in_transaction(
            operation=operation,
            operation_name="تعديل إسناد مناوبة الموظف",
        )

        # تحديث السجل بعد الحفظ
        self.db.refresh(assignment)

        # تجهيز الاستجابة
        return self._build_assignment_response(
            assignment=assignment,
            user=user,
            employee=employee,
            shift=shift,
        )
