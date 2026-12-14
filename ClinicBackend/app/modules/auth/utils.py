
from datetime import datetime, timedelta
from typing import Optional, Any, Dict
from jose import jwt, JWTError
import bcrypt

# ==============================================================================
# 1. إعدادات الأمان والتشفير (Security Configurations)
# ==============================================================================
SECRET_KEY = "CHANGE_THIS_TO_A_VERY_SECURE_RANDOM_SECRET_KEY_IN_PRODUCTION"
ALGORITHM = "HS256"
ACCESS_TOKEN_EXPIRE_MINUTES = 60*20


# ==============================================================================
# 2. دوال التشفير باستخدام bcrypt مباشرة (آمنة وبدون قيود passlib)
# ==============================================================================
def get_password_hash(password: str) -> str:
    """
    تشفير كلمة المرور وتحويلها إلى Hash عبر خوارزمية bcrypt
    """
    # تحويل النص إلى بايت واقتصاصه لأول 72 بايت كحد أقصى وفق معيار bcrypt
    pwd_bytes = password.encode("utf-8")[:72]
    # توليد الملح (Salt) العشوائي
    salt = bcrypt.gensalt()
    # تشفير الكلمة وإرجاعها كنص
    return bcrypt.hashpw(pwd_bytes, salt).decode("utf-8")


def verify_password(plain_password: str, hashed_password: str) -> bool:
    """
    مقارنة كلمة المرور المدخلة مع الهاش المخزن
    """
    pwd_bytes = plain_password.encode("utf-8")[:72]
    hashed_bytes = hashed_password.encode("utf-8")
    return bcrypt.checkpw(pwd_bytes, hashed_bytes)


# ==============================================================================
# 3. دوال الـ JWT (كما هي بدون تغيير)
# ==============================================================================
def create_access_token(data: Dict[str, Any], expires_delta: Optional[timedelta] = None) -> str:
    to_encode = data.copy()
    if expires_delta:
        expire = datetime.utcnow() + expires_delta
    else:
        expire = datetime.utcnow() + timedelta(minutes=ACCESS_TOKEN_EXPIRE_MINUTES)
    to_encode.update({"exp": expire})
    return jwt.encode(to_encode, SECRET_KEY, algorithm=ALGORITHM)


def decode_access_token(token: str) -> Optional[Dict[str, Any]]:
    try:
        return jwt.decode(token, SECRET_KEY, algorithms=[ALGORITHM])
    except JWTError:
        return None