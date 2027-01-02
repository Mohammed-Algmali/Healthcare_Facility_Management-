"""تهيئة المنصة وأدوارها وصلاحيات المنشآت والموارد البشرية لأول تشغيل.

التشغيل من مجلد ClinicBackend:
    python -m app.seed

ملاحظات:
- جميع عمليات الإنشاء والإسناد تتم داخل معاملة واحدة.
- الملف قابل لإعادة التشغيل دون تكرار السجلات.
- لا يتم تغيير كلمة مرور المستخدم إذا كان موجوداً مسبقاً.
- تُسند صلاحيات Admin بنطاق ALL، وصلاحيات FacilityManager بنطاق ASSIGNED عبر tbRolePermissions.
"""
from __future__ import annotations

from typing import Any

from sqlalchemy import MetaData, Table, inspect, select, insert, update

from app.core.database import SessionLocal
from app.modules.auth.utils import get_password_hash


# -----------------------------------------------------------------------------
# بيانات منشأة المنصة وحساب المدير والدور
# -----------------------------------------------------------------------------
PLATFORM_FACILITY = {
    "FacilityName": "منصة إدارة المنشآت الطبية",
    "FacilityType": "Platform",
    "FacilityStatus": "Active",
    "FacilityCode": "PLATFORM",
    "FacilityCountry": "اليمن",
    "FacilityCity": "صنعاء",
    "FacilityAddress": "الإدارة العامة للمنصة",
}

ADMIN_USER = {
    "UserFullName": "محمد امين محمد غالب",
    "Username": "admin",
    "gender": "Male",
    "UserAddress": "الإدارة العامة للمنصة",
    "UserStatus": "Active",
}

INITIAL_ADMIN_PASSWORD = "admin@123"

ADMIN_ROLE = {
    "RoleName": "admin",
    "RoleDescription": "مدير المنصة بصلاحيات إدارة النظام والمنشآت والوحدات التابعة له",
    "RoleStatus": "Active",
    "RoleLevel": 1,
}


# دور مدير المنشأة التابع للمنصة
FACILITY_MANAGER_ROLE = {
    "RoleName": "FacilityManager",
    "RoleDescription": "مدير المنشأة الطبية، يدير المنشأة المرتبط بها",
    "RoleStatus": "Active",
    "RoleLevel": 2,
}


