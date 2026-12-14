# system_core/base_repository.py
from typing import Any, Dict, Generic, List, Optional, Type, TypeVar
from sqlalchemy import select, or_, func, desc
from sqlalchemy.orm import Session
from app.core.database import Base
from pydantic import BaseModel
# تعريف متغير نوع عام (Generic TypeVar) يمثل أي جدول من جداول قاعدة البيانات
ModelType = TypeVar("ModelType", bound=Base)


class BaseRepository(Generic[ModelType]):
  """كلاس الأب العام لجميع المستودعات في المنظومة الطبية:

  يرثه أي مستودع (مرضى، أطباء، منشآت، أدوار...) ليوفر له العمليات الأساسية
  تلقائياً دون تكرار.
  """

  # -------------------------------------------------------------------------
  # دالة البناء (Constructor)
  # -------------------------------------------------------------------------
  def __init__(self, model: Type[ModelType], db: Session):
    self.model = model
    # نوع الجدول المحدد الذي سيعمل عليه المستودع الابن (مثل: جدول Role أو جدول Facility)

    self.db = db
    # جلسة الاتصال بقاعدة البيانات المشتركة بين كل دوال الكلاس

  # =========================================================================
  # 1. دالة البحث برقم المعرّف (get_by_id)
  #
  # • الوظيفة: البحث عن سجل محدد بواسطة المفتاح الأساسي (Primary Key).
  # • متى تستخدمها؟
  #   - عند تعديل أي عنصر (للتأكد من وجوده قبل التعديل).
  #   - عند عرض شاشة تفاصيل مريض أو دور محدد.
  #   - عند ربط الجداول ببعضها (مثال: التأكد من وجود الدور برقم RoleId قبل ربطه بمستخدم).
  # • مثال عملي:
  #   role = repo.get_by_id(1)
  # =========================================================================
  def get_by_id(self, id: Any) -> Optional[ModelType]:
    return self.db.get(self.model, id)
    # ترجع كائن السجل إذا وُجد، أو ترجع None إذا كان الرقم غير موجود في الجدول

  # =========================================================================
  # 2. دالة جلب جميع السجلات (get_all)
  #
  # • الوظيفة: جلب قائمة السجلات المخزنة مع تقسيمها لصفحات (Pagination).
  # • متى تستخدمها؟
  #   - عند عرض الجداول الطويلة في الشاشات (مثل: جدول المرضى، جدول الفواتير).
  #   - عند ملء القوائم المنسدلة (Dropdowns) في شاشات الإدخال.
  # • مثال عملي:
  #   all_roles = repo.get_all(skip=0, limit=20)
  # =========================================================================
  def get_all(self, skip: int = 0, limit: int = 100) -> List[ModelType]:
    statement = select(self.model).offset(skip).limit(limit)
    # صياغة الاستعلام: SELECT * FROM table OFFSET skip LIMIT limit

    return list(self.db.scalars(statement).all())
    # تنفيذ الاستعلام وإرجاع قائمة بالكائنات المحفوظة

  # =========================================================================
  # 3. دالة الإنشاء الفردي المباشر (create)
  #
  # • الوظيفة: إضافة وحفظ سجل جديد نهائياً في قاعدة البيانات مع تثبيت (Commit) فوري.
  # • متى تستخدمها؟
  #   - في العمليات البسيطة المستقلة (التي لا تحتاج لإنشاء جداول أخرى في نفس اللحظة).
  # • مثال عملي:
  #   إضافة دور وظيفي جديد (Role)، أو إضافة دواء جديد لدليل الأدوية، أو إنشاء قسم طبي جديد.
  # =========================================================================
  def create(self, obj_data: Dict[str, Any]) -> ModelType:
    db_obj = self.model(**obj_data)
    # تفريغ مفاتيح وقيم القاموس مباشرة داخل أعمدة الجدول

    self.db.add(db_obj)
    # وضع الكائن في قائمة الانتظار (Staging)

    self.db.commit()
    # تثبيت العملية فوراً في قاعدة البيانات

    self.db.refresh(db_obj)
    # قراءة السجل مجدداً لتحديث المعرف الأساسي وتواريخ الإنشاء التلقائية

    return db_obj
    # إرجاع الكائن المكتمل بعد حفظه

  # =========================================================================
  # 4. دالة الإنشاء بدون تثبيت (create_without_commit)
  #
  # • الوظيفة: إنشاء السجل وتوليد معرّفه (ID) فوراً دون تنفيذ Commit نهائي.
  # • متى تستخدمها؟ [دالة جوهرية للعمليات المركبة Transactions]
  #   - عندما تحتاج لإنشاء أكثر من جدول مترابط في نفس اللحظة، وتحتاج لـ ID الأول
  #     لربطه بالثاني قبل إغلاق العملية.
  # • مثال عملي:
  #   تسجيل منشأة جديدة؛ ننشئ المستخدم أولاً بهذه الدالة لنحصل على UserId فوراً،
  #   ثم نربطه بالمنشأة، وننشئ الفرع، وفي الأخير ننفذ أمر commit() واحد للجميع.
  # =========================================================================
  def create_without_commit(self, obj_data: Dict[str, Any]) -> ModelType:
    db_obj = self.model(**obj_data)
    # تجهيز الكائن في الذاكرة

    self.db.add(db_obj)
    # وضعه في جلسة الحفظ

    self.db.flush()
    # توليد المفتاح الأساسي (ID) فوراً في الذاكرة مع بقاء المعاملة مفتوحة دون حفظ نهائي

    return db_obj
    # إرجاع الكائن ومعه رقمه التعريفي الجديد لاستخدامه في الجداول التالية

  # =========================================================================
  # 5. دالة التعديل والتحديث (update)
  #
  # • الوظيفة: استبدال وتحديث الحقول المعدلة لسجل موجود وحفظها نهائياً.
  # • متى تستخدمها؟
  #   - في كل مسارات التعديل (مسارات PUT و PATCH في الـ API).
  # • مثال عملي:
  #   تعديل رقم هاتف مريض، تعديل وصف دور وظيفي، أو تعديل سعر فحص في المختبر.
  # =========================================================================
  def update(
      self, db_obj: ModelType, update_data: Dict[str, Any]
  ) -> ModelType:
    for key, value in update_data.items():
      setattr(db_obj, key, value)
    # تعديل القيم الجديدة ديناميكياً على الكائن

    self.db.commit()
    # تثبيت التعديلات في قاعدة البيانات

    self.db.refresh(db_obj)
    # تحديث الكائن ليعكس أحدث بيانات من القاعدة

    return db_obj
    # إرجاع الكائن المحدث




    # =========================================================================
  # 6. دالة تحديث البيانات في الذاكرة دون Commit
  # =========================================================================
  def apply_updates(self, db_obj: ModelType, schema_data: BaseModel) -> ModelType:
        update_dict = (
            schema_data.model_dump(exclude_unset=True)
            if hasattr(schema_data, "model_dump")
            else schema_data.dict(exclude_unset=True)
        )
        for field, value in update_dict.items():
            if hasattr(db_obj, field):
                setattr(db_obj, field, value)
        return db_obj


  # =========================================================================
  # 7. دالة التثبيت اليدوي المشترك (commit)
  #
  # • الوظيفة: حفظ وتثبيت كافة العمليات المفتوحة في الجلسة دفعة واحدة.
  # • متى تستخدمها؟
  #   - في طبقة الـ Service عند انتهاء كل خطوات العملية المركبة بنجاح.
  # • مثال عملي:
  #   بعد الانتهاء من إنشاء المدير والمنشأة والفرع معاً عبر دالة create_without_commit.
  # =========================================================================
  def commit(self):
    self.db.commit()

  # =========================================================================
  # 8. دالة التراجع الفوري (rollback)
  #
  # • الوظيفة: إلغاء ومسح كل التغييرات المؤقتة التي تمت في الجلسة وإعادة القاعدة لما كانت عليه.
  # • متى تستخدمها؟
  #   - داخل كتلة except في طبقة الـ Service عند حدوث أي خطأ في أي خطوة لحماية البيانات.
  # • مثال عملي:
  #   إذا فشل إنشاء المنشأة بعد إنشاء حساب المدير، ننفذ rollback فوراً لإلغاء المدير أيضاً.
  # =========================================================================
  def rollback(self):
    self.db.rollback()

  # =========================================================================
  # 9. دالة التحديث في الذاكرة (refresh)
  #
  # • الوظيفة: إعادة تحميل ومزامنة بيانات كائن معين من قاعدة البيانات بعد الـ Commit اليدوي.
  # • متى تستخدمها؟
  #   - بعد استدعاء دالة commit() اليدوية لقراءة المعرفات النهائية للكائن قبل إرجاعه للواجهة.
  # =========================================================================
  def refresh(self, instance: ModelType):
    self.db.refresh(instance)

  def flush(self):
        """تفريغ التغييرات إلى قاعدة البيانات وتوليد المعرفات الأولية بدون إنهاء المعاملة"""
        self.db.flush()


   # =========================================================================
  # 10. دالة البحث النصي الموحد (apply_text_search)
  #
  # • الوظيفة: إضافة شرط "يحتوي النص" على الأعمدة الممررة (ILIKE %term%) —
  #   كانت الكتلة نفسها منسوخة ثلاث مرات (قائمة المرضى، المتاحون للربط،
  #   قائمة الموظفين) بنفس أعمدة جدول Users.
  # • النص الفارغ أو None = بلا فلترة (يعيد الاستعلام كما هو).
  # • مثال عملي:
  #     query = repo.apply_text_search(query, search,
  #                                    User.UserFullName, User.Username,
  #                                    User.UserPhone, User.UserEmail)
  # =========================================================================
  def apply_text_search(self, query, term, *columns):
    term = (term or "").strip()
    if not term:
      return query
      # لا نص بحث → لا شرط إضافي

    like = f"%{term}%"
    return query.filter(or_(*[column.ilike(like) for column in columns]))
    # شرط واحد يجمع الأعمدة بـ OR — يكفي أن يطابق البحث أي عمود منها

  # =========================================================================
  # 11. دالة الصفحات الموحدة (paginate)
  #
  # • الوظيفة: عدّ النتائج الكلي ثم قطع الصفحة المطلوبة مع الترتيب التنازلي
  #   — كانت البنية (count ثم order_by ثم offset/limit وإرجاع ثنائية)
  #   منسوخة في مستودعي المرضى والموظفين.
  # • تُرجع (العناصر, العدد الكلي) حتى تعرض الواجهة عداد النتائج.
  # • مثال عملي:
  #     items, total = repo.paginate(query, skip, limit, order_by=Plan.PlanId.desc())
  # =========================================================================
  def paginate(self, query, skip: int = 0, limit: int = 100, order_by=None):
    total = query.count()
    # العدد الكلي قبل القطع — لحساب عدد الصفحات في الواجهة

    if order_by is not None:
      query = query.order_by(order_by)
      # الترتيب قبل القطع (إلزامي لاستقرار الصفحات بين الطلبات)

    items = query.offset(skip).limit(limit).all()
    return items, total

  
  def search_and_paginate(
        self,
        search_term: Optional[str] = None,
        search_columns: Optional[list[Any]] = None,   # الأعمدة التي نبحث فيها بالنص (ILIKE)
        filters: Optional[dict[Any, Any]] = None,     # فلاتر التطابق الدقيق (الحالة، النوع، المنشأة...)
        order_by_col: Optional[Any] = None,           # عمود الترتيب التنازلي
        skip: int = 0,
        limit: int = 20
    ):
        """
        دالة بحث وفلترة وترقيم موحدة صالحة لجميع جداول النظام
        """
        query = select(self.model)

        # 1. البحث النصي المرن (ILIKE) في أي عدد من الأعمدة تحدده
        if search_term and search_term.strip() and search_columns:
            term = f"%{search_term.strip()}%"
            query = query.where(or_(*[col.ilike(term) for col in search_columns]))

        # 2. تطبيق الفلاتر الاختيارية تلقائياً (يتجاهل أي فلتر فارغ أو None)
        if filters:
            for col, value in filters.items():
                if value is not None and value != "":
                    query = query.where(col == value)

        # 3. حساب العدد الإجمالي قبل تقطيع الصفحات
        total_count = self.db.execute(
            select(func.count()).select_from(query.subquery())
        ).scalar() or 0

        # 4. الترتيب والتقطيع (Pagination)
        if order_by_col is not None:
            query = query.order_by(desc(order_by_col))

        items = self.db.execute(query.offset(skip).limit(limit)).scalars().all()
        return items, total_count