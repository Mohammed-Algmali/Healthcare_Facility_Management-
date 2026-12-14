from datetime import datetime                                        # استيراد datetime لتوليد رقم الملف الطبي
from typing import List, Optional                                    # استيراد أنواع القوائم والاختيارات
from fastapi import HTTPException, status                            # استيراد استثناءات ورموز HTTP
from sqlalchemy.orm import Session                                   # استيراد جلسة قاعدة البيانات

from app.core.exceptions import DuplicateException, NotFoundException, InternalServerException # استثناءات المشروع
from app.modules.auth.utils import get_password_hash                 # دالة تشفير كلمات المرور
from app.modules.human_resources.models import Employee              # موديل الموظف
from app.modules.human_resources.repository import (                 # مستودعات الموارد البشرية
    EmployeeRepository,
    ShiftRepository,
    EmployeeShiftRepository,
)
from app.modules.human_resources.schemas import (                    # مخططات الموارد البشرية
    EmployeeShiftUpdate,
    EmployeeRegisterRequest,
    EmployeeUpdateRequest,
    EmployeeDetailResponse,
    EmployeeShiftResponse,
    EmployeeShiftCreate,
    ShiftUpdateRequest,
    EmployeeRegisterResponse,
    EmployeeListItemResponse,
    ShiftResponse,
    ShiftCreate,
    ShiftListItemResponse,
)
from app.modules.medical_records.repository import MedicalFileRepository # مستودع الملفات الطبية
from app.modules.users.models import User, Role, UserFacility        # موديلات المستخدم والدور وجدول العضويات
from app.modules.users.repository import UserRepository, RoleRepository # مستودعات المستخدمين والأدوار
from app.core.BaseService import BaseService














