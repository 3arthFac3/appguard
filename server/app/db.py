"""SQLite база данни на AppGuard Console."""
import hashlib
import hmac
import json
import os
import secrets
import sqlite3
import threading
from datetime import datetime, timezone

DB_PATH = os.environ.get("APPGUARD_DB", os.path.join(os.path.dirname(__file__), "..", "data", "appguard.db"))

_local = threading.local()

SCHEMA = """
CREATE TABLE IF NOT EXISTS admins (
    id INTEGER PRIMARY KEY,
    username TEXT UNIQUE NOT NULL,
    password_hash TEXT NOT NULL,
    created_at TEXT NOT NULL
);
CREATE TABLE IF NOT EXISTS sessions (
    token_hash TEXT PRIMARY KEY,
    admin_id INTEGER NOT NULL,
    expires_at TEXT NOT NULL
);
-- Клиент = организация (училище, офис), на която поддържате компютрите
CREATE TABLE IF NOT EXISTS clients (
    id INTEGER PRIMARY KEY,
    name TEXT NOT NULL,
    enrollment_key TEXT UNIQUE NOT NULL,
    created_at TEXT NOT NULL
);
-- Група = напр. кабинет; всички компютри в групата получават една и съща политика
CREATE TABLE IF NOT EXISTS groups (
    id INTEGER PRIMARY KEY,
    client_id INTEGER NOT NULL REFERENCES clients(id) ON DELETE CASCADE,
    name TEXT NOT NULL,
    policy_json TEXT,
    policy_revision INTEGER NOT NULL DEFAULT 0,
    updated_at TEXT,
    UNIQUE(client_id, name)
);
CREATE TABLE IF NOT EXISTS devices (
    id TEXT PRIMARY KEY,
    client_id INTEGER NOT NULL REFERENCES clients(id) ON DELETE CASCADE,
    group_id INTEGER REFERENCES groups(id) ON DELETE SET NULL,
    computer TEXT,
    os_version TEXT,
    agent_version TEXT,
    token_hash TEXT NOT NULL,
    note TEXT,
    enrolled_at TEXT NOT NULL,
    last_seen TEXT,
    last_ip TEXT,
    local_revision INTEGER,
    server_revision INTEGER,
    enforce INTEGER,
    snapshot_json TEXT,
    snapshot_at TEXT
);
CREATE TABLE IF NOT EXISTS events (
    id INTEGER PRIMARY KEY,
    device_id TEXT NOT NULL REFERENCES devices(id) ON DELETE CASCADE,
    time TEXT,
    action TEXT,
    user TEXT,
    process_name TEXT,
    path TEXT,
    profile_id TEXT,
    profile_name TEXT,
    reason TEXT
);
CREATE INDEX IF NOT EXISTS ix_events_device_time ON events(device_id, time);
CREATE INDEX IF NOT EXISTS ix_events_time ON events(time);
CREATE TABLE IF NOT EXISTS commands (
    id INTEGER PRIMARY KEY,
    device_id TEXT NOT NULL REFERENCES devices(id) ON DELETE CASCADE,
    kind TEXT NOT NULL,
    payload TEXT,
    created_at TEXT NOT NULL,
    delivered_at TEXT
);
-- Учител = отделен вход, вижда и управлява само своя кабинет (група)
CREATE TABLE IF NOT EXISTS teachers (
    id INTEGER PRIMARY KEY,
    username TEXT UNIQUE NOT NULL,
    name TEXT,
    group_id INTEGER REFERENCES groups(id) ON DELETE CASCADE,
    password_hash TEXT NOT NULL,
    created_at TEXT NOT NULL
);
CREATE TABLE IF NOT EXISTS teacher_sessions (
    token_hash TEXT PRIMARY KEY,
    teacher_id INTEGER NOT NULL REFERENCES teachers(id) ON DELETE CASCADE,
    expires_at TEXT NOT NULL
);
CREATE TABLE IF NOT EXISTS counters (name TEXT PRIMARY KEY, value INTEGER NOT NULL);
"""


def now() -> str:
    return datetime.now(timezone.utc).isoformat()


def conn() -> sqlite3.Connection:
    c = getattr(_local, "conn", None)
    if c is None:
        os.makedirs(os.path.dirname(os.path.abspath(DB_PATH)), exist_ok=True)
        c = sqlite3.connect(DB_PATH, timeout=30, isolation_level=None)
        c.row_factory = sqlite3.Row
        c.execute("PRAGMA journal_mode=WAL")
        c.execute("PRAGMA foreign_keys=ON")
        _local.conn = c
    return c


