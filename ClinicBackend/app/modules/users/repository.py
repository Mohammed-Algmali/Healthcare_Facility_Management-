from typing import Optional, Dict, Any, List                              # استيراد أنواع البيانات المساعدة
from sqlalchemy import select, and_, func                                  # استيراد select و and_ لبناء الاستعلامات
from sqlalchemy.orm import Session                                   # استيراد جلسة قاعدة البيانات
from app.core.BaseRepository import BaseRepository                   # استيراد المستودع الأساسي الموحد
from app.modules.users.models import Role, User, UserFacility        # استيراد موديلات الدور والمستخدم والعضوية
from app.modules.medical_records.models import MedicalFile           # استيراد موديل الملف الطبي
from app.modules.facilities.models import Facility                   # استيراد موديل المنشأة الطبية

PLATFORM_FACILITY_ID = 1                                             # معرف منشأة المنصة الرئيسية


class RoleRepository(BaseRepository[Role]):                          # مستودع جدول الأدوار
    """مستودع جدول الأدوار (tbRoles)"""

    def __init__(self, db: Session):                                 # مشيد المستودع
        super().__init__(Role, db)                                   # تمرير جدول Role وجلسة قاعدة البيانات

    def get_by_name(self,role_name: str,facility_id: int,) -> Optional[Role]:

        statement = select(Role).where(
            Role.RoleName == role_name,
            Role.FacilityId == facility_id,
        )

        return self.db.scalar(statement)
    

    def get_active_by_facility(
        self,
        facility_id: int,
    ) -> List[Role]:
        """
        جلب جميع الأدوار النشطة التابعة لمنشأة محددة فقط.

        تُستخدم لتعبئة قائمة الأدوار عند تسجيل موظف جديد،
        مع ضمان عدم عرض أدوار المنشآت الأخرى أو أدوار المنصة.
        """

        statement = (
            select(Role)
            .where(
                Role.FacilityId == facility_id,
                Role.RoleStatus == "Active",
            )
            .order_by(Role.RoleName.asc())
        )

        return list(self.db.scalars(statement).all())
    



    def get_all_by_facility(
        self,
        facility_id: int,
    ) -> List[Role]:
        """
        جلب جميع الأدوار التابعة لمنشأة محددة،
        سواء كانت نشطة أو متوقفة.
        تُستخدم في واجهة إدارة الأدوار.
        """

        statement = (
            select(Role)
            .where(
                Role.FacilityId == facility_id,
            )
            .order_by(Role.RoleName.asc())
        )

        return list(self.db.scalars(statement).all())

