class EmployeeService(BaseService):                                               # خدمة إدارة الموظفين والأطباء
    """خدمة إدارة الموظفين والأطباء وربطهم بالمنشأة والدور عبر tbUserFacilities"""

    def __init__(self, db: Session):                                 # مشيد الخدمة
        self.db = db                                                 # حفظ جلسة قاعدة البيانات
        self.employee_repo = EmployeeRepository(db)                  # تهيئة مستودع الموظفين
        self.user_repo = UserRepository(db)                          # تهيئة مستودع المستخدمين
        self.role_repo = RoleRepository(db)                          # تهيئة مستودع الأدوار
        self.medical_file_repo = MedicalFileRepository(db)           # تهيئة مستودع الملفات الطبية

    def register_employee(
        self,
        data: EmployeeRegisterRequest,                               # بيانات الموظف وحسابه
        current_user_facility_id: Optional[int] = None,              # منشأة المدير الحالي
    ) -> EmployeeRegisterResponse:                                   # دالة تسجيل موظف جديد
        """تسجيل موظف جديد وربطه بالمنشأة والدور في جدول tbUserFacilities"""
        if self.user_repo.get_by_username(data.User.Username):       # فحص تكرار اسم المستخدم
            raise HTTPException(
                status_code=status.HTTP_400_BAD_REQUEST,             # رمز 400
                detail=f"اسم المستخدم '{data.User.Username}' محجوز مسبقاً لمستخدم آخر." # رسالة التكرار
            )

        role = self.role_repo.get_by_id(data.User.RoleId)            # التحقق من وجود الدور الوظيفي
        if not role:                                                 # إذا لم يوجد الدور
            raise HTTPException(
                status_code=status.HTTP_404_NOT_FOUND,               # رمز 404
                detail=f"الدور الوظيفي ذو الرقم ({data.User.RoleId}) غير مسجل في النظام." # رسالة الخطأ
            )

        facility_id = data.User.FacilityId or current_user_facility_id # تحديد رقم المنشأة
        if not facility_id:                                          # التحقق من توفر رقم المنشأة
            raise HTTPException(
                status_code=status.HTTP_400_BAD_REQUEST,             # رمز 400
                detail="يجب تحديد رقم المنشأة الطبية التابع لها هذا الموظف." # رسالة الخطأ
            )

        try:                                                         # بدء المعاملة الذرية الموحدة
            user_dict = data.User.dict()                             # تحويل بيانات المستخدم لقاموس
            plain_password = user_dict.pop("Password")               # استخراج كلمة المرور لتشفيرها
            role_id = user_dict.pop("RoleId")                        # استخراج الدور لحفظه في tbUserFacilities
            user_dict.pop("FacilityId", None)                        # إزالة FacilityId من قاموس Users
            user_dict["Password"] = get_password_hash(plain_password) # تشفير كلمة المرور
            user_dict["UserStatus"] = "Active"                       # تفعيل الحساب

            new_user = self.user_repo.create_without_commit(user_dict) # إنشاء المستخدم في Users
            self.db.flush()                                          # توليد UserId فوراً

            self.db.add(UserFacility(                                # إضافة سجل العضوية في الجدول الوسيط
                user_id=new_user.UserId,                             # رقم المستخدم
                facility_id=facility_id,                             # رقم المنشأة
                role_id=role_id,                                     # الدور الوظيفي داخل المنشأة
                is_active=True,                                      # تفعيل العضوية
                is_default=True,                                     # تعيينها كمنشأة افتراضية
            ))

            emp_dict = data.Employee.dict()                          # تحويل بيانات الموظف لقاموس
            emp_dict["UserId"] = new_user.UserId                     # ربط الموظف بالمستخدم
            emp_dict["EmployeeStatus"] = "Active"                    # تفعيل سجل الموظف
            new_employee = self.employee_repo.create_without_commit(emp_dict) # إنشاء سجل الموظف

            generated_record_num = f"MRN-{datetime.now().year}-{new_user.UserId:04d}" # توليد رقم ملف طبي
            medical_file_dict = {                                    # تجهيز بيانات الملف الطبي المهني
                "user_id": new_user.UserId,                          # رقم المستخدم
                "record_num": generated_record_num,                  # الرقم الطبي
                "status": "Active",                                  # الحالة نشطة
                "notes": "ملف طبي مهني تم إنشاؤه تلقائياً للموظف عند التعيين", # ملاحظة
            }
            new_medical_file = self.medical_file_repo.create_without_commit(medical_file_dict) # إنشاء الملف الطبي

            self.db.commit()                                         # تثبيت الحفظ الموحد لكل الجداول
            self.db.refresh(new_user)                                # تحديث بيانات المستخدم
            self.db.refresh(new_employee)                            # تحديث بيانات الموظف
            self.db.refresh(new_medical_file)                        # تحديث بيانات الملف الطبي

            return EmployeeRegisterResponse(                         # إرجاع استجابة التسجيل المكتملة
                EmployeeId=new_employee.EmployeeId,                  # رقم الموظف
                UserId=new_user.UserId,                              # رقم المستخدم
                FacilityId=facility_id,                              # رقم المنشأة من العضوية
                UserFullName=new_user.UserFullName,                  # الاسم الكامل
                Username=new_user.Username,                          # اسم الدخول
                RoleId=role_id,                                      # رقم الدور من العضوية
                Specialization=new_employee.Specialization,          # التخصص
                MedicalLicenseNumber=new_employee.MedicalLicenseNumber, # رقم الترخيص
                EmployeeStatus=new_employee.EmployeeStatus,          # حالة الموظف
                EmployeeCreatedAt=new_employee.EmployeeCreatedAt,    # تاريخ الإنشاء
            )

        except HTTPException:                                        # إعادة تمرير استثناءات HTTP
            self.db.rollback()                                       # التراجع عن المعاملة
            raise                                                    # رفع الاستثناء

        except Exception as error:                                   # التقاط أي خطأ غير متوقع
            self.db.rollback()                                       # التراجع عن المعاملة
            raise HTTPException(
                status_code=status.HTTP_500_INTERNAL_SERVER_ERROR,   # رمز 500
                detail=f"حدث خطأ أثناء حفظ بيانات الموظف: {str(error)}" # رسالة الخطأ
            )



































    def get_all_employees(self, facility_id: Optional[int] = None) -> List[EmployeeListItemResponse]: # دالة جلب الموظفين
        """جلب قائمة موظفي المنشأة مع أدوارهم"""
        results = self.employee_repo.get_employees_with_user_and_role(facility_id) # استدعاء المستودع
        return [
            EmployeeListItemResponse(
                EmployeeId=r.EmployeeId,                             # رقم الموظف
                UserId=r.UserId,                                     # رقم المستخدم
                UserFullName=r.UserFullName,                         # الاسم الكامل
                Username=r.Username,                                 # اسم الدخول
                UserPhone=r.UserPhone,                               # الهاتف
                UserEmail=r.UserEmail,                               # البريد الإلكتروني
                RoleName=r.RoleName if r.RoleName else "غير محدد",   # اسم الدور
                Specialization=r.Specialization,                     # التخصص
                MedicalLicenseNumber=r.MedicalLicenseNumber,         # رقم الترخيص
                EmployeeStatus=r.EmployeeStatus,                     # حالة الموظف
                EmployeeCreatedAt=r.EmployeeCreatedAt,               # تاريخ الإنشاء
            )
            for r in results                                         # تحويل كل سجل
        ]

    def get_employee_by_id(self, employee_id: int) -> EmployeeDetailResponse: # دالة جلب تفاصيل موظف
        """جلب التفاصيل الكاملة لموظف واحد لتعبئة نافذة التعديل"""
        employee = self.employee_repo.get_by_id(employee_id)         # جلب سجل الموظف
        if not employee:                                             # التحقق من الوجود
            raise HTTPException(status_code=404, detail="الموظف غير موجود في النظام.") # خطأ 404

        user = self.user_repo.get_by_id(employee.UserId)             # جلب حساب المستخدم
        if not user:                                                 # التحقق من الوجود
            raise HTTPException(status_code=404, detail="حساب المستخدم المرتبط بالموظف غير موجود.") # خطأ 404

        return self._build_employee_detail_response(user, employee)  # بناء الاستجابة الكاملة

    def update_employee(self, employee_id: int, data: EmployeeUpdateRequest) -> EmployeeDetailResponse: # دالة تعديل موظف
        """تحديث بيانات الموظف وحسابه ودوره في tbUserFacilities"""
        employee = self.employee_repo.get_by_id(employee_id)         # جلب سجل الموظف
        if not employee:                                             # التحقق من الوجود
            raise HTTPException(status_code=404, detail="الموظف غير موجود في النظام.") # خطأ 404

        user = self.user_repo.get_by_id(employee.UserId)             # جلب حساب المستخدم
        if not user:                                                 # التحقق من الوجود
            raise HTTPException(status_code=404, detail="حساب المستخدم المرتبط بالموظف غير موجود.") # خطأ 404

        safe_user_data = data.User.model_copy(update={"RoleId": None, "FacilityId": None}) # استبعاد RoleId و FacilityId من Users
        self.user_repo.apply_updates(user, safe_user_data)           # تطبيق تعديلات Users
        self.employee_repo.apply_updates(employee, data.Employee)    # تطبيق تعديلات Employee

        if getattr(data.User, "RoleId", None) is not None:           # تحديث الدور في tbUserFacilities إن تغير
            membership = (
                self.db.query(UserFacility)                          # جلب العضوية النشطة للموظف
                .filter(UserFacility.user_id == user.UserId, UserFacility.is_active == True) # مطابقة المستخدم
                .order_by(UserFacility.is_default.desc())            # تفضيل الافتراضية
                .first()                                             # جلب السجل
            )
            if membership:                                           # إذا وُجدت عضوية
                membership.role_id = data.User.RoleId                # تحديث الدور فيها

        try:                                                         # تثبيت الحفظ الموحد
            self.db.commit()                                         # حفظ التغييرات
            self.db.refresh(user)                                    # تحديث بيانات المستخدم
            self.db.refresh(employee)                                # تحديث بيانات الموظف
        except Exception as error:                                   # عند حدوث خطأ
            self.db.rollback()                                       # التراجع عن التعديلات
            raise InternalServerException("تعديل بيانات الموظف", error) # رفع خطأ خادم موحد

        return self._build_employee_detail_response(user, employee)  # إرجاع البيانات المحدثة

    def _build_employee_detail_response(self, user, employee) -> EmployeeDetailResponse: # دالة بناء استجابة التفاصيل
        """تجميع بيانات الموظف والمستخدم مع رقم المنشأة والدور من tbUserFacilities"""
        membership = (
            self.db.query(UserFacility)                              # جلب عضوية الموظف من الجدول الوسيط
            .filter(UserFacility.user_id == user.UserId, UserFacility.is_active == True) # مطابقة المستخدم
            .order_by(UserFacility.is_default.desc())                # تفضيل الافتراضية
            .first()                                                 # جلب السجل الأول
        )
        return EmployeeDetailResponse(
            EmployeeId=employee.EmployeeId,                          # رقم الموظف
            UserId=user.UserId,                                      # رقم المستخدم
            FacilityId=membership.facility_id if membership else None, # رقم المنشأة من العضوية
            EmployeeCreatedAt=getattr(employee, "EmployeeCreatedAt", None), # تاريخ الإنشاء
            RoleId=membership.role_id if membership else None,       # رقم الدور من العضوية
            UserFullName=user.UserFullName,                          # الاسم الكامل
            Username=user.Username,                                  # اسم الدخول
            UserEmail=user.UserEmail,                                # البريد الإلكتروني
            UserPhone=user.UserPhone,                                # الهاتف
            gender=getattr(user, "gender", "Male"),                  # الجنس
            birth_date=str(user.birth_date) if getattr(user, "birth_date", None) else None, # تاريخ الميلاد
            UserAddress=getattr(user, "UserAddress", None),          # العنوان
            UserStatus=getattr(user, "UserStatus", "Active"),        # حالة الحساب
            MedicalLicenseNumber=employee.MedicalLicenseNumber,      # رقم الترخيص
            Specialization=employee.Specialization,                  # التخصص
            Qualification=employee.Qualification,                    # المؤهل
            EmergencyContactPhone=employee.EmergencyContactPhone,    # هاتف الطوارئ
            Notes=employee.Notes,                                    # الملاحظات
            EmployeeStatus=employee.EmployeeStatus,                  # حالة الموظف
        )


