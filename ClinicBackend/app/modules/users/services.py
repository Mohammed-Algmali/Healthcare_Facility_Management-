from typing import List, Optional                                    # استيراد أنواع القوائم والاختيارات
from uuid import uuid4                                               # استيراد uuid4 لتوليد رقم طبي مؤقت
from fastapi import HTTPException, status                            # استيراد استثناءات ورموز HTTP
from sqlalchemy.exc import IntegrityError                            # استيراد خطأ قيود قاعدة البيانات
from sqlalchemy.orm import Session                                   # استيراد جلسة SQLAlchemy
from app.core.BaseService import BaseService
from app.core.exceptions import DuplicateException, NotFoundException, InternalServerException # استثناءات المشروع
from app.modules.auth.utils import verify_password, get_password_hash # أدوات كلمات المرور
from app.modules.medical_records.models import MedicalFile           # موديل الملف الطبي
from app.modules.medical_records.repository import MedicalFileRepository # مستودع الملفات الطبية
from app.modules.users.models import User, UserFacility              # موديل المستخدم وجدول العضويات
from app.modules.users.repository import RoleRepository, UserRepository # مستودعات الأدوار والمستخدمين
from app.modules.users.schemas import (                              # مخططات البيانات
    RoleCreate, RoleUpdate, ManagerCreate,
    PatientListResponse, PatientCreate,RoleResponse,
    PatientUpdateRequest, PatientDetailResponse,
    ResetPasswordRequest, UserAdminUpdate, UserManagementResponse,
)





class RoleService(BaseService):
    """
    خدمة إدارة الأدوار الوظيفية.

    مسؤولة عن:
    1. إنشاء الأدوار داخل المنشأة المالكة لها.
    2. جلب جميع أدوار منشأة محددة.
    3. جلب الأدوار النشطة فقط لاستخدامها عند إضافة الموظفين.
    """

    def __init__(self, db: Session) -> None:
        # تهيئة الكلاس الأساسي للخدمات
        super().__init__(db)

        # تهيئة مستودع الأدوار
        self.repo = RoleRepository(db)



    # =========================================================
    # 2. جلب جميع أدوار المنشأة (النشطة والمتوقفة)
    # =========================================================

    def list_all_roles(
        self,
        facility_id: int,
    ) -> List[RoleResponse]:
        """
        جلب جميع أدوار المنشأة المحددة،
        بما فيها الأدوار النشطة والمتوقفة.
        """

        roles = self.repo.get_all_by_facility(facility_id)

        return [
            RoleResponse.model_validate(role)
            for role in roles
        ]

    # =========================================================
    # 3. جلب الأدوار النشطة لاستخدامها عند إضافة موظف
    # =========================================================

    def get_active_roles_by_facility(
        self,
        facility_id: int,
    ) -> List[RoleResponse]:
        """
        جلب الأدوار النشطة التابعة للمنشأة المحددة فقط.
        """

        roles = self.repo.get_active_by_facility(facility_id)

        return [
            RoleResponse.model_validate(role)
            for role in roles
        ]



        

#\\\\\\\\\\\\\\\\\\\\\\\\\\\\\\\\\\\\\\\\\\\\\\\\\\\\\\\\\\\\\\\\\\\\\\\\\\\\\\\\\\\\\
















    # =========================================================
    # 1. إنشاء دور جديد داخل المنشأة المحددة
    # =========================================================

    def create_new_role(
        self,
        data: RoleCreate,
        facility_id: int,
    ) -> RoleResponse:
        """
        إنشاء دور جديد داخل المنشأة المحددة فقط.
        """

        # التحقق من عدم تكرار اسم الدور داخل المنشأة نفسها
        existing_role = self.repo.get_by_name(
            data.RoleName,
            facility_id,
        )

        if existing_role:
            raise DuplicateException(
                "الدور الوظيفي",
                data.RoleName,
            )

        # تجهيز بيانات الدور وربطه بالمنشأة المالكة
        role_data = data.model_dump()
        role_data["FacilityId"] = facility_id

        # إنشاء الدور
        new_role = self.repo.create(role_data)

        return RoleResponse.model_validate(new_role)






