def init() -> None:
    conn().executescript(SCHEMA)
    # Миграции за по-стари бази
    cols = {r["name"] for r in conn().execute("PRAGMA table_info(devices)")}
    for col, typ in (("info_json", "TEXT"), ("locked", "INTEGER"), ("license_status", "TEXT"), ("license_id", "TEXT"), ("license_days", "INTEGER"),
                     ("accounts_hash", "TEXT"), ("accounts_error", "TEXT")):
        if col not in cols:
            conn().execute(f"ALTER TABLE devices ADD COLUMN {col} {typ}")
    ccols = {r["name"] for r in conn().execute("PRAGMA table_info(clients)")}
    if "license_text" not in ccols:
        conn().execute("ALTER TABLE clients ADD COLUMN license_text TEXT")
    if "accounts_json" not in ccols:
        # Акаунтите в Windows на училището (ученик/учител) и паролите им - прилагат се на всички компютри
        conn().execute("ALTER TABLE clients ADD COLUMN accounts_json TEXT")
    ecols = {r["name"] for r in conn().execute("PRAGMA table_info(events)")}
    for col in ("url", "keyword", "text"):
        if col not in ecols:
            conn().execute(f"ALTER TABLE events ADD COLUMN {col} TEXT")
    conn().execute("CREATE INDEX IF NOT EXISTS ix_events_action_id ON events(action, id)")
    # Общи настройки на конзолата (ключ -> JSON), напр. фирмите за поддръжка
    conn().execute("CREATE TABLE IF NOT EXISTS settings (key TEXT PRIMARY KEY, value TEXT NOT NULL)")
    # Регистър на издадените лицензи
    conn().execute("""CREATE TABLE IF NOT EXISTS licenses (
        id TEXT PRIMARY KEY, client_id INTEGER, customer TEXT NOT NULL, max_devices INTEGER NOT NULL,
        issued TEXT NOT NULL, expires TEXT, license_text TEXT NOT NULL, issued_by TEXT, created_at TEXT NOT NULL)""")


def q(sql: str, *args):
    return conn().execute(sql, args).fetchall()


def q1(sql: str, *args):
    return conn().execute(sql, args).fetchone()


def ex(sql: str, *args) -> int:
    cur = conn().execute(sql, args)
    return cur.lastrowid


def next_revision() -> int:
    """Глобален растящ номер на версия на политиките."""
    c = conn()
    c.execute("INSERT INTO counters(name, value) VALUES('revision', 0) ON CONFLICT(name) DO NOTHING")
    c.execute("UPDATE counters SET value = value + 1 WHERE name = 'revision'")
    return c.execute("SELECT value FROM counters WHERE name = 'revision'").fetchone()[0]


# ---------------------------------------------------------------- пароли и токени
def hash_password(password: str) -> str:
    salt = secrets.token_bytes(16)
    dk = hashlib.scrypt(password.encode(), salt=salt, n=2**14, r=8, p=1, dklen=32)
    return "scrypt$" + salt.hex() + "$" + dk.hex()


def verify_password(password: str, stored: str) -> bool:
    try:
        _, salt, dk = stored.split("$")
        calc = hashlib.scrypt(password.encode(), salt=bytes.fromhex(salt), n=2**14, r=8, p=1, dklen=32)
        return hmac.compare_digest(calc.hex(), dk)
    except Exception:
        return False


def hash_token(token: str) -> str:
    return hashlib.sha256(token.encode()).hexdigest()


def new_token() -> str:
    return secrets.token_urlsafe(32)


def new_enrollment_key() -> str:
    # Лесен за диктуване ключ: XXXX-XXXX-XXXX-XXXX
    alphabet = "ABCDEFGHJKLMNPQRSTUVWXYZ23456789"
    raw = "".join(secrets.choice(alphabet) for _ in range(16))
    return "-".join(raw[i:i + 4] for i in range(0, 16, 4))


def ensure_admin() -> None:
    """При първо стартиране създава потребител admin със случайна парола (показва се в лога)."""
    if q1("SELECT 1 FROM admins"):
        return
    password = os.environ.get("APPGUARD_ADMIN_PASSWORD") or secrets.token_urlsafe(12)
    ex("INSERT INTO admins(username, password_hash, created_at) VALUES(?,?,?)", "admin", hash_password(password), now())
    print("=" * 60, flush=True)
    print(" AppGuard Console - първо стартиране", flush=True)
    print(" Потребител: admin", flush=True)
    if not os.environ.get("APPGUARD_ADMIN_PASSWORD"):
        print(f" Парола:     {password}", flush=True)
    print(" Сменете паролата след първия вход.", flush=True)
    print("=" * 60, flush=True)


def loads(s):
    return json.loads(s) if s else None
