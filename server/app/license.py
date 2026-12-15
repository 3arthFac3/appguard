"""Проверка на лицензите на AppGuard (същият формат като в клиента - src/Core/License.cs).

Лиценз = "AGL1." + base64url(JSON) + "." + base64url(RSA-SHA256 подпис върху първите две части).
Проверката ползва публичния ключ (license_public.xml). Издаването (sign/issue) изисква тайния ключ -
файлът от APPGUARD_LICENSE_KEY (по подразбиране data/license-private.xml). Ако го няма, конзолата само проверява.
"""
import base64
import datetime
import hashlib
import json
import os
import re
import xml.etree.ElementTree as ET

PREFIX = "AGL1"
GRACE_DAYS = 14
_SHA256_DIGESTINFO = bytes.fromhex("3031300d060960864801650304020105000420")
_KEY_FILE = os.path.join(os.path.dirname(__file__), "license_public.xml")
_key = None


def _b64url(s: str) -> bytes:
    return base64.urlsafe_b64decode(s + "=" * (-len(s) % 4))


def _public_key():
    global _key
    if _key is None:
        root = ET.parse(_KEY_FILE).getroot()
        n = int.from_bytes(base64.b64decode(root.findtext("Modulus")), "big")
        e = int.from_bytes(base64.b64decode(root.findtext("Exponent")), "big")
        _key = (n, e)
    return _key


def normalize(text) -> str:
    return re.sub(r"\s+", "", str(text or ""))


def verify(text):
    """Връща съдържанието на лиценза (dict) или хвърля ValueError с причината."""
    text = normalize(text)
    parts = text.split(".")
    if len(parts) != 3 or parts[0] != PREFIX:
        raise ValueError("format")
    try:
        sig = _b64url(parts[2])
        payload = json.loads(_b64url(parts[1]).decode("utf-8"))
    except Exception:
        raise ValueError("format")
    n, e = _public_key()
    k = (n.bit_length() + 7) // 8
    if len(sig) != k:
        raise ValueError("signature")
    em = pow(int.from_bytes(sig, "big"), e, n).to_bytes(k, "big")
    digest = hashlib.sha256((parts[0] + "." + parts[1]).encode("ascii")).digest()
    t = _SHA256_DIGESTINFO + digest
    expected = b"\x00\x01" + b"\xff" * (k - len(t) - 3) + b"\x00" + t
    if em != expected:
        raise ValueError("signature")
    if not isinstance(payload, dict) or not payload.get("Id"):
        raise ValueError("content")
    return payload


def status(info, today=None):
    """Licensed / Grace / Expired и оставащи дни (-1 = безсрочен)."""
    today = today or datetime.date.today()
    exp = (info or {}).get("Expires") or ""
    if not exp:
        return "Licensed", -1
    try:
        d = datetime.date.fromisoformat(exp)
    except ValueError:
        return "Licensed", -1
    left = (d - today).days
    if left >= 0:
        return "Licensed", left
    if left >= -GRACE_DAYS:
        return "Grace", GRACE_DAYS + left
    return "Expired", 0


def describe(text):
    """Информация за конзолата; None ако няма лиценз."""
    if not text:
        return None
    try:
        info = verify(text)
    except ValueError as e:
        return {"valid": False, "error": str(e)}
    st, left = status(info)
    return {"valid": True, "status": st, "days_left": left, **info}


# ------------------------------------------------------------------ издаване
_PRIV_FILE = os.environ.get("APPGUARD_LICENSE_KEY",
                            os.path.join(os.path.dirname(__file__), "..", "data", "license-private.xml"))


def _b64url_enc(b: bytes) -> str:
    return base64.urlsafe_b64encode(b).decode("ascii").rstrip("=")


def _private_key():
    """(n, d, p, q, dp, dq, qinv) или None, ако тайният ключ не е наличен или не съвпада с публичния."""
    try:
        root = ET.parse(_PRIV_FILE).getroot()
    except (OSError, ET.ParseError):
        return None
    def num(tag):
        v = root.findtext(tag)
        return int.from_bytes(base64.b64decode(v), "big") if v else None
    k = tuple(num(t) for t in ("Modulus", "D", "P", "Q", "DP", "DQ", "InverseQ"))
    if None in k or k[0] != _public_key()[0]:
        return None
    return k


def can_issue() -> bool:
    return _private_key() is not None


def sign(payload: dict) -> str:
    key = _private_key()
    if key is None:
        raise RuntimeError("no private key")
    n, d, p, q, dp, dq, qinv = key
    body = PREFIX + "." + _b64url_enc(json.dumps(payload, ensure_ascii=False, separators=(",", ":")).encode("utf-8"))
    k = (n.bit_length() + 7) // 8
    t = _SHA256_DIGESTINFO + hashlib.sha256(body.encode("ascii")).digest()
    m = int.from_bytes(b"\x00\x01" + b"\xff" * (k - len(t) - 3) + b"\x00" + t, "big")
    # CRT - бързо подписване
    s1, s2 = pow(m, dp, p), pow(m, dq, q)
    sig = (s2 + q * ((qinv * (s1 - s2)) % p)) % n
    text = body + "." + _b64url_enc(sig.to_bytes(k, "big"))
    verify(text)  # самопроверка
    return text