class UserService:                                                   # خدمة إدارة المستخدمين
    """خدمة إدارة المستخدمين وتعديلهم وإعادة تعيين كلمات المرور"""

    def __init__(self, db: Session):                                 # مشيد الخدمة
        self.repo = UserRepository(db)                               # تهيئة مستودع المستخدمين

    def create_new_user(self, data: ManagerCreate):                  # دالة إنشاء مستخدم جديد
        """إنشاء حساب مستخدم وربطه بالمنشأة والدور في جدول tbUserFacilities"""
        if self.repo.get_by_username(data.Username):                 # التحقق من عدم تكرار اسم المستخدم
            raise DuplicateException("اسم المستخدم ", data.Username) # إطلاق استثناء التكرار

        hashed_password = get_password_hash(data.Password)           # تشفير كلمة المرور
        user_dict = data.dict()                                      # تحويل البيانات لقاموس
        role_id = user_dict.pop("RoleId", 2)                         # استخراج الدور لحفظه في جدول العضويات
        facility_id = user_dict.pop("FacilityId", 1)                 # استخراج المنشأة لحفظها في جدول العضويات
        user_dict["Password"] = hashed_password                      # وضع كلمة المرور المشفرة

        new_user = self.repo.create_without_commit(user_dict)        # إنشاء المستخدم وتوليد UserId
        self.repo.db.add(UserFacility(                               # إضافة سجل العضوية في tbUserFacilities
            user_id=new_user.UserId,                                 # رقم المستخدم
            facility_id=facility_id,                                 # رقم المنشأة
            role_id=role_id,                                         # رقم الدور
            is_active=True,                                          # تفعيل العضوية
            is_default=True,                                         # جعلها افتراضية
        ))
        self.repo.db.commit()                                        # تثبيت الحفظ
        self.repo.db.refresh(new_user)                               # تحديث الكائن
        return new_user                                              # إرجاع المستخدم المنشأ

    def reset_user_password(
        self,
        target_user_id: int,                                         # رقم المستخدم المستهدف
        data: ResetPasswordRequest,                                  # كلمة المرور الجديدة
        current_user,                                                # المستخدم الحالي
    ):                                                               # دالة إعادة تعيين كلمة المرور
        """إعادة تعيين كلمة مرور موظف أو مدير مع التحقق من عزل المنشآت عبر tbUserFacilities"""
        user = self.repo.get_by_id(target_user_id)                   # البحث عن المستخدم المستهدف
        if not user:                                                 # إذا لم يوجد
            raise HTTPException(
                status_code=status.HTTP_404_NOT_FOUND,               # رمز 404
                detail="المستخدم غير موجود.",                        # رسالة الخطأ
            )

        if current_user.RoleId != 1:                                 # إذا لم يكن مدير منصة عام
            membership = self.repo.get_membership(target_user_id, current_user.FacilityId) # فحص انتمائه لنفس المنشأة
            if not membership:                                       # رفض إذا كان خارج المنشأة
                raise HTTPException(
                    status_code=status.HTTP_403_FORBIDDEN,           # رمز المنع 403
                    detail="غير مصرح لك بإعادة تعيين كلمة مرور مستخدم خارج منشأتك.", # رسالة الرفض
                )

        user.Password = get_password_hash(data.NewPassword)          # تشفير وحفظ كلمة المرور الجديدة
        self.repo.db.commit()                                        # تثبيت التعديل
        return {"message": "تم إعادة تعيين كلمة المرور بنجاح."}      # تأكيد النجاح

    def get_all_users_management(self, current_user: User) -> List[UserManagementResponse]: # دالة جلب المستخدمين
        """جلب المستخدمين مع عزل المنشآت عبر tbUserFacilities"""
        facility_filter = None if current_user.RoleId == 1 else current_user.FacilityId # تحديد نطاق المنشأة
        rows = self.repo.get_all_users_with_details(facility_id=facility_filter) # جلب البيانات من المستودع
        return [UserManagementResponse.model_validate(row) for row in rows] # تحويل النتيجة لنموذج الاستجابة

    def update_user_admin(
        self,
        user_id: int,                                                # رقم المستخدم المراد تعديله
        data: UserAdminUpdate,                                       # البيانات الجديدة
    ) -> UserManagementResponse:                                     # دالة تحديث بيانات المستخدم
        """تحديث بيانات المستخدم وتحديث عضويته في tbUserFacilities عند تغيير الدور أو المنشأة"""
        user = self.repo.get_by_id(user_id)                          # جلب المستخدم
        if not user:                                                 # التحقق من الوجود
            raise HTTPException(
                status_code=status.HTTP_404_NOT_FOUND,               # رمز 404
                detail="المستخدم غير موجود في النظام.",              # رسالة الخطأ
            )

        if data.Username is not None:                                # التحقق من عدم تكرار اسم المستخدم
            existing_user = self.repo.get_by_username(data.Username) # البحث باسم المستخدم
            if existing_user and existing_user.UserId != user_id:    # إذا كان محجوزاً لغيره
                raise DuplicateException("اسم المستخدم", data.Username) # إطلاق استثناء التكرار

        try:                                                         # بدء محاولة التحديث
            safe_user_data = data.model_copy(update={"RoleId": None, "FacilityId": None}) # استبعاد RoleId و FacilityId من Users
            self.repo.apply_updates(user, safe_user_data)            # تطبيق تعديلات Users

            if data.RoleId is not None or data.FacilityId is not None: # إذا طُلب تحديث الدور أو المنشأة
                membership = (
                    self.repo.db.query(UserFacility)                 # البحث عن العضوية الافتراضية للمستخدم
                    .filter(UserFacility.user_id == user_id)         # مطابقة المستخدم
                    .order_by(UserFacility.is_default.desc())        # تفضيل الافتراضية
                    .first()                                         # جلب السجل
                )
                if membership:                                       # تحديث العضوية إذا وُجدت
                    if data.RoleId is not None:                      # تحديث الدور
                        membership.role_id = data.RoleId             # تعيين الدور الجديد
                    if data.FacilityId is not None:                  # تحديث المنشأة
                        membership.facility_id = data.FacilityId     # تعيين المنشأة الجديدة

            self.repo.db.commit()                                    # تثبيت التعديلات
            self.repo.db.refresh(user)                               # تحديث الكائن

        except IntegrityError:                                       # عند تعارض التكرار
            self.repo.db.rollback()                                  # التراجع
            raise HTTPException(
                status_code=status.HTTP_409_CONFLICT,                # رمز 409
                detail="اسم المستخدم أو البريد الإلكتروني مستخدم مسبقاً.", # رسالة التعارض
            )
        except HTTPException:                                        # إعادة تمرير استثناءات HTTP
            self.repo.db.rollback()                                  # التراجع
            raise                                                    # رفع الاستثناء
        except Exception as error:                                   # عند أي خطأ غير متوقع
            self.repo.db.rollback()                                  # التراجع
            raise InternalServerException("تعديل بيانات المستخدم", error) # رفع خطأ خادم موحد

        updated_row = self.repo.get_user_with_details_by_id(user_id) # جلب السجل المحدث بالتفاصيل
        return UserManagementResponse.model_validate(updated_row)    # إرجاع النتيجة الكاملة


