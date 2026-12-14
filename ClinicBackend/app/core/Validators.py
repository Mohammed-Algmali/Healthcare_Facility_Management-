import re
from decimal import Decimal, InvalidOperation
from typing import Annotated, Optional, Union
from pydantic import AfterValidator, BeforeValidator


def _empty_to_none(value):
    """تحويل القيم النصية الفارغة أو المكونة من مسافات إلى None."""
    if value is None:
        return None
    if isinstance(value, str):
        cleaned = value.strip()
        return cleaned if cleaned else None
    return value


class ClinicValidators:
    """
    كلاس مركزي للتحقق من صحة البيانات (نصوص وأرقام) في طبقة الـ Schemas.
    يوفر أنواع Annotated جاهزة للاستخدام مع Pydantic v2 مع رسائل خطأ عربية واضحة.
    """

    # =========================================================================
    # 1. قواعد النصوص (String Validators)
    # =========================================================================

    @staticmethod
    def required_text(
        min_len: int = 1,
        max_len: int = 100,
        field_name: str = "الحقل",
        letters_only: bool = False,
    ):
        """نص إلزامي مع قص المسافات والتحقق من الطول (واختيارياً أحرف فقط)."""
        def _validate(value) -> str:
            if value is None or not isinstance(value, str):
                raise ValueError(f"{field_name} مطلوب ويجب أن يكون نصاً.")
            cleaned = value.strip()
            if not cleaned:
                raise ValueError(f"{field_name} مطلوب ولا يمكن تركه فارغاً.")
            if len(cleaned) < min_len:
                raise ValueError(f"{field_name} يجب ألا يقل عن {min_len} أحرف.")
            if len(cleaned) > max_len:
                raise ValueError(f"{field_name} يجب ألا يتجاوز {max_len} حرفاً.")
            if letters_only and not re.match(r"^[^\W\d_]+(?:\s+[^\W\d_]+)*$", cleaned, re.UNICODE):
                raise ValueError(f"{field_name} يجب أن يحتوي على حروف ومسافات فقط.")
            return cleaned

        return Annotated[str, BeforeValidator(_validate)]

    @staticmethod
    def optional_text(
        max_len: int = 255,
        min_len: int = 0,
        field_name: str = "الحقل",
        letters_only: bool = False,
    ):
        """نص اختياري: يحوّل النص الفارغ إلى None، ويتحقق من الطول عند الإدخال."""
        def _validate(value) -> Optional[str]:
            cleaned = _empty_to_none(value)
            if cleaned is None:
                return None
            if not isinstance(cleaned, str):
                raise ValueError(f"{field_name} يجب أن يكون نصاً.")
            if min_len > 0 and len(cleaned) < min_len:
                raise ValueError(f"{field_name} يجب ألا يقل عن {min_len} أحرف.")
            if len(cleaned) > max_len:
                raise ValueError(f"{field_name} يجب ألا يتجاوز {max_len} حرفاً.")
            if letters_only and not re.match(r"^[^\W\d_]+(?:\s+[^\W\d_]+)*$", cleaned, re.UNICODE):
                raise ValueError(f"{field_name} يجب أن يحتوي على حروف ومسافات فقط.")
            return cleaned

        return Annotated[Optional[str], BeforeValidator(_validate)]

    @staticmethod
    def phone(
        required: bool = True,
        min_len: int = 9,
        max_len: int = 9,
        starts_with: Optional[str] = "7",
        allow_plus: bool = False,
        field_name: str = "رقم الهاتف",
    ):
        """
        التحقق من أرقام الهواتف:
        - للهواتف المحلية القياسية: 9 أرقام ويبدأ بـ 7.
        - لهواتف المنشآت/الأرضي: يمكن تمرير min_len=6, max_len=20, starts_with=None, allow_plus=True.
        """
        def _validate(value) -> Optional[str]:
            cleaned = _empty_to_none(value)
            if cleaned is None:
                if required:
                    raise ValueError(f"{field_name} مطلوب.")
                return None

            raw = str(cleaned).replace(" ", "").replace("-", "")
            pattern = r"^\+?[0-9]+$" if allow_plus else r"^[0-9]+$"
            if not re.match(pattern, raw):
                raise ValueError(f"{field_name} يجب أن يحتوي على أرقام فقط.")

            digits_count = len(raw.lstrip("+"))
            if min_len == max_len and digits_count != min_len:
                raise ValueError(f"{field_name} يجب أن يتكون من {min_len} أرقام بالضبط.")
            if digits_count < min_len or digits_count > max_len:
                raise ValueError(f"{field_name} يجب أن يكون بين {min_len} و {max_len} خانة.")

            if starts_with and not raw.startswith(starts_with):
                raise ValueError(f"{field_name} يجب أن يبدأ بالرقم {starts_with}.")
            return raw

        base_type = str if required else Optional[str]
        return Annotated[base_type, BeforeValidator(_validate)]

    @staticmethod
    def email(
        required: bool = True,
        max_len: int = 100,
        field_name: str = "البريد الإلكتروني",
    ):
        """التحقق من صيغة البريد الإلكتروني."""
        def _validate(value) -> Optional[str]:
            cleaned = _empty_to_none(value)
            if cleaned is None:
                if required:
                    raise ValueError(f"{field_name} مطلوب.")
                return None
            if not isinstance(cleaned, str):
                raise ValueError(f"{field_name} يجب أن يكون نصاً.")
            if len(cleaned) > max_len:
                raise ValueError(f"{field_name} يجب ألا يتجاوز {max_len} حرفاً.")
            if not re.match(r"^[^@\s]+@[^@\s]+\.[^@\s]+$", cleaned):
                raise ValueError(f"صيغة {field_name} غير صحيحة (مثال: name@example.com).")
            return cleaned.lower()

        base_type = str if required else Optional[str]
        return Annotated[base_type, BeforeValidator(_validate)]

    @staticmethod
    def username(
        required: bool = True,
        min_len: int = 4,
        max_len: int = 50,
        field_name: str = "اسم المستخدم",
    ):
        """التحقق من اسم المستخدم (يبدأ بحرف إنجليزي، بدون مسافات)."""
        def _validate(value) -> Optional[str]:
            cleaned = _empty_to_none(value)
            if cleaned is None:
                if required:
                    raise ValueError(f"{field_name} مطلوب.")
                return None
            if not isinstance(cleaned, str):
                raise ValueError(f"{field_name} يجب أن يكون نصاً.")
            if " " in cleaned:
                raise ValueError(f"{field_name} يجب ألا يحتوي على مسافات.")
            if len(cleaned) < min_len or len(cleaned) > max_len:
                raise ValueError(f"{field_name} يجب أن يكون بين {min_len} و {max_len} حرفاً.")
            if not re.match(r"^[a-zA-Z][a-zA-Z0-9_]*$", cleaned):
                raise ValueError(f"{field_name} يجب أن يبدأ بحرف إنجليزي ويحتوي حروفاً إنجليزية وأرقاماً و(_) فقط.")
            return cleaned.lower()

        base_type = str if required else Optional[str]
        return Annotated[base_type, BeforeValidator(_validate)]

    @staticmethod
    def password(
        min_len: int = 6,
        max_len: int = 50,
        field_name: str = "كلمة المرور",
    ):
        """التحقق من قوة كلمة المرور (طول مناسب، بدون مسافات، حرف إنجليزي ورقم)."""
        def _validate(value) -> str:
            if value is None or not isinstance(value, str) or not value.strip():
                raise ValueError(f"{field_name} مطلوبة ولا يمكن تركها فارغة.")
            if " " in value:
                raise ValueError(f"{field_name} يجب ألا تحتوي على مسافات.")
            if len(value) < min_len:
                raise ValueError(f"{field_name} ضعيفة (يجب ألا تقل عن {min_len} خانات).")
            if len(value) > max_len:
                raise ValueError(f"{field_name} طويلة جداً (الحد الأقصى {max_len} خانة).")
            if not re.search(r"[a-zA-Z]", value):
                raise ValueError(f"{field_name} يجب أن تحتوي على حرف إنجليزي واحد على الأقل.")
            if not re.search(r"[0-9]", value):
                raise ValueError(f"{field_name} يجب أن تحتوي على رقم واحد على الأقل.")
            return value

        return Annotated[str, BeforeValidator(_validate)]

    @staticmethod
    def website(
        required: bool = False,
        max_len: int = 100,
        field_name: str = "الموقع الإلكتروني",
    ):
        """التحقق من صيغة رابط الموقع الإلكتروني."""
        def _validate(value) -> Optional[str]:
            cleaned = _empty_to_none(value)
            if cleaned is None:
                if required:
                    raise ValueError(f"{field_name} مطلوب.")
                return None
            if not isinstance(cleaned, str):
                raise ValueError(f"{field_name} يجب أن يكون نصاً.")
            if len(cleaned) > max_len:
                raise ValueError(f"{field_name} يجب ألا يتجاوز {max_len} حرفاً.")
            if not re.match(r"^(https?://)?([a-zA-Z0-9-]+\.)+[a-zA-Z]{2,}(/.*)?$", cleaned):
                raise ValueError(f"صيغة {field_name} غير صحيحة.")
            return cleaned

        base_type = str if required else Optional[str]
        return Annotated[base_type, BeforeValidator(_validate)]

    # =========================================================================
    # 2. قواعد الأرقام (Number Validators: int / float / Decimal)
    # =========================================================================

    @staticmethod
    def int_range(
        min_val: Optional[int] = None,
        max_val: Optional[int] = None,
        required: bool = True,
        field_name: str = "الرقم",
    ):
        """التحقق من رقم صحيح ضمن نطاق محدد."""
        def _before(value):
            if value is None or (isinstance(value, str) and not value.strip()):
                if required:
                    raise ValueError(f"{field_name} مطلوب.")
                return None
            if isinstance(value, bool):
                raise ValueError(f"{field_name} يجب أن يكون رقماً صحيحاً.")
            return value

        def _after(value: Optional[int]) -> Optional[int]:
            if value is None:
                return None
            if min_val is not None and value < min_val:
                raise ValueError(f"{field_name} يجب أن يكون أكبر من أو يساوي {min_val}.")
            if max_val is not None and value > max_val:
                raise ValueError(f"{field_name} يجب أن يكون أصغر من أو يساوي {max_val}.")
            return value

        base_type = int if required else Optional[int]
        return Annotated[base_type, BeforeValidator(_before), AfterValidator(_after)]

    @staticmethod
    def positive_id(required: bool = True, field_name: str = "المعرّف"):
        """معرّف رقمي موجب (>= 1)."""
        return ClinicValidators.int_range(min_val=1, required=required, field_name=field_name)

    @staticmethod
    def float_range(
        min_val: Optional[float] = None,
        max_val: Optional[float] = None,
        required: bool = True,
        field_name: str = "القيمة",
    ):
        """التحقق من رقم عشري (float) ضمن نطاق محدد (مثل القياسات الحيوية)."""
        def _before(value):
            if value is None or (isinstance(value, str) and not value.strip()):
                if required:
                    raise ValueError(f"{field_name} مطلوبة.")
                return None
            if isinstance(value, bool):
                raise ValueError(f"{field_name} يجب أن تكون رقماً.")
            return value

        def _after(value: Optional[float]) -> Optional[float]:
            if value is None:
                return None
            if min_val is not None and value < min_val:
                raise ValueError(f"{field_name} يجب أن تكون أكبر من أو تساوي {min_val}.")
            if max_val is not None and value > max_val:
                raise ValueError(f"{field_name} يجب أن تكون أصغر من أو تساوي {max_val}.")
            return value

        base_type = float if required else Optional[float]
        return Annotated[base_type, BeforeValidator(_before), AfterValidator(_after)]

    @staticmethod
    def decimal_range(
        min_val: Optional[Union[Decimal, int, float, str]] = Decimal("0"),
        max_val: Optional[Union[Decimal, int, float, str]] = None,
        decimal_places: int = 2,
        required: bool = True,
        field_name: str = "المبلغ",
    ):
        """التحقق من المبالغ المالية والكميات العشرية الدقيقة (Decimal)."""
        min_dec = Decimal(str(min_val)) if min_val is not None else None
        max_dec = Decimal(str(max_val)) if max_val is not None else None

        def _before(value):
            if value is None or (isinstance(value, str) and not value.strip()):
                if required:
                    raise ValueError(f"{field_name} مطلوب.")
                return None
            if isinstance(value, bool):
                raise ValueError(f"{field_name} يجب أن يكون رقماً صحيحاً.")
            try:
                return Decimal(str(value))
            except (InvalidOperation, ValueError):
                raise ValueError(f"{field_name} يجب أن يكون رقماً صحيحاً.")

        def _after(value: Optional[Decimal]) -> Optional[Decimal]:
            if value is None:
                return None
            if min_dec is not None and value < min_dec:
                raise ValueError(f"{field_name} يجب أن يكون أكبر من أو يساوي {min_dec}.")
            if max_dec is not None and value > max_dec:
                raise ValueError(f"{field_name} يجب أن يكون أصغر من أو يساوي {max_dec}.")
            exp = value.as_tuple().exponent
            if isinstance(exp, int) and -exp > decimal_places:
                raise ValueError(f"{field_name} يجب ألا يتجاوز {decimal_places} خانات عشرية.")
            return value

        base_type = Decimal if required else Optional[Decimal]
        return Annotated[base_type, BeforeValidator(_before), AfterValidator(_after)]
