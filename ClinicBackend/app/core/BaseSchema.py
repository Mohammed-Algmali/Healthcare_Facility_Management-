from typing import Generic, List, Optional, TypeVar
from pydantic import BaseModel, ConfigDict

SchemaType = TypeVar("SchemaType")


class BaseSchema(BaseModel):
    """
    المخطط الأب لجميع طلبات الإدخال والتعديل (Input Schemas).
    - يقص المسافات الزائدة تلقائياً من بداية ونهاية النصوص.
    - يسمح بالتمرير عبر الاسم البرمجي أو الاسم المستعار (alias).
    """
    model_config = ConfigDict(
        str_strip_whitespace=True,
        populate_by_name=True,
    )


class BaseResponseSchema(BaseModel):
    """
    المخطط الأب لجميع استجابات العرض (Response Schemas).
    - يفعّل القراءة المباشرة من كائنات SQLAlchemy (from_attributes=True).
    """
    model_config = ConfigDict(
        from_attributes=True,
        populate_by_name=True,
    )


class PagedResponse(BaseResponseSchema, Generic[SchemaType]):
    """
    نموذج موحد لاستجابات البحث والترقيم (Pagination)،
    متوافق مع PagedResponseModel<T> في واجهة ClinicDesktop.
    """
    total: int
    page: int
    page_size: int
    data: List[SchemaType]


class MessageResponse(BaseResponseSchema):
    """نموذج استجابة موحد للعمليات البسيطة التي تعيد رسالة نجاح."""
    success: bool = True
    message: str
    id: Optional[int] = None


class StatusUpdateSchema(BaseSchema):
    """نموذج موحد لطلبات تغيير الحالة مع سبب اختياري."""
    status: str
    reason: Optional[str] = None