class PatientService:                                                # خدمة إدارة المرضى وملفاتهم الطبية
    """خدمة تسجيل وإدارة المرضى وربطهم بالعيادة عبر tbUserFacilities"""

    PATIENT_ROLE_ID = 5                                              # معرف دور المريض (عدّله إذا اختلف في tbRoles)

    def __init__(self, db: Session):                                 # مشيد الخدمة
        self.db = db                                                 # حفظ جلسة قاعدة البيانات
        self.user_repo = UserRepository(db)                          # تهيئة مستودع المستخدمين
        self.medical_file_repo = MedicalFileRepository(db)           # تهيئة مستودع الملفات الطبية

    def create_patient(self, data: PatientCreate, current_user: User): # دالة تسجيل مريض جديد
        """إنشاء حساب المريض وربطه بالمنشأة الحالية وفتح ملف طبي له"""
        if self.user_repo.get_by_username(data.Username):            # التحقق من عدم تكرار اسم المستخدم
            raise DuplicateException("اسم المستخدم", data.Username)  # إطلاق استثناء التكرار

        hashed_password = get_password_hash(data.Password)           # تشفير كلمة المرور
        user_dict = data.model_dump(exclude={"emergency_content_phone", "status"}) # استبعاد حقول الملف الطبي
        role_id = user_dict.pop("RoleId", self.PATIENT_ROLE_ID)      # استخراج دور المريض
        user_dict.pop("FacilityId", None)                            # إزالة FacilityId من قاموس Users
        user_dict["Password"] = hashed_password                      # وضع كلمة المرور المشفرة

        try:                                                         # بدء المعاملة الذرية
            new_user = self.user_repo.create_without_commit(user_dict) # إنشاء المريض في Users

            self.db.add(UserFacility(                                # ربط المريض بالمنشأة الحالية في الجدول الوسيط
                user_id=new_user.UserId,                             # رقم المريض
                facility_id=current_user.FacilityId,                 # رقم المنشأة الحالية
                role_id=role_id,                                     # دور المريض
                is_active=True,                                      # تفعيل العضوية
                is_default=True,                                     # جعلها افتراضية
            ))

            new_medical_file = self.medical_file_repo.create_without_commit({ # إنشاء الملف الطبي للمريض
                "user_id": new_user.UserId,                          # رقم المريض
                "record_num": f"TEMP-{uuid4().hex}",                 # رقم مؤقت قبل التوليد
                "emergency_content_phone": data.emergency_content_phone, # هاتف الطوارئ
                "status": data.status,                               # حالة الملف
            })

            new_medical_file.record_num = f"MRN-{new_medical_file.medical_file_id:08d}" # توليد رقم MRN القياسي
            self.db.flush()                                          # إرسال التعديل
            self.db.commit()                                         # تثبيت المعاملة

            return {                                                 # إرجاع نتيجة الإنشاء
                "message": "Patient created successfully",           # رسالة النجاح
                "UserId": new_user.UserId,                           # رقم المريض
                "record_num": new_medical_file.record_num,           # الرقم الطبي
            }
        except Exception:                                            # عند حدوث أي خطأ
            self.db.rollback()                                       # التراجع عن المعاملة
            raise                                                    # رفع الاستثناء

    def get_patients(self, current_user: User) -> List[PatientListResponse]: # دالة جلب مرضى العيادة
        """جلب قائمة المرضى المسجلين في المنشأة الحالية"""
        results = self.user_repo.get_patients_by_facility(current_user.FacilityId) # جلب المرضى حسب المنشأة
        return [
            PatientListResponse(
                UserId=r.UserId,                                     # رقم المريض
                UserFullName=r.UserFullName,                         # اسم المريض
                medical_file_id=r.medical_file_id,                   # رقم الملف الطبي
                record_num=r.record_num,                             # الرقم الطبي
                UserPhone=r.UserPhone,                               # هاتف المريض
                emergency_content_phone=r.emergency_content_phone,   # هاتف الطوارئ
                birth_date=r.birth_date,                             # تاريخ الميلاد
                gender=r.gender,                                     # الجنس
                status=r.status,                                     # حالة الملف
            )
            for r in results                                         # تحويل كل سجل
        ]

    def get_patient_by_id(self, user_id: int, current_user: User) -> PatientDetailResponse: # دالة جلب تفاصيل مريض
        """جلب بيانات مريض محدد مع التحقق من انتمائه للمنشأة الحالية"""
        user = self.user_repo.get_by_id(user_id)                     # جلب المستخدم
        if not user:                                                 # التحقق من وجوده
            raise HTTPException(status_code=404, detail="المستخدم غير موجود في النظام.") # خطأ 404

        membership = (
            self.user_repo.get_membership(user_id, current_user.FacilityId) # التحقق من عضوية المريض بالمنشأة
            if current_user.FacilityId is not None else None
        )
        if not membership:                                           # رفض الوصول إذا لم يكن بالمنشأة
            raise HTTPException(status_code=403, detail="ليس لديك صلاحية الوصول إلى هذا المريض.") # خطأ 403

        medical_file = self.medical_file_repo.get_by_user_id(user_id) # جلب الملف الطبي
        if not medical_file:                                         # التحقق من وجود الملف
            raise HTTPException(status_code=404, detail="الملف الطبي للمريض غير موجود.") # خطأ 404

        return PatientDetailResponse(                                # إرجاع التفاصيل الكاملة
            UserId=user.UserId,                                      # رقم المستخدم
            RoleId=membership.role_id,                               # دوره في المنشأة الحالية
            FacilityId=membership.facility_id,                       # رقم المنشأة الحالية
            UserFullName=user.UserFullName,                          # الاسم الكامل
            Username=user.Username,                                  # اسم المستخدم
            UserPhone=user.UserPhone or "",                          # رقم الهاتف
            UserEmail=user.UserEmail or "",                          # البريد الإلكتروني
            gender=user.gender,                                      # الجنس
            birth_date=user.birth_date,                              # تاريخ الميلاد
            UserAddress=user.UserAddress,                            # العنوان
            medical_file_id=medical_file.medical_file_id,            # رقم الملف الطبي
            record_num=medical_file.record_num,                      # الرقم الطبي
            emergency_content_phone=medical_file.emergency_content_phone, # هاتف الطوارئ
            status=medical_file.status,                              # حالة الملف
            groub_blood=medical_file.groub_blood,                    # فصيلة الدم
            smoking_status=medical_file.smoking_status,              # حالة التدخين
        )

    def update_patient(self, user_id: int, data: PatientUpdateRequest, current_user: User) -> PatientDetailResponse: # دالة تعديل مريض
        """تحديث بيانات المريض وملفه الطبي داخل المنشأة الحالية"""
        user = self.user_repo.get_by_id(user_id)                     # جلب المستخدم
        if not user:                                                 # التحقق من وجوده
            raise HTTPException(status_code=404, detail="المستخدم غير موجود في النظام.") # خطأ 404

        membership = (
            self.user_repo.get_membership(user_id, current_user.FacilityId) # التحقق من عضوية المريض بالمنشأة
            if current_user.FacilityId is not None else None
        )
        if not membership:                                           # رفض التعديل إذا كان خارج المنشأة
            raise HTTPException(status_code=403, detail="ليس لديك صلاحية تعديل هذا المريض.") # خطأ 403

        medical_file = self.medical_file_repo.get_by_user_id(user_id) # جلب الملف الطبي
        if not medical_file:                                         # التحقق من وجود الملف
            raise HTTPException(status_code=404, detail="الملف الطبي للمريض غير موجود.") # خطأ 404

        existing_user = self.user_repo.get_by_username(data.User.Username) # فحص تكرار اسم المستخدم
        if existing_user and existing_user.UserId != user_id:        # إذا كان محجوزاً لغيره
            raise DuplicateException("اسم المستخدم", data.User.Username) # إطلاق استثناء التكرار

        safe_user_data = data.User.model_copy(update={"RoleId": None}) # استبعاد RoleId من تعديل جدول Users

        try:                                                         # بدء محاولة التحديث
            self.user_repo.apply_updates(user, safe_user_data)       # تحديث بيانات المستخدم
            self.medical_file_repo.apply_updates(medical_file, data.MedicalFile) # تحديث بيانات الملف الطبي
            self.db.commit()                                         # تثبيت الحفظ
            self.db.refresh(user)                                    # تحديث كائن المستخدم
            self.db.refresh(medical_file)                            # تحديث كائن الملف الطبي
        except IntegrityError:                                       # عند تعارض التكرار
            self.db.rollback()                                       # التراجع
            raise HTTPException(status_code=409, detail="اسم المستخدم أو البريد الإلكتروني مستخدم مسبقاً.") # خطأ 409
        except HTTPException:                                        # إعادة تمرير استثناءات HTTP
            self.db.rollback()                                       # التراجع
            raise                                                    # رفع الاستثناء
        except Exception as error:                                   # عند أي خطأ غير متوقع
            self.db.rollback()                                       # التراجع
            raise InternalServerException("تعديل بيانات المريض", error) # خطأ خادم موحد

        return self.get_patient_by_id(user_id, current_user)         # إرجاع البيانات المحدثة