# -----------------------------------------------------------------------------
# كتالوج الصلاحيات
# PAGE: دخول الوحدة
# ACTION: تنفيذ عملية داخل الوحدة
# FIELD: التحكم في حقل محدد داخل عملية التعديل
# -----------------------------------------------------------------------------
PERMISSION_DEFINITIONS: list[dict[str, Any]] = [
    # الصفحة الرئيسية لوحدة المنشآت
    {"code": "facilities.page", "name": "واجهة إدارة المنشآت", "module": "facilities", "type": "PAGE"},

    # العمليات الموجودة فعلياً في facilities/router.py
    {"code": "facilities.view_list", "name": "عرض قائمة المنشآت", "module": "facilities", "type": "ACTION", "parent": "facilities.page"},
    {"code": "facilities.view_details", "name": "عرض تفاصيل المنشأة", "module": "facilities", "type": "ACTION", "parent": "facilities.page"},
    {"code": "facilities.search", "name": "البحث في المنشآت", "module": "facilities", "type": "ACTION", "parent": "facilities.page"},
    {"code": "facilities.create", "name": "تسجيل منشأة جديدة مع مديرها", "module": "facilities", "type": "ACTION", "parent": "facilities.page"},
    {"code": "facilities.update", "name": "تعديل بيانات المنشأة", "module": "facilities", "type": "ACTION", "parent": "facilities.page"},

    # صلاحيات الحقول الموجودة في FacilityUpdateRequest فعلياً
    {"code": "facilities.update.name", "name": "تعديل اسم المنشأة", "module": "facilities", "type": "FIELD", "parent": "facilities.update", "field": "FacilityName"},
    {"code": "facilities.update.type", "name": "تعديل نوع المنشأة", "module": "facilities", "type": "FIELD", "parent": "facilities.update", "field": "FacilityType"},
    {"code": "facilities.update.phone", "name": "تعديل هاتف المنشأة", "module": "facilities", "type": "FIELD", "parent": "facilities.update", "field": "FacilityPhone"},
    {"code": "facilities.update.email", "name": "تعديل بريد المنشأة الإلكتروني", "module": "facilities", "type": "FIELD", "parent": "facilities.update", "field": "FacilityEmail"},
    {"code": "facilities.update.country", "name": "تعديل دولة المنشأة", "module": "facilities", "type": "FIELD", "parent": "facilities.update", "field": "FacilityCountry"},
    {"code": "facilities.update.city", "name": "تعديل مدينة المنشأة", "module": "facilities", "type": "FIELD", "parent": "facilities.update", "field": "FacilityCity"},
    {"code": "facilities.update.address", "name": "تعديل عنوان المنشأة", "module": "facilities", "type": "FIELD", "parent": "facilities.update", "field": "FacilityAddress"},
    {"code": "facilities.update.license_number", "name": "تعديل رقم ترخيص المنشأة", "module": "facilities", "type": "FIELD", "parent": "facilities.update", "field": "FacilityLicenseNumber"},
    {"code": "facilities.update.code", "name": "تعديل رمز المنشأة", "module": "facilities", "type": "FIELD", "parent": "facilities.update", "field": "FacilityCode"},
    {"code": "facilities.update.website", "name": "تعديل الموقع الإلكتروني للمنشأة", "module": "facilities", "type": "FIELD", "parent": "facilities.update", "field": "FacilityWebSite"},
    {"code": "facilities.update.license_issue_date", "name": "تعديل تاريخ إصدار الترخيص", "module": "facilities", "type": "FIELD", "parent": "facilities.update", "field": "LicenseIssueDate"},
    {"code": "facilities.update.license_expiry_date", "name": "تعديل تاريخ انتهاء الترخيص", "module": "facilities", "type": "FIELD", "parent": "facilities.update", "field": "LicenseExpiryDate"},
    {"code": "facilities.update.status", "name": "تعديل حالة المنشأة", "module": "facilities", "type": "FIELD", "parent": "facilities.update", "field": "FacilityStatus"},

    # =====================================================================
    # وحدة الموارد البشرية: إدارة الموظفين والأطباء
    # المسارات الفعلية: POST /employees, GET /employees,
    # GET /employees/{employee_id}, PUT /employees/{employee_id}
    # =====================================================================
    {"code": "employees.page", "name": "واجهة إدارة الموظفين", "module": "human_resources", "type": "PAGE"},
    {"code": "employees.view_list", "name": "عرض قائمة الموظفين", "module": "human_resources", "type": "ACTION", "parent": "employees.page"},
    {"code": "employees.view_details", "name": "عرض تفاصيل الموظف", "module": "human_resources", "type": "ACTION", "parent": "employees.page"},
    {"code": "employees.create", "name": "إضافة موظف أو طبيب", "module": "human_resources", "type": "ACTION", "parent": "employees.page"},
    {"code": "employees.update", "name": "تعديل بيانات الموظف وحسابه", "module": "human_resources", "type": "ACTION", "parent": "employees.page"},

    # حقول تعديل حساب المستخدم المرتبط بالموظف (EmployeeUserUpdate)
    {"code": "employees.update.user_full_name", "name": "تعديل اسم الموظف", "module": "human_resources", "type": "FIELD", "parent": "employees.update", "field": "UserFullName"},
    {"code": "employees.update.username", "name": "تعديل اسم الدخول", "module": "human_resources", "type": "FIELD", "parent": "employees.update", "field": "Username"},
    {"code": "employees.update.email", "name": "تعديل البريد الإلكتروني للموظف", "module": "human_resources", "type": "FIELD", "parent": "employees.update", "field": "UserEmail"},
    {"code": "employees.update.phone", "name": "تعديل هاتف الموظف", "module": "human_resources", "type": "FIELD", "parent": "employees.update", "field": "UserPhone"},
    {"code": "employees.update.gender", "name": "تعديل جنس الموظف", "module": "human_resources", "type": "FIELD", "parent": "employees.update", "field": "gender"},
    {"code": "employees.update.birth_date", "name": "تعديل تاريخ ميلاد الموظف", "module": "human_resources", "type": "FIELD", "parent": "employees.update", "field": "birth_date"},
    {"code": "employees.update.address", "name": "تعديل عنوان الموظف", "module": "human_resources", "type": "FIELD", "parent": "employees.update", "field": "UserAddress"},
    {"code": "employees.update.user_status", "name": "تعديل حالة حساب الموظف", "module": "human_resources", "type": "FIELD", "parent": "employees.update", "field": "UserStatus"},
    {"code": "employees.update.role_id", "name": "تغيير الدور الوظيفي للموظف", "module": "human_resources", "type": "FIELD", "parent": "employees.update", "field": "RoleId"},

    # حقول تعديل البيانات المهنية للموظف (EmployeeDetailsUpdate)
    {"code": "employees.update.medical_license", "name": "تعديل رقم الترخيص المهني", "module": "human_resources", "type": "FIELD", "parent": "employees.update", "field": "MedicalLicenseNumber"},
    {"code": "employees.update.specialization", "name": "تعديل التخصص", "module": "human_resources", "type": "FIELD", "parent": "employees.update", "field": "Specialization"},
    {"code": "employees.update.qualification", "name": "تعديل المؤهل العلمي", "module": "human_resources", "type": "FIELD", "parent": "employees.update", "field": "Qualification"},
    {"code": "employees.update.emergency_phone", "name": "تعديل هاتف الطوارئ", "module": "human_resources", "type": "FIELD", "parent": "employees.update", "field": "EmergencyContactPhone"},
    {"code": "employees.update.notes", "name": "تعديل ملاحظات الموظف", "module": "human_resources", "type": "FIELD", "parent": "employees.update", "field": "Notes"},
    {"code": "employees.update.employee_status", "name": "تعديل الحالة الوظيفية", "module": "human_resources", "type": "FIELD", "parent": "employees.update", "field": "EmployeeStatus"},

    # =====================================================================
    # وحدة الموارد البشرية: إدارة الورديات (Shifts)
    # المسارات الفعلية: POST /shifts, GET /shifts,
    # GET /shifts/{shift_id}, PUT /shifts/{shift_id}
    # =====================================================================
    {"code": "shifts.page", "name": "واجهة إدارة الورديات", "module": "human_resources", "type": "PAGE"},
    {"code": "shifts.view_list", "name": "عرض قائمة الورديات", "module": "human_resources", "type": "ACTION", "parent": "shifts.page"},
    {"code": "shifts.view_details", "name": "عرض تفاصيل الوردية", "module": "human_resources", "type": "ACTION", "parent": "shifts.page"},
    {"code": "shifts.create", "name": "إنشاء وردية جديدة", "module": "human_resources", "type": "ACTION", "parent": "shifts.page"},
    {"code": "shifts.update", "name": "تعديل بيانات الوردية", "module": "human_resources", "type": "ACTION", "parent": "shifts.page"},

    # حقول تعديل الوردية (ShiftUpdateRequest)
    {"code": "shifts.update.name", "name": "تعديل اسم الوردية", "module": "human_resources", "type": "FIELD", "parent": "shifts.update", "field": "ShiftName"},
    {"code": "shifts.update.start_time", "name": "تعديل وقت بداية الوردية", "module": "human_resources", "type": "FIELD", "parent": "shifts.update", "field": "StartTime"},
    {"code": "shifts.update.end_time", "name": "تعديل وقت نهاية الوردية", "module": "human_resources", "type": "FIELD", "parent": "shifts.update", "field": "EndTime"},
    {"code": "shifts.update.grace_period", "name": "تعديل فترة السماح", "module": "human_resources", "type": "FIELD", "parent": "shifts.update", "field": "GracePeriodMinutes"},
    {"code": "shifts.update.total_hours", "name": "تعديل إجمالي ساعات الوردية", "module": "human_resources", "type": "FIELD", "parent": "shifts.update", "field": "TotalHours"},
    {"code": "shifts.update.type", "name": "تعديل نوع الوردية", "module": "human_resources", "type": "FIELD", "parent": "shifts.update", "field": "ShiftType"},
    {"code": "shifts.update.status", "name": "تعديل حالة الوردية", "module": "human_resources", "type": "FIELD", "parent": "shifts.update", "field": "ShiftStatus"},

    # =====================================================================
    # وحدة الموارد البشرية: إسناد مناوبات الموظفين (Employee Shifts)
    # المسارات الفعلية: POST /employee-shifts/assign,
    # GET /employee-shifts/assignments, PUT /employee-shifts/{employee_shift_id}
    # =====================================================================
    {"code": "employee_shifts.page", "name": "واجهة جدولة مناوبات الموظفين", "module": "human_resources", "type": "PAGE"},
    {"code": "employee_shifts.assign", "name": "إسناد وردية إلى موظف", "module": "human_resources", "type": "ACTION", "parent": "employee_shifts.page"},
    {"code": "employee_shifts.view_assignments", "name": "عرض مناوبات الموظفين المسندة", "module": "human_resources", "type": "ACTION", "parent": "employee_shifts.page"},
    {"code": "employee_shifts.update", "name": "تعديل مناوبة موظف مسندة", "module": "human_resources", "type": "ACTION", "parent": "employee_shifts.page"},

    # حقول تعديل إسناد المناوبة (EmployeeShiftUpdate)
    {"code": "employee_shifts.update.shift_id", "name": "تغيير الوردية المسندة", "module": "human_resources", "type": "FIELD", "parent": "employee_shifts.update", "field": "ShiftId"},
    {"code": "employee_shifts.update.work_days", "name": "تعديل أيام عمل الموظف", "module": "human_resources", "type": "FIELD", "parent": "employee_shifts.update", "field": "WorkDays"},
    {"code": "employee_shifts.update.effective_from", "name": "تعديل تاريخ بداية المناوبة", "module": "human_resources", "type": "FIELD", "parent": "employee_shifts.update", "field": "EffectiveFrom"},
    {"code": "employee_shifts.update.effective_to", "name": "تعديل تاريخ نهاية المناوبة", "module": "human_resources", "type": "FIELD", "parent": "employee_shifts.update", "field": "EffectiveTo"},
    {"code": "employee_shifts.update.status", "name": "تعديل حالة إسناد المناوبة", "module": "human_resources", "type": "FIELD", "parent": "employee_shifts.update", "field": "Status"},
    {"code": "employee_shifts.update.notes", "name": "تعديل ملاحظات إسناد المناوبة", "module": "human_resources", "type": "FIELD", "parent": "employee_shifts.update", "field": "Notes"},

       # =====================================================================
    # إدارة أدوار المنصة وفريق العمل (المسارات الموجودة في users/router.py)
    # =====================================================================
    {"code": "roles.page", "name": "واجهة إدارة الأدوار", "module": "users", "type": "PAGE"},
    {"code": "roles.view_list", "name": "عرض قائمة الأدوار", "module": "users", "type": "ACTION", "parent": "roles.page"},
    {"code": "roles.create", "name": "إنشاء دور جديد", "module": "users", "type": "ACTION", "parent": "roles.page"},
    {"code": "roles.view_permissions","name": "عرض كتالوج الصلاحيات","module": "users","type": "ACTION","parent": "roles.page",}

]


