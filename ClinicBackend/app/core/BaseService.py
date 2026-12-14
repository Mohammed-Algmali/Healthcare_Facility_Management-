
# استيراد نوع جلسة قاعدة البيانات
from sqlalchemy.orm import Session
from typing import Any, Callable, Optional
from fastapi import HTTPException

# استيراد الاستثناء الموحد لأخطاء العمليات الداخلية
from app.core.exceptions import (
    InternalServerException,
    DuplicateException,
    NotFoundException,
    BusinessRuleException,
    AppException,
)



class BaseService:
    """
    الكلاس الأساسي لجميع خدمات النظام.

    يحتوي على الوظائف المشتركة التي تحتاجها طبقة الخدمات،
    حتى لا نكرر منطق إدارة المعاملات في كل خدمة.
    """

    def __init__(self, db: Session) -> None:
        """
        تهيئة الخدمة واستقبال جلسة قاعدة البيانات.

        Args:
            db: جلسة الاتصال بقاعدة البيانات.
        """

        # حفظ جلسة قاعدة البيانات لاستخدامها في الخدمات الفرعية
        self.db = db

    def commit_changes(self, operation_name: str) -> None:
        """
        حفظ التغييرات في قاعدة البيانات.

        عند حدوث خطأ:
        1. التراجع عن التغييرات.
        2. إعادة رفع الاستثناءات المعروفة دون تغيير.
        3. تحويل أخطاء الحفظ غير المتوقعة إلى استثناء موحد.
        """

        try:
            # تثبيت جميع التغييرات في قاعدة البيانات
            self.db.commit()

        except Exception as error:
            # التراجع عن التغييرات عند فشل الحفظ
            self.rollback_changes()

            # الحفاظ على استثناءات النظام وFastAPI
            if isinstance(error, (AppException, HTTPException)):
                raise

            # تحويل أخطاء قاعدة البيانات غير المتوقعة
            raise InternalServerException(operation_name, error)

    def rollback_changes(self) -> None:
        """
        التراجع عن التغييرات غير المحفوظة في قاعدة البيانات.
        تستخدم عند فشل عملية تتكون من عدة خطوات.
        """

        self.db.rollback()

 #\\\\\\\\\\\\\\\\\\\\\\\\\\\\\\\\\\\\\\\\\\\\\\\\\\\\\\\\\\\\\\\\\\\\\\\\\\\\\\\\\\\\\\\\\\\\\\\\\\

    def ensure_unique(
        self,
        finder: Callable[[Any], Any],
        value: Any,
        resource_name: str
    ) -> None:
        """
        التحقق من عدم وجود سجل مكرر.

        Args:
            finder: دالة البحث عن السجل باستخدام القيمة المحددة.
            value: القيمة المراد التحقق من عدم تكرارها.
            resource_name: اسم العنصر الذي نتحقق من تكراره.
        """

        # البحث عن سجل يحمل القيمة المحددة
        existing_record = finder(value)

        # إذا وجدنا سجلاً، نرفع استثناء التكرار الموحد
        if existing_record is not None:
            raise DuplicateException(resource_name, value)

    

    def ensure_exists(
        self,
        finder: Callable[[Any], Any],
        identifier: Any,
        resource_name: str
    ) -> Any:
        """
        التحقق من وجود سجل في قاعدة البيانات.

        Args:
            finder: دالة البحث عن السجل.
            identifier: القيمة المستخدمة في البحث.
            resource_name: اسم العنصر الذي نبحث عنه.

        Returns:
            السجل الذي تم العثور عليه.
        """

        # البحث عن السجل باستخدام الدالة المرسلة
        existing_record = finder(identifier)

        # إذا لم نجد السجل، نرفع استثناء عدم الوجود
        if existing_record is None:
            raise NotFoundException(resource_name, identifier)

        # إرجاع السجل لاستخدامه في بقية العملية
        return existing_record



    


    def ensure_condition(
        self,
        condition_met: bool,
        message: str
    ) -> None:
        """
        التحقق من تحقق شرط من شروط العمل.

        Args:
            condition_met: نتيجة الشرط (True أو False).
            message: رسالة الخطأ عند عدم تحقق الشرط.
        """

        # إذا لم يتحقق الشرط، نرفع استثناء قاعدة العمل
        if not condition_met:
            raise BusinessRuleException(message)


    def run_in_transaction(
        self,
        operation: Callable[[], Any],
        operation_name: str
    ) -> Any:
        """
        إدارة تنفيذ عملية متكاملة داخل معاملة واحدة.

        عند النجاح:
        1. تنفيذ جميع خطوات العملية.
        2. حفظ التغييرات في قاعدة البيانات.
        3. إرجاع نتيجة العملية.

        عند الفشل:
        1. التراجع عن التغييرات إذا فشلت العملية.
        2. إعادة رفع الاستثناءات المعروفة كما هي.
        3. تحويل الأخطاء غير المتوقعة إلى استثناء موحد.
        """

        try:
            # تنفيذ جميع خطوات العملية
            result = operation()

        except Exception as error:
            # التراجع عن التغييرات عند فشل تنفيذ العملية
            self.rollback_changes()

            # إعادة رفع استثناءات النظام المعروفة دون تغيير
            if isinstance(error, (AppException, HTTPException)):
                raise

            # تحويل الأخطاء غير المتوقعة إلى استثناء موحد
            raise InternalServerException(operation_name, error)

        # حفظ التغييرات بعد نجاح تنفيذ جميع الخطوات
        self.commit_changes(operation_name)

        # إرجاع نتيجة العملية
        return result

    
    def apply_patch(
        self,
        db_obj: Any,
        schema_data: Any,
        repo: Any,
        validate: Optional[Callable[[Any, Any], None]] = None
    ) -> Any:
        """
        تطبيق تحديث جزئي على سجل موجود.

        عند وجود دالة تحقق:
        1. تنفيذ التحققات قبل تعديل السجل.
        2. إيقاف التحديث إذا فشل أي تحقق.

        عند نجاح التحققات:
        3. تفويض تطبيق البيانات إلى Repository.

        Args:
            db_obj: السجل المراد تحديثه.
            schema_data: بيانات التحديث الجزئي.
            repo: مستودع البيانات المسؤول عن التحديث.
            validate: دالة اختيارية للتحقق من شروط التحديث.

        Returns:
            السجل بعد تطبيق التحديث.
        """

        # تنفيذ التحققات الخاصة بعملية التحديث عند توفيرها
        if validate is not None:
            validate(db_obj, schema_data)

        # تفويض تطبيق البيانات إلى Repository
        updated_obj = repo.apply_updates(db_obj, schema_data)

        # إرجاع السجل بعد تطبيق التحديث
        return updated_obj
    