class UserRepository(BaseRepository[User]):                          # مستودع جدول المستخدمين
    """مستودع جدول المستخدمين مع ربط المنشآت والأدوار عبر tbUserFacilities"""

    def __init__(self, db: Session):                                 # مشيد المستودع
        super().__init__(User, db)                                   # تمرير موديل User وجلسة قاعدة البيانات

    def create_manager_user(self, user_dict: Dict[str, Any]) -> User: # دالة إنشاء مستخدم ضمن معاملة مركبة
        """إنشاء حساب المستخدم وتوليد UserId في الذاكرة دون Commit نهائي"""
        return self.create_without_commit(user_dict)                 # تنفيذ add و flush فقط

    def get_by_username(self, user_name: str) -> Optional[User]:     # دالة البحث باسم المستخدم
        """البحث عن مستخدم بواسطة اسم الدخول"""
        statement = select(User).where(User.Username == user_name)   # استعلام التحقق من اسم المستخدم
        return self.db.scalar(statement)                             # إرجاع كائن المستخدم أو None

    def get_membership(self, user_id: int, facility_id: int) -> Optional[UserFacility]: # دالة جلب عضوية مستخدم في منشأة
        """التحقق من وجود عضوية نشطة للمستخدم داخل منشأة محددة"""
        statement = select(UserFacility).where(
            and_(
                UserFacility.user_id == user_id,                     # مطابقة رقم المستخدم
                UserFacility.facility_id == facility_id,             # مطابقة رقم المنشأة
                UserFacility.is_active == True,                      # العضوية نشطة فقط
            )
        )
        return self.db.scalar(statement)                             # إرجاع سجل العضوية أو None

    def get_patients_by_facility(self, facility_id: int):            # دالة جلب مرضى المنشأة
        """جلب جميع مرضى العيادة المرتبطين بها عبر tbUserFacilities مع ملفاتهم الطبية"""
        statement = (
            select(
                User.UserId,                                         # رقم المستخدم
                User.UserFullName,                                   # اسم المريض الكامل
                MedicalFile.medical_file_id,                         # رقم الملف الطبي
                MedicalFile.emergency_content_phone,                 # هاتف الطوارئ
                MedicalFile.record_num,                              # الرقم الطبي MRN
                User.UserPhone,                                      # رقم هاتف المريض
                User.birth_date,                                     # تاريخ الميلاد
                User.gender,                                         # الجنس
                MedicalFile.status,                                  # حالة الملف الطبي
            )
            .join(MedicalFile, MedicalFile.user_id == User.UserId)   # ربط المستخدم بملفه الطبي
            .join(UserFacility, UserFacility.user_id == User.UserId) # ربط المستخدم بجدول العضويات
            .where(
                UserFacility.facility_id == facility_id,             # حصر النتائج على المنشأة الحالية
                UserFacility.is_active == True,                      # العضوية نشطة
            )
            .order_by(User.UserId.desc())                            # ترتيب من الأحدث للأقدم
        )
        return self.db.execute(statement).all()                      # تنفيذ وإرجاع القائمة

    def get_all_users_with_details(self, facility_id: Optional[int] = None): # دالة جلب المستخدمين مع التفاصيل
        """جلب المستخدمين مع اسم المنشأة واسم الصلاحية عبر tbUserFacilities"""
        statement = (
            select(
                User.UserId,                                         # رقم المستخدم
                UserFacility.facility_id.label("FacilityId"),        # رقم المنشأة من جدول الربط
                Facility.FacilityName,                               # اسم المنشأة
                UserFacility.role_id.label("RoleId"),                # رقم الدور من جدول الربط
                Role.RoleName,                                       # اسم الصلاحية
                User.UserFullName,                                   # الاسم الكامل
                User.Username,                                       # اسم المستخدم
                User.UserEmail,                                      # البريد الإلكتروني
                User.UserPhone,                                      # رقم الهاتف
                User.gender,                                         # الجنس
                User.birth_date,                                     # تاريخ الميلاد
                User.UserAddress,                                    # العنوان
                User.UserStatus,                                     # حالة الحساب
                User.CreatedAt,                                      # تاريخ الإنشاء
            )
            .outerjoin(UserFacility, UserFacility.user_id == User.UserId) # ربط المستخدم بعضوياته
            .outerjoin(Facility, UserFacility.facility_id == Facility.FacilityId) # جلب اسم المنشأة
            .outerjoin(Role, UserFacility.role_id == Role.RoleId)    # جلب اسم الدور
        )

        if facility_id is not None:                                  # تطبيق عزل المنشآت لمديري العيادات
            statement = statement.where(UserFacility.facility_id == facility_id) # تصفية حسب المنشأة

        statement = statement.order_by(User.UserId.desc())           # ترتيب من الأحدث للأقدم
        return self.db.execute(statement).all()                      # إرجاع النتائج

    def get_user_with_details_by_id(self, user_id: int, facility_id: Optional[int] = None): # دالة جلب تفاصيل مستخدم واحد
        """جلب بيانات مستخدم واحد محدّد برقمه مع اسم المنشأة واسم الصلاحية"""
        statement = (
            select(
                User.UserId,                                         # رقم المستخدم
                UserFacility.facility_id.label("FacilityId"),        # رقم المنشأة من جدول الربط
                Facility.FacilityName,                               # اسم المنشأة
                UserFacility.role_id.label("RoleId"),                # رقم الدور من جدول الربط
                Role.RoleName,                                       # اسم الصلاحية
                User.UserFullName,                                   # الاسم الكامل
                User.Username,                                       # اسم المستخدم
                User.UserEmail,                                      # البريد الإلكتروني
                User.UserPhone,                                      # رقم الهاتف
                User.gender,                                         # الجنس
                User.birth_date,                                     # تاريخ الميلاد
                User.UserAddress,                                    # العنوان
                User.UserStatus,                                     # حالة الحساب
                User.CreatedAt,                                      # تاريخ الإنشاء
            )
            .outerjoin(UserFacility, UserFacility.user_id == User.UserId) # ربط المستخدم بعضويته
            .outerjoin(Facility, UserFacility.facility_id == Facility.FacilityId) # جلب اسم المنشأة
            .outerjoin(Role, UserFacility.role_id == Role.RoleId)    # جلب اسم الدور
            .where(User.UserId == user_id)                           # تحديد المستخدم المطلوب
        )
        if facility_id is not None:                                  # تصفية بالمنشأة إن مُررت
            statement = statement.where(UserFacility.facility_id == facility_id) # مطابقة المنشأة
        return self.db.execute(statement).first()                    # إرجاع السجل الأول



        #\\\\\\\\\\\\\\\\\\\\\\\\\\\\\\\\\\\\\\\\\\\\\\\\\\\\\\\\\\\\\\\\\\\\\\\\\\\\
    

    def get_by_email(self, email: str) -> Optional[User]:
        """
        البحث عن مستخدم بواسطة البريد الإلكتروني.

        تتم المقارنة دون التأثر بحالة الأحرف،
        مع تجاهل المسافات الزائدة في بداية البريد ونهايته.
        """

        # تنظيف البريد الإلكتروني وتوحيد حالة الأحرف
        normalized_email = email.strip().lower()

        # البحث عن البريد الإلكتروني في جميع المستخدمين
        statement = select(User).where(
            func.lower(func.trim(User.UserEmail)) == normalized_email
        )

        # إرجاع المستخدم إذا كان البريد مستخدماً، وإلا None
        return self.db.scalar(statement)

    def get_by_phone(self, phone: str) -> Optional[User]:
        """
        البحث عن مستخدم بواسطة رقم الهاتف.

        تتم المقارنة بعد تجاهل المسافات الزائدة
        في بداية الرقم ونهايته.
        """

        # تنظيف رقم الهاتف
        normalized_phone = phone.strip()

        # البحث عن رقم الهاتف في جميع المستخدمين
        statement = select(User).where(
            func.trim(User.UserPhone) == normalized_phone
        )

        # إرجاع المستخدم إذا كان الرقم مستخدماً، وإلا None
        return self.db.scalar(statement)