class ShiftService:                                                  # خدمة إدارة فترات الدوام والورديات
    """خدمة إدارة فترات الدوام والورديات في جدول tbShifts"""

    def __init__(self, db: Session):                                 # مشيد الخدمة
        self.db = db                                                 # حفظ جلسة قاعدة البيانات
        self.shift_repo = ShiftRepository(db)                        # تهيئة مستودع الورديات

    def create_shift(self, data: ShiftCreate, current_user_facility_id: Optional[int] = None) -> ShiftResponse: # إنشاء وردية
        """إنشاء وتسجيل وردية عمل جديدة في المنشأة"""
        facility_id = data.FacilityId or current_user_facility_id    # تحديد رقم المنشأة
        if not facility_id:                                          # التحقق من توفر المنشأة
            raise HTTPException(
                status_code=status.HTTP_400_BAD_REQUEST,             # رمز 400
                detail="يجب تحديد رقم المنشأة الطبية التابع لها هذه الوردية." # رسالة الخطأ
            )

        if self.shift_repo.get_by_name(data.ShiftName, facility_id): # فحص تكرار اسم الوردية
            raise HTTPException(
                status_code=status.HTTP_400_BAD_REQUEST,             # رمز 400
                detail=f"اسم الوردية '{data.ShiftName}' مسجل مسبقاً في هذه المنشأة." # رسالة التكرار
            )

        try:                                                         # بدء الحفظ
            shift_dict = data.dict()                                 # تحويل البيانات لقاموس
            shift_dict["FacilityId"] = facility_id                   # ربط المنشأة
            shift_dict["IsOvernight"] = (data.EndTime < data.StartTime) # تحديد هل هي وردية ليلية
            shift_dict["ShiftStatus"] = "Active"                     # تفعيل الوردية
            new_shift = self.shift_repo.create(shift_dict)           # حفظ الوردية

            return ShiftResponse(                                    # إرجاع الاستجابة
                ShiftId=new_shift.ShiftId,                           # رقم الوردية
                FacilityId=new_shift.FacilityId,                     # رقم المنشأة
                ShiftName=new_shift.ShiftName,                       # اسم الوردية
                StartTime=new_shift.StartTime,                       # وقت البداية
                EndTime=new_shift.EndTime,                           # وقت النهاية
                GracePeriodMinutes=new_shift.GracePeriodMinutes,     # فترة السماح
                TotalHours=new_shift.TotalHours,                     # إجمالي الساعات
                ShiftType=new_shift.ShiftType,                       # نوع الوردية
            )
        except Exception as error:                                   # عند حدوث خطأ
            raise InternalServerException("حفظ الوردية", error)      # رفع خطأ خادم موحد

    def get_all_shifts(self, facility_id: Optional[int] = None) -> List[ShiftListItemResponse]: # جلب جميع الورديات
        """جلب قائمة الورديات الخاصة بالمنشأة"""
        results = self.shift_repo.get_all(facility_id)               # جلب البيانات من المستودع
        return [
            ShiftListItemResponse(
                ShiftId=r.ShiftId,                                   # رقم الوردية
                ShiftName=r.ShiftName,                               # اسم الوردية
                StartTime=r.StartTime,                               # وقت البداية
                EndTime=r.EndTime,                                   # وقت النهاية
                GracePeriodMinutes=r.GracePeriodMinutes,             # فترة السماح
                TotalHours=r.TotalHours,                             # إجمالي الساعات
                ShiftType=r.ShiftType,                               # نوع الوردية
                ShiftStatus=r.ShiftStatus,                           # حالة الوردية
            )
            for r in results                                         # تحويل كل سجل
        ]

    def get_shift_by_id(self, shift_id: int, facility_id: int) -> ShiftResponse: # جلب تفاصيل وردية
        """جلب التفاصيل الكاملة لوردية واحدة"""
        shift = self.shift_repo.get_by_id(shift_id)                  # البحث عن الوردية
        if not shift:                                                # التحقق من الوجود
            raise HTTPException(status_code=404, detail="الوردية غير موجودة في النظام.") # خطأ 404
        return ShiftResponse.model_validate(shift)                   # إرجاع الاستجابة

    def update_shift(self, shift_id: int, data: ShiftUpdateRequest, facility_id: int) -> ShiftResponse: # تعديل وردية
        """تحديث بيانات الوردية في معاملة ذرية واحدة"""
        shift = self.shift_repo.get_by_id(shift_id)                  # جلب الوردية
        if not shift:                                                # التحقق من الوجود
            raise HTTPException(status_code=404, detail="الوردية غير موجودة في النظام.") # خطأ 404

        if data.ShiftName is not None:                               # فحص تكرار الاسم
            duplicate = self.shift_repo.get_by_name(
                shift_name=data.ShiftName,                           # الاسم الجديد
                facility_id=facility_id,                             # المنشأة
                exclude_shift_id=shift_id,                           # استثناء الوردية الحالية
            )
            if duplicate:                                            # إذا وُجد تكرار
                raise HTTPException(status_code=400, detail="اسم الوردية مستخدم مسبقاً في هذه المنشأة.") # خطأ 400

        self.shift_repo.apply_updates(shift, data)                   # تطبيق التعديلات

        try:                                                         # تثبيت الحفظ
            self.db.commit()                                         # حفظ التعديلات
            self.db.refresh(shift)                                   # تحديث الكائن
        except Exception as error:                                   # عند حدوث خطأ
            self.db.rollback()                                       # التراجع
            raise InternalServerException("تعديل بيانات الوردية", error) # خطأ خادم

        return ShiftResponse.model_validate(shift)                   # إرجاع النتيجة