# -----------------------------------------------------------------------------
# أدوات التعامل مع الجداول بالاعتماد على أسماء الأعمدة الفعلية في قاعدة البيانات
# -----------------------------------------------------------------------------
def reflect_table(db, table_name: str) -> Table:
    metadata = MetaData()
    try:
        return Table(table_name, metadata, autoload_with=db.get_bind())
    except Exception as error:
        raise RuntimeError(f"تعذر قراءة جدول {table_name}: {error}") from error


def ensure_columns(table: Table, required_columns: set[str]) -> None:
    actual = set(table.c.keys())
    missing = required_columns - actual
    if missing:
        raise RuntimeError(
            f"الجدول {table.name} لا يحتوي على الأعمدة المطلوبة: {', '.join(sorted(missing))}"
        )


def get_id(db, table: Table, id_column: str, *conditions):
    statement = select(table.c[id_column]).where(*conditions).limit(1)
    return db.execute(statement).scalar_one_or_none()


def insert_and_get_id(
    db,
    table: Table,
    id_column: str,
    values: dict[str, Any],
    *lookup_conditions,
):
    db.execute(insert(table).values(**values))
    db.flush()
    return get_id(db, table, id_column, *lookup_conditions)


def ensure_permission(
    db,
    permissions_table: Table,
    definition: dict[str, Any],
    permission_ids: dict[str, int],
) -> int:
    code = definition["code"]
    existing_id = get_id(
        db,
        permissions_table,
        "PermissionId",
        permissions_table.c.PermissionCode == code,
    )

    parent_code = definition.get("parent")
    parent_id = permission_ids.get(parent_code) if parent_code else None
    if parent_code and parent_id is None:
        raise RuntimeError(
            f"تعذر إنشاء الصلاحية {code}: الصلاحية الرئيسية {parent_code} غير موجودة أو لم تُنشأ بعد."
        )

    values = {
        "PermissionCode": code,
        "PermissionName": definition["name"],
        "PermissionDescription": definition.get("description"),
        "ModuleCode": definition["module"],
        "PermissionType": definition["type"],
        "ParentPermissionId": parent_id,
        "TargetField": definition.get("field"),
        "IsActive": True,
    }

    if existing_id is None:
        return insert_and_get_id(
            db,
            permissions_table,
            "PermissionId",
            values,
            permissions_table.c.PermissionCode == code,
        )

    db.execute(
        update(permissions_table)
        .where(permissions_table.c.PermissionId == existing_id)
        .values(**values)
    )
    return existing_id


def ensure_role_permission(
    db,
    role_permissions_table: Table,
    role_id: int,
    permission_id: int,
    created_by_user_id: int,
    data_scope: str | None,
) -> None:
    """إنشاء ربط الصلاحية بالدور أو تحديث نطاقه دون تكرار السجل."""
    existing_id = get_id(
        db,
        role_permissions_table,
        "RolePermissionId",
        role_permissions_table.c.RoleId == role_id,
        role_permissions_table.c.PermissionId == permission_id,
    )

    values: dict[str, Any] = {"DataScope": data_scope}
    if "CreatedBy" in role_permissions_table.c:
        values["CreatedBy"] = created_by_user_id

    if existing_id is None:
        values.update({"RoleId": role_id, "PermissionId": permission_id})
        db.execute(insert(role_permissions_table).values(**values))
    else:
        # تحديث النطاق فقط حتى لا نغيّر بيانات إنشاء الربط الموجود.
        db.execute(
            update(role_permissions_table)
            .where(role_permissions_table.c.RolePermissionId == existing_id)
            .values(DataScope=data_scope)
        )


# -----------------------------------------------------------------------------
# إنشاء المنشأة والدور والمستخدم والعضوية والصلاحيات داخل معاملة واحدة
# -----------------------------------------------------------------------------
def create_initial_admin() -> None:
    with SessionLocal() as db:
        facilities = reflect_table(db, "Facilities")
        roles = reflect_table(db, "tbRoles")
        users = reflect_table(db, "Users")
        memberships = reflect_table(db, "tbUserFacilities")
        permissions = reflect_table(db, "tbPermissions")
        role_permissions = reflect_table(db, "tbRolePermissions")

        ensure_columns(
            facilities,
            {
                "FacilityId", "FacilityName", "FacilityType", "FacilityStatus",
                "FacilityCode", "FacilityCountry", "FacilityCity", "FacilityAddress",
            },
        )
        ensure_columns(
            roles,
            {"RoleId", "FacilityId", "RoleName", "RoleDescription", "RoleStatus", "RoleLevel"},
        )
        ensure_columns(
            users,
            {"UserId", "UserFullName", "Username", "gender", "Password", "UserStatus", "UserAddress"},
        )
        ensure_columns(
            memberships,
            {"user_facility_id", "user_id", "facility_id", "role_id", "is_active", "is_default"},
        )
        ensure_columns(
            permissions,
            {
                "PermissionId", "PermissionCode", "PermissionName", "ModuleCode",
                "PermissionType", "ParentPermissionId", "TargetField", "IsActive",
            },
        )
        ensure_columns(
            role_permissions,
            {"RolePermissionId", "RoleId", "PermissionId", "DataScope"},
        )

        with db.begin():
            # 1. إنشاء أو جلب منشأة المنصة
            facility_id = get_id(
                db, facilities, "FacilityId",
                facilities.c.FacilityCode == PLATFORM_FACILITY["FacilityCode"],
            )
            if facility_id is None:
                facility_id = get_id(
                    db, facilities, "FacilityId",
                    facilities.c.FacilityName == PLATFORM_FACILITY["FacilityName"],
                )
            if facility_id is None:
                facility_id = insert_and_get_id(
                    db, facilities, "FacilityId", PLATFORM_FACILITY,
                    facilities.c.FacilityCode == PLATFORM_FACILITY["FacilityCode"],
                )

            # 2. إنشاء أو جلب دور مدير المنصة داخل منشأة المنصة
            role_id = get_id(
                db, roles, "RoleId",
                roles.c.FacilityId == facility_id,
                roles.c.RoleName == ADMIN_ROLE["RoleName"],
            )
            if role_id is None:
                role_values = {**ADMIN_ROLE, "FacilityId": facility_id}
                role_id = insert_and_get_id(
                    db, roles, "RoleId", role_values,
                    roles.c.FacilityId == facility_id,
                    roles.c.RoleName == ADMIN_ROLE["RoleName"],
                )

            # 2.1 إنشاء أو جلب دور FacilityManager التابع لمنشأة المنصة
            facility_manager_role_id = get_id(
                db, roles, "RoleId",
                roles.c.FacilityId == facility_id,
                roles.c.RoleName == FACILITY_MANAGER_ROLE["RoleName"],
            )

            if facility_manager_role_id is None:
                # ربط الدور المركزي بمنشأة المنصة، وليس بأي منشأة طبية
                facility_manager_role_values = {
                    **FACILITY_MANAGER_ROLE,
                    "FacilityId": facility_id,
                }
                facility_manager_role_id = insert_and_get_id(
                    db, roles, "RoleId", facility_manager_role_values,
                    roles.c.FacilityId == facility_id,
                    roles.c.RoleName == FACILITY_MANAGER_ROLE["RoleName"],
                )
            else:
                # تحديث بيانات الدور الموجود دون إنشاء نسخة مكررة
                db.execute(
                    update(roles)
                    .where(roles.c.RoleId == facility_manager_role_id)
                    .values(
                        RoleDescription=FACILITY_MANAGER_ROLE["RoleDescription"],
                        RoleStatus=FACILITY_MANAGER_ROLE["RoleStatus"],
                        RoleLevel=FACILITY_MANAGER_ROLE["RoleLevel"],
                    )
                )

            # 3. إنشاء أو جلب المستخدم، دون تغيير كلمة مروره إذا كان موجوداً
            admin_user_id = get_id(
                db, users, "UserId", users.c.Username == ADMIN_USER["Username"]
            )
            if admin_user_id is None:
                user_values = {
                    **ADMIN_USER,
                    "Password": get_password_hash(INITIAL_ADMIN_PASSWORD),
                }
                admin_user_id = insert_and_get_id(
                    db, users, "UserId", user_values,
                    users.c.Username == ADMIN_USER["Username"],
                )

            # 4. إنشاء أو تحديث عضوية المدير في منشأة المنصة
            membership_id = get_id(
                db, memberships, "user_facility_id",
                memberships.c.user_id == admin_user_id,
                memberships.c.facility_id == facility_id,
            )
            if membership_id is None:
                membership_values = {
                    "user_id": admin_user_id,
                    "facility_id": facility_id,
                    "role_id": role_id,
                    "is_active": True,
                    "is_default": True,
                }
                membership_id = insert_and_get_id(
                    db, memberships, "user_facility_id", membership_values,
                    memberships.c.user_id == admin_user_id,
                    memberships.c.facility_id == facility_id,
                )
            else:
                db.execute(
                    update(memberships)
                    .where(memberships.c.user_facility_id == membership_id)
                    .values(role_id=role_id, is_active=True, is_default=True)
                )

            # منع كون عضويات أخرى للمستخدم هي العضوية الافتراضية
            db.execute(
                update(memberships)
                .where(
                    memberships.c.user_id == admin_user_id,
                    memberships.c.user_facility_id != membership_id,
                )
                .values(is_default=False)
            )

            # 5. إنشاء الصلاحيات الهرمية حسب ترتيب القائمة
            permission_ids: dict[str, int] = {}
            for definition in PERMISSION_DEFINITIONS:
                permission_ids[definition["code"]] = ensure_permission(
                    db, permissions, definition, permission_ids
                )

            # 6. إسناد صلاحيات وحدة المنشآت إلى دور Admin بنطاق ALL
            # لا نربط بالدور أي صلاحيات تخص وحدات أخرى في كتالوج النظام.
            facility_permission_ids = list(permission_ids.values())

            for permission_id in facility_permission_ids:
                ensure_role_permission(
                    db,
                    role_permissions,
                    role_id,
                    permission_id,
                    admin_user_id,
                    data_scope="ALL",
                )

            # 7. إسناد الصلاحيات الافتراضية لدور FacilityManager
            # صفحة المنشآت لازمة لاجتياز التسلسل الهرمي PAGE -> ACTION.
            # تفاصيل المنشأة محصورة في المنشأة المرتبط بها المستخدم.
            facility_manager_permission_scopes = {
                "facilities.page": None,
                "facilities.view_details": "ASSIGNED",
            }

            for permission_code, data_scope in facility_manager_permission_scopes.items():
                permission_id = permission_ids.get(permission_code)

                if permission_id is None:
                    raise RuntimeError(
                        f"الصلاحية المطلوبة لدور FacilityManager غير موجودة: {permission_code}"
                    )

                ensure_role_permission(
                    db,
                    role_permissions,
                    facility_manager_role_id,
                    permission_id,
                    admin_user_id,
                    data_scope=data_scope,
                )

        print("\nتم تجهيز حساب مدير المنصة والصلاحيات بنجاح.")
        print(f"FacilityId: {facility_id}")
        print(f"RoleId (Admin): {role_id}")
        print(f"RoleId (FacilityManager): {facility_manager_role_id}")
        print(f"UserId: {admin_user_id}")
        print(f"UserFacilityId: {membership_id}")
        print(f"عدد الصلاحيات المعرفة في هذا الملف: {len(PERMISSION_DEFINITIONS)}")
        print(f"عدد صلاحيات المنشآت المسندة إلى Admin: {len(facility_permission_ids)}")
        print(
            "عدد صلاحيات FacilityManager: "
            f"{len(facility_manager_permission_scopes)}"
        )
        print("اسم المستخدم: admin")
        print("كلمة المرور الأولية: admin@123 (تُعرض فقط عند إنشاء المستخدم لأول مرة؛ لا تُحدّث عند إعادة التشغيل).")


if __name__ == "__main__":
    create_initial_admin()