class EmployeeShiftService:                                          # خدمة إسناد المناوبات للموظفين
    """خدمة إسناد وإدارة مناوبات الموظفين"""

    def __init__(self, db: Session):                                 # مشيد الخدمة
        self.db = db                                                 # حفظ الجلسة
        self.shift_repo = ShiftRepository(db)                        # مستودع الورديات
        self.employee_shift_repo = EmployeeShiftRepository(db)       # مستودع الإسناد
        self.employee_repo = EmployeeRepository(db)                  # مستودع الموظفين
        self.user_repo = UserRepository(db)                          # مستودع المستخدمين

    def assign_employee_shift(self, data: EmployeeShiftCreate) -> EmployeeShiftResponse: # إسناد مناوبة
        """إسناد وردية عمل لموظف معين"""
        employee = self.employee_repo.get_by_id(data.EmployeeId)     # التحقق من وجود الموظف
        if not employee:                                             # إذا لم يوجد
            raise HTTPException(status_code=404, detail="الموظف غير موجود في النظام.") # خطأ 404

        shift = self.shift_repo.get_by_id(data.ShiftId)              # التحقق من وجود الوردية
        if not shift:                                                # إذا لم توجد
            raise HTTPException(status_code=404, detail="المناوبة غير موجودة في النظام.") # خطأ 404

        user = self.user_repo.get_by_id(employee.UserId)             # جلب بيانات المستخدم

        try:                                                         # بدء الحفظ
            assign_dict = data.dict()                                # تحويل البيانات لقاموس
            assign_dict["WorkDays"] = ",".join(data.WorkDays)        # دمج أيام العمل بنص
            assign_dict["Status"] = "Active"                         # تفعيل الإسناد
            new_assign = self.employee_shift_repo.create_without_commit(assign_dict) # إنشاء السجل
            self.db.commit()                                         # تثبيت الحفظ
            self.db.refresh(new_assign)                              # تحديث الكائن

            return EmployeeShiftResponse(                            # إرجاع الاستجابة
                EmployeeShiftId=new_assign.EmployeeShiftId,          # رقم الإسناد
                EmployeeId=new_assign.EmployeeId,                    # رقم الموظف
                EmployeeName=user.UserFullName if user else "",      # اسم الموظف
                Specialization=employee.Specialization,              # التخصص
                ShiftId=new_assign.ShiftId,                          # رقم الوردية
                ShiftName=shift.ShiftName,                           # اسم الوردية
                ShiftType=shift.ShiftType,                           # نوع الوردية
                StartTime=shift.StartTime,                           # وقت البداية
                EndTime=shift.EndTime,                               # وقت النهاية
                WorkDays=new_assign.WorkDays.split(",") if new_assign.WorkDays else [], # أيام العمل
                EffectiveFrom=new_assign.EffectiveFrom,              # تاريخ البداية
                EffectiveTo=new_assign.EffectiveTo,                  # تاريخ النهاية
                Status=new_assign.Status,                            # الحالة
                Notes=new_assign.Notes,                              # الملاحظات
                CreatedAt=new_assign.CreatedAt,                      # تاريخ الإنشاء
            )
        except HTTPException:                                        # إعادة تمرير استثناءات HTTP
            self.db.rollback()                                       # التراجع
            raise                                                    # رفع الاستثناء
        except Exception as error:                                   # عند حدوث خطأ
            self.db.rollback()                                       # التراجع
            raise InternalServerException("إسناد المناوبة للموظف", error) # خطأ خادم

    def get_facility_assignments(self, facility_id: int) -> List[EmployeeShiftResponse]: # جلب مناوبات المنشأة
        """جلب جميع المناوبات المسندة لموظفي المنشأة"""
        rows = self.employee_shift_repo.get_assignments_by_facility(facility_id) # استدعاء المستودع
        result: List[EmployeeShiftResponse] = []                     # تهيئة القائمة

        for assignment, full_name, specialization in rows:           # المرور على النتائج
            work_days_list = (
                [d.strip() for d in assignment.WorkDays.split(",") if d.strip()] # تحويل النص لقائمة أيام
                if assignment.WorkDays else []
            )
            result.append(
                EmployeeShiftResponse(
                    EmployeeShiftId=assignment.EmployeeShiftId,      # رقم الإسناد
                    EmployeeId=assignment.EmployeeId,                # رقم الموظف
                    EmployeeName=full_name,                          # اسم الموظف
                    Specialization=specialization,                   # التخصص
                    ShiftId=assignment.ShiftId,                      # رقم الوردية
                    ShiftName=assignment.shift.ShiftName if assignment.shift else "", # اسم الوردية
                    ShiftType=assignment.shift.ShiftType if assignment.shift else "", # نوع الوردية
                    StartTime=assignment.shift.StartTime if assignment.shift else None, # وقت البداية
                    EndTime=assignment.shift.EndTime if assignment.shift else None, # وقت النهاية
                    WorkDays=work_days_list,                         # أيام العمل
                    EffectiveFrom=assignment.EffectiveFrom,          # بداية السريان
                    EffectiveTo=assignment.EffectiveTo,              # نهاية السريان
                    Status=assignment.Status,                        # الحالة
                    Notes=assignment.Notes,                          # الملاحظات
                    CreatedAt=assignment.CreatedAt,                  # تاريخ الإنشاء
                )
            )
        return result                                                # إرجاع القائمة

    def update_employee_shift(self, employee_shift_id: int, data: EmployeeShiftUpdate) -> EmployeeShiftResponse: # تعديل مناوبة
        """تعديل بيانات مناوبة مسندة لموظف"""
        assignment = self.employee_shift_repo.get_by_id(employee_shift_id) # جلب سجل الإسناد
        if not assignment:                                           # التحقق من الوجود
            raise HTTPException(status_code=status.HTTP_404_NOT_FOUND, detail="المناوبة المطلوبة غير موجودة.") # خطأ 404

        self.employee_shift_repo.apply_updates(assignment, data)     # تطبيق التعديلات
        if data.WorkDays is not None:                                # تحديث أيام العمل إن أُرسلت
            assignment.WorkDays = ",".join(data.WorkDays)            # دمج الأيام بنص

        self.employee_shift_repo.db.commit()                         # تثبيت الحفظ
        self.employee_shift_repo.db.refresh(assignment)              # تحديث السجل

        employee = self.employee_repo.get_by_id(assignment.EmployeeId) # جلب الموظف
        user = self.user_repo.get_by_id(employee.UserId) if employee else None # جلب المستخدم

        work_days_list = (
            [d.strip() for d in assignment.WorkDays.split(",") if d.strip()] # تحويل النص لقائمة أيام
            if assignment.WorkDays else []
        )

        return EmployeeShiftResponse(                                # إرجاع البيانات المحدثة
            EmployeeShiftId=assignment.EmployeeShiftId,              # رقم الإسناد
            EmployeeId=assignment.EmployeeId,                        # رقم الموظف
            EmployeeName=user.UserFullName if user else "",          # اسم الموظف
            Specialization=employee.Specialization if employee else None, # التخصص
            ShiftId=assignment.ShiftId,                              # رقم الوردية
            ShiftName=assignment.shift.ShiftName if assignment.shift else "", # اسم الوردية
            ShiftType=assignment.shift.ShiftType if assignment.shift else "", # نوع الوردية
            StartTime=assignment.shift.StartTime if assignment.shift else None, # وقت البداية
            EndTime=assignment.shift.EndTime if assignment.shift else None, # وقت النهاية
            WorkDays=work_days_list,                                 # أيام العمل
            EffectiveFrom=assignment.EffectiveFrom,                  # بداية السريان
            EffectiveTo=assignment.EffectiveTo,                      # نهاية السريان
            Status=assignment.Status,                                # الحالة
            Notes=assignment.Notes,                                  # الملاحظات
            CreatedAt=assignment.CreatedAt,                          # تاريخ الإنشاء
        )