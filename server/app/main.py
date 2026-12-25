"""EduSafe Console - сървър за отдалечено управление.
© NV Technology LTD & TSN

Компютрите (клиентите) се свързват само навън, към този сървър, по HTTPS.
Не е нужно да се отварят портове в училищата/офисите.
Командите стигат почти мигновено чрез "long polling": всеки компютър държи
отворена заявка /commands, на която сървърът отговаря щом има нещо за него.
"""
import asyncio
import base64
import hashlib
import json
import os
import re
import time
from datetime import date as _date, datetime, timedelta, timezone

from fastapi import Depends, FastAPI, Header, HTTPException, Request
from fastapi.responses import FileResponse, JSONResponse, Response
from fastapi.staticfiles import StaticFiles

from . import db
from .policy import default_policy, from_snapshot, rule, sanitize

LONGPOLL_SECONDS = int(os.environ.get("APPGUARD_LONGPOLL", "50"))
ONLINE_SECONDS = 150
TRUST_PROXY = os.environ.get("APPGUARD_TRUST_PROXY", "1") == "1"
STATIC = os.path.join(os.path.dirname(__file__), "static")

from . import VERSION
from . import license as lic

app = FastAPI(title="EduSafe Console", version=VERSION, docs_url=None, redoc_url=None)
waiters: dict[str, asyncio.Event] = {}
login_failures: dict[str, list[float]] = {}
# Жив екран (в паметта, не в базата - кадрите са мимолетни):
screen_frames: dict[str, tuple[float, bytes]] = {}  # device_id -> (момент, JPEG)
screen_viewers: dict[str, float] = {}               # device_id -> докога учителят гледа (epoch)
SCREEN_VIEW_TTL = 12       # секунди след последната заявка на конзолата
SCREEN_FRAME_FRESH = 15    # по-стар кадър не се показва
SCREEN_MAX_BYTES = 2_000_000


@app.on_event("startup")
def startup():
    db.init()
    db.ensure_admin()


def client_ip(request: Request) -> str:
    if TRUST_PROXY:
        cf = request.headers.get("cf-connecting-ip")  # Cloudflare Tunnel
        if cf:
            return cf.strip()
        fwd = request.headers.get("x-forwarded-for")
        if fwd:
            return fwd.split(",")[0].strip()
    return request.client.host if request.client else ""


# Команди към компютрите и как се проверява параметърът им
COMMANDS = {
    "sync": None,          # изтегли политиката сега
    "message": "text",     # съобщение до потребителите
    "lock": "text?",       # заключи екрана (текстът е по желание)
    "unlock": None,        # отключи
    "lockscreen": None,    # заключи Windows сесията (Win+L)
    "logoff": None,        # отпиши потребителите
    "restart": "delay",    # рестарт след N секунди
    "shutdown": "delay",   # изключване след N секунди
    "screen_start": None,  # започни да изпращаш кадри от екрана (жив екран)
    "screen_stop": None,   # спри кадрите
}

# Командите, които учителят има право да праща (само за неговия кабинет)
TEACHER_COMMANDS = {"lock", "unlock", "message"}


def check_command(kind, payload):
    if kind not in COMMANDS:
        raise HTTPException(400, "unknown command")
    spec = COMMANDS[kind]
    if spec is None:
        return None
    if spec == "delay":
        try:
            return str(max(0, min(int(payload if payload not in (None, "") else 60), 600)))
        except (TypeError, ValueError):
            raise HTTPException(400, "delay must be a number of seconds")
    text = str(payload or "").strip()[:1000]
    if spec == "text" and not text:
        raise HTTPException(400, "text required")
    return text or None


def wake(device_id: str):
    ev = waiters.get(device_id)
    if ev:
        ev.set()


def queue_command(device_id: str, kind: str, payload=None):
    db.ex("INSERT INTO commands(device_id, kind, payload, created_at) VALUES(?,?,?,?)",
          device_id, kind, json.dumps(payload, ensure_ascii=False) if payload is not None else None, db.now())
    wake(device_id)


# ====================================================================== API за компютрите
def device_auth(device_id: str, request: Request, authorization: str = Header(default="")):
    if not authorization.startswith("Bearer "):
        raise HTTPException(401, "missing token")
    row = db.q1("SELECT * FROM devices WHERE id = ?", device_id)
    if not row or row["token_hash"] != db.hash_token(authorization[7:]):
        raise HTTPException(401, "invalid token")
    db.ex("UPDATE devices SET last_seen = ?, last_ip = ? WHERE id = ?", db.now(), client_ip(request), device_id)
    return row


@app.post("/api/v1/enroll")
async def enroll(request: Request):
    body = await request.json()
    key = str(body.get("EnrollmentKey") or "").strip().upper()
    device_id = str(body.get("DeviceId") or "").strip()
    if not key or len(device_id) < 8 or len(device_id) > 64:
        raise HTTPException(400, "bad request")
    client = db.q1("SELECT * FROM clients WHERE enrollment_key = ?", key)
    if not client:
        raise HTTPException(403, "invalid enrollment key")

    group_name = str(body.get("Group") or "").strip()[:200]
    group_id = None
    if group_name:
        g = db.q1("SELECT id FROM groups WHERE client_id = ? AND name = ?", client["id"], group_name)
        group_id = g["id"] if g else db.ex("INSERT INTO groups(client_id, name) VALUES(?,?)", client["id"], group_name)

    existing = db.q1("SELECT * FROM devices WHERE id = ?", device_id)
    # Лимит на компютрите по лиценза на клиента (без лиценз - пробен период на компютъра, без лимит тук)
    info = lic.describe(client["license_text"]) if client["license_text"] else None
    if not existing and info and info.get("valid") and int(info.get("MaxDevices") or 0) > 0:
        used = db.q1("SELECT COUNT(*) AS n FROM devices WHERE client_id = ?", client["id"])["n"]
        if used >= int(info["MaxDevices"]):
            raise HTTPException(403, "license device limit reached")
    token = db.new_token()
    if existing:
        if existing["client_id"] != client["id"]:
            raise HTTPException(409, "device belongs to another client")
        db.ex("UPDATE devices SET token_hash = ?, group_id = COALESCE(?, group_id), computer = ?, last_seen = ? WHERE id = ?",
              db.hash_token(token), group_id, body.get("Computer"), db.now(), device_id)
    else:
        db.ex("""INSERT INTO devices(id, client_id, group_id, computer, os_version, agent_version, token_hash, enrolled_at, last_seen, last_ip)
                 VALUES(?,?,?,?,?,?,?,?,?,?)""",
              device_id, client["id"], group_id, body.get("Computer"), body.get("OsVersion"), body.get("AgentVersion"),
              db.hash_token(token), db.now(), db.now(), client_ip(request))
    return {"DeviceToken": token}


@app.post("/api/v1/devices/{device_id}/heartbeat")
async def heartbeat(device_id: str, request: Request, dev=Depends(device_auth)):
    b = await request.json()
    inv = b.get("Inventory")
    db.ex("""UPDATE devices SET computer = ?, os_version = ?, agent_version = ?, local_revision = ?,
             server_revision = ?, enforce = ?, locked = ?, info_json = COALESCE(?, info_json) WHERE id = ?""",
          b.get("Computer"), b.get("OsVersion"), b.get("AgentVersion"), b.get("PolicyRevision"),
          b.get("ServerRevision"), 1 if b.get("Enforce") else 0, 1 if b.get("Locked") else 0,
          json.dumps(inv, ensure_ascii=False) if isinstance(inv, dict) else None, device_id)
    if b.get("LicenseStatus"):
        db.ex("UPDATE devices SET license_status = ?, license_id = ?, license_days = ? WHERE id = ?",
              str(b.get("LicenseStatus"))[:20], (str(b.get("LicenseId"))[:40] if b.get("LicenseId") else None),
              b.get("LicenseDaysLeft") if isinstance(b.get("LicenseDaysLeft"), int) else None, device_id)
    db.ex("UPDATE devices SET accounts_hash = ?, accounts_error = ? WHERE id = ?",
          (str(b.get("AccountsHash"))[:64] if b.get("AccountsHash") else None),
          (str(b.get("AccountsError"))[:500] if b.get("AccountsError") else None), device_id)
    c = db.q1("SELECT license_text, accounts_json FROM clients WHERE id = ?", dev["client_id"])
    resp = {"Ok": True, "License": (c["license_text"] if c and c["license_text"] else None)}
    acc = _accounts_payload(c["accounts_json"] if c else None)
    if acc and acc["Hash"] != b.get("AccountsHash"):
        resp["Accounts"] = acc  # паролите се изпращат само когато компютърът още не ги е приложил
    return resp


@app.get("/api/v1/devices/{device_id}/policy")
def get_policy(device_id: str, since: int = 0, dev=Depends(device_auth)):
    if not dev["group_id"]:
        return Response(status_code=204)
    g = db.q1("SELECT policy_json, policy_revision FROM groups WHERE id = ?", dev["group_id"])
    if not g or not g["policy_json"] or g["policy_revision"] == since:
        return Response(status_code=204)
    pol = json.loads(g["policy_json"])
    # Учителският акаунт на училището винаги е "Персонал" (и в кабинети, създадени по-късно)
    c = db.q1("SELECT accounts_json FROM clients WHERE id = ?", dev["client_id"])
    acc = json.loads(c["accounts_json"]) if c and c["accounts_json"] else {}
    teacher = next((i["Name"] for i in acc.get("Items", []) if i.get("Role") == "teacher"), None)
    asg = pol.setdefault("Assignments", [])
    if teacher and not any((x.get("Account") or "").split("\\")[-1].lower() == teacher.lower() for x in asg):
        asg.append({"Sid": "", "Account": teacher, "IsGroup": False, "ProfileId": "staff"})
    _apply_support_companies(pol)
    return {"Revision": g["policy_revision"], "Policy": pol}


# ------------------------------------------------------------------ фирми за поддръжка (общи за конзолата)
SUPPORT_FIELDS = ("Company", "Phone", "Email", "Website")


def _support_companies() -> list:
    r = db.q1("SELECT value FROM settings WHERE key = 'support_companies'")
    items = json.loads(r["value"]) if r else []
    out = []
    for i in range(2):
        x = items[i] if i < len(items) and isinstance(items[i], dict) else {}
        out.append({k: str(x.get(k) or "").strip()[:200] for k in SUPPORT_FIELDS})
    return out


def _apply_support_companies(pol: dict):
    """Фирмите от „Настройки" се показват на компютрите при блокиране, заключване и „Помощ".
    Първата замества данните от политиката на залата (ако е попълнена), втората е допълнителна."""
    first, second = _support_companies()
    s = pol.setdefault("Support", {})
    if any(first.values()):
        for k in SUPPORT_FIELDS:
            s[k] = first[k]
    for k in SUPPORT_FIELDS:
        s[k + "2"] = second[k]


@app.post("/api/v1/devices/{device_id}/snapshot")
async def snapshot(device_id: str, request: Request, dev=Depends(device_auth)):
    b = await request.json()
    pol = b.get("Policy") or {}
    pol.pop("AdminPasswordHash", None)
    pol.pop("Server", None)
    db.ex("UPDATE devices SET snapshot_json = ?, snapshot_at = ? WHERE id = ?",
          json.dumps(pol, ensure_ascii=False), db.now(), device_id)
    return {"Ok": True}


@app.post("/api/v1/devices/{device_id}/screen")
async def upload_screen(device_id: str, request: Request, dev=Depends(device_auth)):
    """Компютърът праща кадър от екрана. Пази се само последният, в паметта. Отговорът казва
    дали учителят още гледа (Keep) - ако не, компютърът спира да заснема."""
    b = await request.json()
    try:
        data = base64.b64decode(str(b.get("Jpeg") or ""), validate=True)
    except Exception:
        raise HTTPException(400, "bad frame")
    if not data or len(data) > SCREEN_MAX_BYTES:
        raise HTTPException(400, "bad frame size")
    screen_frames[device_id] = (time.time(), data)
    return {"Keep": screen_viewers.get(device_id, 0) > time.time()}


@app.post("/api/v1/devices/{device_id}/events")
async def events(device_id: str, request: Request, dev=Depends(device_auth)):
    items = await request.json()
    if not isinstance(items, list):
        raise HTTPException(400, "expected array")
    for e in items[:5000]:
        if not isinstance(e, dict):
            continue
        db.ex("""INSERT INTO events(device_id, time, action, user, process_name, path, profile_id, profile_name, reason,
                                    url, keyword, text)
                 VALUES(?,?,?,?,?,?,?,?,?,?,?,?)""",
              device_id, e.get("Time"), e.get("Action"), e.get("User"), e.get("ProcessName"), e.get("Path"),
              e.get("ProfileId"), e.get("ProfileName"), e.get("Reason"),
              _cut(e.get("Url"), 1000), _cut(e.get("Keyword"), 100), _cut(e.get("Text"), 500))
    return {"Accepted": min(len(items), 5000)}


def _cut(v, n):
    return str(v)[:n] if v else None


@app.get("/api/v1/devices/{device_id}/commands")
async def commands(device_id: str, wait: int = 0, dev=Depends(device_auth)):
    """Long polling: връща чакащите команди веднага или изчаква до `wait` секунди."""
    wait = max(0, min(wait, LONGPOLL_SECONDS))

    def take():
        # Рестарт/изключване/отписване не се изпълняват, ако компютърът е бил офлайн повече от 10 минути
        old = (datetime.now(timezone.utc) - timedelta(minutes=10)).isoformat()
        db.ex("""UPDATE commands SET delivered_at = 'expired' WHERE device_id = ? AND delivered_at IS NULL
                 AND kind IN ('restart', 'shutdown', 'logoff', 'lockscreen', 'message', 'screen_start', 'screen_stop') AND created_at < ?""", device_id, old)
        rows = db.q("SELECT id, kind, payload FROM commands WHERE device_id = ? AND delivered_at IS NULL ORDER BY id", device_id)
        if rows:
            db.ex(f"UPDATE commands SET delivered_at = ? WHERE id IN ({','.join(str(r['id']) for r in rows)})", db.now())
        return [{"Id": r["id"], "Kind": r["kind"], "Payload": r["payload"] or ""} for r in rows]

    cmds = take()
    if cmds or wait == 0:
        return {"Commands": cmds}
    ev = asyncio.Event()
    waiters[device_id] = ev
    try:
        await asyncio.wait_for(ev.wait(), timeout=wait)
    except asyncio.TimeoutError:
        pass
    finally:
        if waiters.get(device_id) is ev:
            waiters.pop(device_id, None)
    db.ex("UPDATE devices SET last_seen = ? WHERE id = ?", db.now(), device_id)
    return {"Commands": take()}


@app.post("/api/v1/devices/{device_id}/verify-admin")
async def verify_admin(device_id: str, request: Request, dev=Depends(device_auth)):
    # Онлайн проверка на администраторска парола за локалния панел EduSafe Admin.
    # Машина с валиден device-токен пита дали подадените данни са на администратор на
    # конзолата. Нищо не се пази на машината; така паролите на собствениците не се
    # разпространяват по ученическите компютри. Throttle по IP, както при вход в конзолата.
    ip = client_ip(request)
    recent = [t for t in login_failures.get(ip, []) if t > time.time() - 900]
    if len(recent) >= 10:
        raise HTTPException(429, "too many attempts, try again later")
    b = await request.json()
    a = db.q1("SELECT * FROM admins WHERE username = ?", str(b.get("username", "")))
    if not a or not db.verify_password(str(b.get("password", "")), a["password_hash"]):
        login_failures[ip] = recent + [time.time()]
        await asyncio.sleep(1)
        raise HTTPException(401, "wrong username or password")
    login_failures.pop(ip, None)
    return {"ok": True, "username": a["username"]}


# ====================================================================== администраторски API
def admin_auth(authorization: str = Header(default="")):
    if not authorization.startswith("Bearer "):
        raise HTTPException(401, "login required")
    row = db.q1("SELECT * FROM sessions WHERE token_hash = ?", db.hash_token(authorization[7:]))
    if not row or row["expires_at"] < db.now():
        raise HTTPException(401, "session expired")
    return row["admin_id"]


@app.post("/api/admin/login")
async def login(request: Request):
    ip = client_ip(request)
    recent = [t for t in login_failures.get(ip, []) if t > time.time() - 900]
    if len(recent) >= 10:
        raise HTTPException(429, "too many attempts, try again later")
    b = await request.json()
    a = db.q1("SELECT * FROM admins WHERE username = ?", str(b.get("username", "")))
    if not a or not db.verify_password(str(b.get("password", "")), a["password_hash"]):
        login_failures[ip] = recent + [time.time()]
        await asyncio.sleep(1)
        raise HTTPException(401, "wrong username or password")
    login_failures.pop(ip, None)
    token = db.new_token()
    exp = (datetime.now(timezone.utc) + timedelta(hours=12)).isoformat()
    db.ex("DELETE FROM sessions WHERE expires_at < ?", db.now())
    db.ex("INSERT INTO sessions(token_hash, admin_id, expires_at) VALUES(?,?,?)", db.hash_token(token), a["id"], exp)
    return {"token": token, "username": a["username"]}


@app.post("/api/admin/logout")
def logout(authorization: str = Header(default=""), admin=Depends(admin_auth)):
    db.ex("DELETE FROM sessions WHERE token_hash = ?", db.hash_token(authorization[7:]))
    return {"ok": True}


@app.post("/api/admin/password")
async def change_password(request: Request, admin=Depends(admin_auth)):
    b = await request.json()
    a = db.q1("SELECT * FROM admins WHERE id = ?", admin)
    if not db.verify_password(str(b.get("old", "")), a["password_hash"]):
        raise HTTPException(400, "wrong current password")
    new = str(b.get("new", ""))
    if len(new) < 10:
        raise HTTPException(400, "password must be at least 10 characters")
    db.ex("UPDATE admins SET password_hash = ? WHERE id = ?", db.hash_password(new), admin)
    return {"ok": True}


# --- администратори на конзолата (всички са с еднакви права)
_ADMIN_NAME = re.compile(r"^[A-Za-z0-9._-]{3,32}$")


@app.get("/api/admin/admins")
def list_admins(admin=Depends(admin_auth)):
    rows = db.q("SELECT id, username, created_at FROM admins ORDER BY id")
    return [dict(r) | {"me": r["id"] == admin} for r in rows]


@app.post("/api/admin/admins")
async def create_admin(request: Request, admin=Depends(admin_auth)):
    b = await request.json()
    username = str(b.get("username", "")).strip()
    password = str(b.get("password", ""))
    if not _ADMIN_NAME.match(username):
        raise HTTPException(400, "username: 3-32 latin letters, digits, . _ -")
    if len(password) < 10:
        raise HTTPException(400, "password must be at least 10 characters")
    if db.q1("SELECT 1 FROM admins WHERE username = ?", username):
        raise HTTPException(409, "username already exists")
    db.ex("INSERT INTO admins(username, password_hash, created_at) VALUES(?,?,?)",
          username, db.hash_password(password), db.now())
    return {"ok": True}


@app.delete("/api/admin/admins/{aid}")
def delete_admin(aid: int, admin=Depends(admin_auth)):
    if aid == admin:
        raise HTTPException(400, "you cannot delete your own account")
    if not db.q1("SELECT 1 FROM admins WHERE id = ?", aid):
        raise HTTPException(404, "not found")
    db.ex("DELETE FROM sessions WHERE admin_id = ?", aid)
    db.ex("DELETE FROM admins WHERE id = ?", aid)
    return {"ok": True}


def device_dict(r) -> dict:
    d = dict(r)
    d.pop("token_hash", None)
    d.pop("snapshot_json", None)
    d["info"] = db.loads(d.pop("info_json", None)) or {}
    d["online"] = bool(r["last_seen"]) and r["last_seen"] > (datetime.now(timezone.utc) - timedelta(seconds=ONLINE_SECONDS)).isoformat()
    return d


@app.get("/api/admin/overview")
def overview(admin=Depends(admin_auth)):
    devs = db.q("SELECT last_seen, enforce, locked FROM devices")
    cutoff = (datetime.now(timezone.utc) - timedelta(seconds=ONLINE_SECONDS)).isoformat()
    day = (datetime.now(timezone.utc) - timedelta(days=1)).isoformat()
    return {
        "clients": db.q1("SELECT COUNT(*) c FROM clients")["c"],
        "devices": len(devs),
        "online": sum(1 for d in devs if d["last_seen"] and d["last_seen"] > cutoff),
        "enforcing": sum(1 for d in devs if d["enforce"]),
        "locked": sum(1 for d in devs if d["locked"]),
        "blocked24h": db.q1("SELECT COUNT(*) c FROM events WHERE action = 'Blocked' AND time > ?", day)["c"],
        "alerts24h": db.q1("SELECT COUNT(*) c FROM events WHERE action IN ('Keyword', 'WebBlocked') AND time > ?", day)["c"],
    }


# ---- клиенти (организации)
@app.get("/api/admin/clients")
def list_clients(admin=Depends(admin_auth)):
    rows = db.q("""SELECT c.*, (SELECT COUNT(*) FROM devices d WHERE d.client_id = c.id) AS device_count
                   FROM clients c ORDER BY c.name""")
    out = []
    for r in rows:
        d = dict(r)
        d["license"] = lic.describe(d.pop("license_text", None))
        acc = json.loads(d.pop("accounts_json", None) or "{}")  # паролите не се връщат в списъка
        d["accounts"] = [{"Name": i["Name"], "Role": i["Role"], "HasPassword": bool(i.get("Password"))} for i in acc.get("Items", [])]
        out.append(d)
    return out


# ------------------------------------------------------------------ акаунти в Windows по училище
ACCOUNT_BAD_CHARS = set('"/\\[]:;|=,+*?<>@')
RESERVED_ACCOUNTS = {"administrator", "администратор", "guest", "гост", "defaultaccount", "wdagutilityaccount", "system", "admin"}


def _accounts_payload(accounts_json):
    """Настройките, които се изпращат на компютрите, с отпечатък (без него паролите не се пращат повторно)."""
    if not accounts_json:
        return None
    a = json.loads(accounts_json)
    items = [{"Name": x["Name"], "Password": x.get("Password", ""), "Role": x["Role"]} for x in a.get("Items", []) if x.get("Name")]
    if not items:
        return None
    raw = json.dumps({"c": bool(a.get("Create")), "i": items}, ensure_ascii=False, sort_keys=True)
    return {"Hash": hashlib.sha256(raw.encode("utf-8")).hexdigest()[:32], "Create": bool(a.get("Create")), "Items": items}


def _check_account(name: str) -> str:
    name = (name or "").strip()
    if not name:
        return ""
    if len(name) > 20 or any(ch in ACCOUNT_BAD_CHARS for ch in name) or name.endswith("."):
        raise HTTPException(400, f"invalid account name: {name}")
    if name.lower() in RESERVED_ACCOUNTS:
        raise HTTPException(400, f"reserved account name: {name}")
    return name


@app.get("/api/admin/clients/{cid}/accounts")
def get_client_accounts(cid: int, admin=Depends(admin_auth)):
    c = db.q1("SELECT accounts_json FROM clients WHERE id = ?", cid)
    if not c:
        raise HTTPException(404)
    a = json.loads(c["accounts_json"]) if c["accounts_json"] else {"Create": True, "Items": []}
    payload = _accounts_payload(c["accounts_json"])
    devs = db.q("SELECT computer, accounts_hash, accounts_error, last_seen FROM devices WHERE client_id = ? ORDER BY computer", cid)
    status = [{"computer": d["computer"], "applied": bool(payload and d["accounts_hash"] == payload["Hash"]),
               "error": d["accounts_error"], "last_seen": d["last_seen"]} for d in devs]
    return {**a, "devices": status}


@app.put("/api/admin/clients/{cid}/accounts")
async def set_client_accounts(cid: int, request: Request, admin=Depends(admin_auth)):
    if not db.q1("SELECT 1 FROM clients WHERE id = ?", cid):
        raise HTTPException(404)
    b = await request.json()
    items = []
    for role in ("student", "teacher"):
        x = next((i for i in (b.get("Items") or []) if i.get("Role") == role), None)
        if not x:
            continue
        name = _check_account(x.get("Name"))
        pw = str(x.get("Password") or "")
        if len(pw) > 127:
            raise HTTPException(400, "password too long")
        if name:
            items.append({"Name": name, "Password": pw, "Role": role})
    if len({i["Name"].lower() for i in items}) != len(items):
        raise HTTPException(400, "student and teacher accounts must differ")
    data = {"Create": bool(b.get("Create", True)), "Items": items}
    db.ex("UPDATE clients SET accounts_json = ? WHERE id = ?", json.dumps(data, ensure_ascii=False), cid)
    # Учителският акаунт получава профил "Персонал" във всички кабинети на училището
    teacher = next((i["Name"] for i in items if i["Role"] == "teacher"), None)
    if teacher:
        for g in db.q("SELECT id, policy_json FROM groups WHERE client_id = ? AND policy_json IS NOT NULL", cid):
            pol = json.loads(g["policy_json"])
            asg = pol.setdefault("Assignments", [])
            if not any((x.get("Account") or "").split("\\")[-1].lower() == teacher.lower() for x in asg):
                asg.append({"Sid": "", "Account": teacher, "IsGroup": False, "ProfileId": "staff"})
                save_group_policy(g["id"], sanitize(pol))
    return {"ok": True, "hash": (_accounts_payload(json.dumps(data)) or {}).get("Hash")}


def _next_license_id() -> str:
    year = _date.today().year
    prefix = f"AG-{year}-"
    used = {r["id"] for r in db.q("SELECT id FROM licenses")}
    for r in db.q("SELECT license_text FROM clients WHERE license_text IS NOT NULL"):
        info = lic.describe(r["license_text"])
        if info and info.get("valid"):
            used.add(info["Id"])
    n = max([int(i[len(prefix):]) for i in used if i.startswith(prefix) and i[len(prefix):].isdigit()] or [0]) + 1
    return f"{prefix}{n:04d}"


@app.get("/api/admin/settings/support")
def get_support_companies(admin=Depends(admin_auth)):
    return {"Companies": _support_companies()}


@app.put("/api/admin/settings/support")
async def set_support_companies(request: Request, admin=Depends(admin_auth)):
    b = await request.json()
    items = b.get("Companies") if isinstance(b, dict) else None
    if not isinstance(items, list) or len(items) > 2:
        raise HTTPException(400, "Companies: list of up to 2")
    clean = [{k: str((x or {}).get(k) or "").strip()[:200] for k in SUPPORT_FIELDS} for x in items]
    db.ex("INSERT INTO settings(key, value) VALUES('support_companies', ?) ON CONFLICT(key) DO UPDATE SET value = excluded.value",
          json.dumps(clean, ensure_ascii=False))
    # Компютрите изтеглят политиката отново, само ако ревизията ѝ е нова
    db.ex("UPDATE groups SET policy_revision = policy_revision + 1 WHERE policy_json IS NOT NULL")
    return {"Companies": _support_companies()}


@app.get("/api/admin/licenses")
def list_licenses(admin=Depends(admin_auth)):
    rows = db.q("""SELECT l.id, l.client_id, l.customer, l.max_devices, l.issued, l.expires, l.issued_by, l.created_at,
                          c.name AS client_name, (c.license_text = l.license_text) AS active,
                          (SELECT COUNT(*) FROM devices d WHERE d.client_id = l.client_id) AS device_count
                   FROM licenses l LEFT JOIN clients c ON c.id = l.client_id ORDER BY l.created_at DESC""")
    items = []
    for r in rows:
        d = dict(r)
        d["status"], d["days_left"] = lic.status({"Expires": d["expires"]})
        d["active"] = bool(d["active"])
        items.append(d)
    return {"can_issue": lic.can_issue(), "next_id": _next_license_id(), "items": items}


@app.post("/api/admin/clients/{cid}/license/issue")
async def issue_client_license(cid: int, request: Request, admin=Depends(admin_auth)):
    c = db.q1("SELECT * FROM clients WHERE id = ?", cid)
    if not c:
        raise HTTPException(404)
    if not lic.can_issue():
        raise HTTPException(409, "no private key on this server")
    b = await request.json()
    customer = str(b.get("Customer") or c["name"]).strip()[:200]
    try:
        max_devices = int(b.get("MaxDevices") or 0)
    except (TypeError, ValueError):
        raise HTTPException(400, "MaxDevices must be a number")
    if max_devices < 0 or max_devices > 100000:
        raise HTTPException(400, "MaxDevices out of range")
    expires = str(b.get("Expires") or "").strip()
    if expires:
        try:
            if _date.fromisoformat(expires) < _date.today():
                raise HTTPException(400, "Expires is in the past")
        except ValueError:
            raise HTTPException(400, "Expires must be YYYY-MM-DD")
    payload = {"Id": _next_license_id(), "Customer": customer, "MaxDevices": max_devices,
               "Issued": _date.today().isoformat(), "Expires": expires, "Server": _console_host(request)}
    text = lic.sign(payload)
    db.ex("""INSERT INTO licenses(id, client_id, customer, max_devices, issued, expires, license_text, issued_by, created_at)
             VALUES(?,?,?,?,?,?,?,?,?)""", payload["Id"], cid, customer, max_devices, payload["Issued"], expires or None,
          text, (db.q1("SELECT username FROM admins WHERE id = ?", admin) or {"username": None})["username"], db.now())
    db.ex("UPDATE clients SET license_text = ? WHERE id = ?", text, cid)
    return {"license": lic.describe(text), "text": text}


@app.post("/api/admin/clients/{cid}/license/signed")
async def install_signed_license(cid: int, request: Request, admin=Depends(admin_auth)):
    """Лиценз, подписан в браузъра на администратора с тайния ключ от неговия компютър.
    Ключът не идва до сървъра - тук се проверява само подписът (с публичния ключ) и лицензът се записва."""
    c = db.q1("SELECT * FROM clients WHERE id = ?", cid)
    if not c:
        raise HTTPException(404)
    b = await request.json()
    text = lic.normalize(b.get("License"))
    try:
        info = lic.verify(text or "")
    except ValueError as e:
        raise HTTPException(400, "invalid license: " + str(e))
    _check_license_server(info, request)
    if db.q1("SELECT 1 FROM licenses WHERE id = ?", info["Id"]):
        raise HTTPException(409, "license id already used")
    by = (db.q1("SELECT username FROM admins WHERE id = ?", admin) or {"username": None})["username"]
    db.ex("""INSERT INTO licenses(id, client_id, customer, max_devices, issued, expires, license_text, issued_by, created_at)
             VALUES(?,?,?,?,?,?,?,?,?)""", info["Id"], cid, str(info.get("Customer") or c["name"])[:200],
          int(info.get("MaxDevices") or 0), str(info.get("Issued") or _date.today().isoformat()),
          info.get("Expires") or None, text, by, db.now())
    db.ex("UPDATE clients SET license_text = ? WHERE id = ?", text, cid)
    return {"license": lic.describe(text)}


@app.get("/api/admin/licenses/{lid}/file")
def download_license(lid: str, admin=Depends(admin_auth)):
    r = db.q1("SELECT * FROM licenses WHERE id = ?", lid)
    if not r:
        raise HTTPException(404)
    name = f"{r['id']}.lic"
    return Response(r["license_text"], media_type="application/octet-stream",
                    headers={"Content-Disposition": f'attachment; filename="{name}"'})


def _console_host(request: Request) -> str:
    return (request.url.hostname or "").lower()


def _check_license_server(info: dict, request: Request):
    """Лиценз, обвързан с друга конзола (поле Server), не се приема."""
    bound = str(info.get("Server") or "").strip().lower()
    if bound and bound != _console_host(request):
        raise HTTPException(400, f"license is bound to another server: {bound}")


@app.put("/api/admin/clients/{cid}/license")
async def set_client_license(cid: int, request: Request, admin=Depends(admin_auth)):
    if not db.q1("SELECT 1 FROM clients WHERE id = ?", cid):
        raise HTTPException(404)
    b = await request.json()
    text = lic.normalize(b.get("License"))
    if not text:
        db.ex("UPDATE clients SET license_text = NULL WHERE id = ?", cid)
        return {"license": None}
    try:
        info = lic.verify(text)
    except ValueError as e:
        raise HTTPException(400, "invalid license: " + str(e))
    _check_license_server(info, request)
    db.ex("UPDATE clients SET license_text = ? WHERE id = ?", text, cid)
    # Компютрите получават лиценза при следващия heartbeat (до минута)
    return {"license": lic.describe(text)}


@app.post("/api/admin/clients")
async def create_client(request: Request, admin=Depends(admin_auth)):
    b = await request.json()
    name = str(b.get("name", "")).strip()
    if not name:
        raise HTTPException(400, "name required")
    cid = db.ex("INSERT INTO clients(name, enrollment_key, created_at) VALUES(?,?,?)", name, db.new_enrollment_key(), db.now())
    db.ex("INSERT INTO groups(client_id, name) VALUES(?, ?)", cid, "Default")
    return dict(db.q1("SELECT * FROM clients WHERE id = ?", cid))


@app.put("/api/admin/clients/{cid}")
async def update_client(cid: int, request: Request, admin=Depends(admin_auth)):
    b = await request.json()
    db.ex("UPDATE clients SET name = ? WHERE id = ?", str(b.get("name", "")).strip(), cid)
    return {"ok": True}


@app.post("/api/admin/clients/{cid}/rotate-key")
def rotate_key(cid: int, admin=Depends(admin_auth)):
    key = db.new_enrollment_key()
    db.ex("UPDATE clients SET enrollment_key = ? WHERE id = ?", key, cid)
    return {"enrollment_key": key}


@app.delete("/api/admin/clients/{cid}")
def delete_client(cid: int, admin=Depends(admin_auth)):
    db.ex("DELETE FROM clients WHERE id = ?", cid)
    return {"ok": True}


# ---- групи и политики
@app.get("/api/admin/groups")
def list_groups(client_id: int | None = None, admin=Depends(admin_auth)):
    sql = """SELECT g.id, g.client_id, g.name, g.policy_revision, g.updated_at, g.policy_json IS NOT NULL AS has_policy,
                    c.name AS client_name, (SELECT COUNT(*) FROM devices d WHERE d.group_id = g.id) AS device_count
             FROM groups g JOIN clients c ON c.id = g.client_id"""
    rows = db.q(sql + " WHERE g.client_id = ? ORDER BY g.name", client_id) if client_id else db.q(sql + " ORDER BY c.name, g.name")
    return [dict(r) for r in rows]


@app.post("/api/admin/groups")
async def create_group(request: Request, admin=Depends(admin_auth)):
    b = await request.json()
    name = str(b.get("name", "")).strip()
    if not name or not b.get("client_id"):
        raise HTTPException(400, "name and client_id required")
    gid = db.ex("INSERT INTO groups(client_id, name) VALUES(?,?)", int(b["client_id"]), name)
    return {"id": gid}


@app.put("/api/admin/groups/{gid}")
async def rename_group(gid: int, request: Request, admin=Depends(admin_auth)):
    b = await request.json()
    db.ex("UPDATE groups SET name = ? WHERE id = ?", str(b.get("name", "")).strip(), gid)
    return {"ok": True}


@app.delete("/api/admin/groups/{gid}")
def delete_group(gid: int, admin=Depends(admin_auth)):
    db.ex("DELETE FROM groups WHERE id = ?", gid)
    return {"ok": True}


@app.get("/api/admin/groups/{gid}/policy")
def group_policy(gid: int, admin=Depends(admin_auth)):
    g = db.q1("SELECT * FROM groups WHERE id = ?", gid)
    if not g:
        raise HTTPException(404)
    return {"revision": g["policy_revision"], "policy": db.loads(g["policy_json"]), "default": default_policy()}


def save_group_policy(gid: int, policy: dict) -> int:
    rev = db.next_revision()
    db.ex("UPDATE groups SET policy_json = ?, policy_revision = ?, updated_at = ? WHERE id = ?",
          json.dumps(policy, ensure_ascii=False), rev, db.now(), gid)
    # Авто-разпращане (ако е включено): веднага казваме на компютрите да изтеглят новата политика
    if policy.get("AutoPush", True) is not False:
        for d in db.q("SELECT id FROM devices WHERE group_id = ?", gid):
            queue_command(d["id"], "sync")
    return rev


@app.put("/api/admin/groups/{gid}/policy")
async def put_group_policy(gid: int, request: Request, admin=Depends(admin_auth)):
    try:
        pol = sanitize(await request.json())
    except ValueError as e:
        raise HTTPException(400, str(e))
    return {"revision": save_group_policy(gid, pol)}


@app.post("/api/admin/groups/{gid}/policy/from-device/{device_id}")
def policy_from_device(gid: int, device_id: str, admin=Depends(admin_auth)):
    d = db.q1("SELECT snapshot_json FROM devices WHERE id = ?", device_id)
    if not d or not d["snapshot_json"]:
        raise HTTPException(404, "this computer has not sent its policy yet")
    return {"revision": save_group_policy(gid, from_snapshot(json.loads(d["snapshot_json"])))}


@app.post("/api/admin/groups/{gid}/commands")
async def group_command(gid: int, request: Request, admin=Depends(admin_auth)):
    b = await request.json()
    kind = b.get("kind")
    payload = check_command(kind, b.get("payload"))
    devs = db.q("SELECT id FROM devices WHERE group_id = ?", gid)
    for d in devs:
        queue_command(d["id"], kind, payload)
    return {"sent": len(devs)}


@app.post("/api/admin/commands")
async def bulk_command(request: Request, admin=Depends(admin_auth)):
    """Една команда към няколко избрани компютъра."""
    b = await request.json()
    kind = b.get("kind")
    payload = check_command(kind, b.get("payload"))
    ids = [str(x) for x in (b.get("device_ids") or [])][:5000]
    sent = 0
    for did in ids:
        if db.q1("SELECT 1 FROM devices WHERE id = ?", did):
            queue_command(did, kind, payload)
            sent += 1
    return {"sent": sent}


# ---- компютри
@app.get("/api/admin/devices")
def list_devices(client_id: int | None = None, group_id: int | None = None, admin=Depends(admin_auth)):
    sql = """SELECT d.*, c.name AS client_name, g.name AS group_name, g.policy_revision AS group_revision
             FROM devices d JOIN clients c ON c.id = d.client_id LEFT JOIN groups g ON g.id = d.group_id WHERE 1=1"""
    args = []
    if client_id:
        sql += " AND d.client_id = ?"; args.append(client_id)
    if group_id:
        sql += " AND d.group_id = ?"; args.append(group_id)
    return [device_dict(r) for r in db.q(sql + " ORDER BY c.name, g.name, d.computer", *args)]


@app.get("/api/admin/devices/{device_id}")
def get_device(device_id: str, admin=Depends(admin_auth)):
    r = db.q1("""SELECT d.*, c.name AS client_name, g.name AS group_name, g.policy_revision AS group_revision
                 FROM devices d JOIN clients c ON c.id = d.client_id LEFT JOIN groups g ON g.id = d.group_id WHERE d.id = ?""", device_id)
    if not r:
        raise HTTPException(404)
    out = device_dict(r)
    out["has_snapshot"] = bool(r["snapshot_json"])
    out["commands"] = [dict(c) for c in db.q("SELECT * FROM commands WHERE device_id = ? ORDER BY id DESC LIMIT 20", device_id)]
    return out


@app.put("/api/admin/devices/{device_id}")
async def update_device(device_id: str, request: Request, admin=Depends(admin_auth)):
    b = await request.json()
    if "group_id" in b:
        db.ex("UPDATE devices SET group_id = ? WHERE id = ?", b["group_id"], device_id)
        queue_command(device_id, "sync")
    if "note" in b:
        db.ex("UPDATE devices SET note = ? WHERE id = ?", str(b["note"])[:500], device_id)
    return {"ok": True}


@app.delete("/api/admin/devices/{device_id}")
def delete_device(device_id: str, admin=Depends(admin_auth)):
    db.ex("DELETE FROM devices WHERE id = ?", device_id)
    return {"ok": True}


@app.post("/api/admin/devices/{device_id}/commands")
async def device_command(device_id: str, request: Request, admin=Depends(admin_auth)):
    b = await request.json()
    payload = check_command(b.get("kind"), b.get("payload"))
    queue_command(device_id, b["kind"], payload)
    return {"ok": True}


# ---- жив екран (учителят гледа екрана на компютъра)
@app.post("/api/admin/devices/{device_id}/screen/start")
def screen_start(device_id: str, admin=Depends(admin_auth)):
    if not db.q1("SELECT 1 FROM devices WHERE id = ?", device_id):
        raise HTTPException(404)
    screen_viewers[device_id] = time.time() + SCREEN_VIEW_TTL
    queue_command(device_id, "screen_start")
    return {"ok": True}


@app.get("/api/admin/devices/{device_id}/screen")
def screen_latest(device_id: str, admin=Depends(admin_auth)):
    screen_viewers[device_id] = time.time() + SCREEN_VIEW_TTL  # всяка заявка подновява гледането
    fr = screen_frames.get(device_id)
    if not fr or fr[0] < time.time() - SCREEN_FRAME_FRESH:
        return Response(status_code=204)
    return Response(fr[1], media_type="image/jpeg", headers={"Cache-Control": "no-store"})


@app.post("/api/admin/devices/{device_id}/screen/stop")
def screen_stop(device_id: str, admin=Depends(admin_auth)):
    screen_viewers.pop(device_id, None)
    screen_frames.pop(device_id, None)
    queue_command(device_id, "screen_stop")
    return {"ok": True}


# ---- учители (отделен вход, ограничен до своя кабинет/група)
def _online(last_seen) -> bool:
    cutoff = (datetime.now(timezone.utc) - timedelta(seconds=ONLINE_SECONDS)).isoformat()
    return bool(last_seen) and last_seen > cutoff


@app.get("/api/admin/teachers")
def list_teachers(admin=Depends(admin_auth)):
    rows = db.q("""SELECT te.id, te.username, te.name, te.group_id, te.created_at,
                          g.name AS group_name, c.id AS client_id, c.name AS client_name
                   FROM teachers te LEFT JOIN groups g ON g.id = te.group_id
                   LEFT JOIN clients c ON c.id = g.client_id
                   ORDER BY c.name, g.name, te.username""")
    return [dict(r) for r in rows]


def _teacher_username(v: str) -> str:
    u = (v or "").strip().lower()
    if len(u) < 3 or len(u) > 40 or not all(ch.isalnum() or ch in "._-" for ch in u):
        raise HTTPException(400, "invalid username (letters, digits, . _ - ; 3-40)")
    return u


@app.post("/api/admin/teachers")
async def create_teacher(request: Request, admin=Depends(admin_auth)):
    b = await request.json()
    username = _teacher_username(b.get("username"))
    name = str(b.get("name") or "").strip()[:100]
    group_id = b.get("group_id")
    pw = str(b.get("password") or "")
    if not group_id or not db.q1("SELECT 1 FROM groups WHERE id = ?", group_id):
        raise HTTPException(400, "group required")
    if len(pw) < 6:
        raise HTTPException(400, "password must be at least 6 characters")
    if db.q1("SELECT 1 FROM teachers WHERE username = ?", username):
        raise HTTPException(409, "username already exists")
    if db.q1("SELECT 1 FROM teachers WHERE group_id = ?", int(group_id)):
        raise HTTPException(409, "this room already has a teacher")
    tid = db.ex("INSERT INTO teachers(username, name, group_id, password_hash, created_at) VALUES(?,?,?,?,?)",
                username, name, int(group_id), db.hash_password(pw), db.now())
    return {"id": tid}


@app.put("/api/admin/teachers/{tid}")
async def update_teacher(tid: int, request: Request, admin=Depends(admin_auth)):
    if not db.q1("SELECT 1 FROM teachers WHERE id = ?", tid):
        raise HTTPException(404)
    b = await request.json()
    if "name" in b:
        db.ex("UPDATE teachers SET name = ? WHERE id = ?", str(b.get("name") or "").strip()[:100], tid)
    if "group_id" in b and b.get("group_id"):
        if not db.q1("SELECT 1 FROM groups WHERE id = ?", b["group_id"]):
            raise HTTPException(400, "group not found")
        if db.q1("SELECT 1 FROM teachers WHERE group_id = ? AND id <> ?", int(b["group_id"]), tid):
            raise HTTPException(409, "this room already has a teacher")
        db.ex("UPDATE teachers SET group_id = ? WHERE id = ?", int(b["group_id"]), tid)
    if b.get("password"):
        if len(str(b["password"])) < 6:
            raise HTTPException(400, "password must be at least 6 characters")
        db.ex("UPDATE teachers SET password_hash = ? WHERE id = ?", db.hash_password(str(b["password"])), tid)
        db.ex("DELETE FROM teacher_sessions WHERE teacher_id = ?", tid)  # старите входове спират
    return {"ok": True}


@app.delete("/api/admin/teachers/{tid}")
def delete_teacher(tid: int, admin=Depends(admin_auth)):
    db.ex("DELETE FROM teachers WHERE id = ?", tid)
    db.ex("DELETE FROM teacher_sessions WHERE teacher_id = ?", tid)
    return {"ok": True}


# ---------------------------------------------------- учителски API (вход + неговия кабинет)
def teacher_auth(authorization: str = Header(default="")):
    if not authorization.startswith("Bearer "):
        raise HTTPException(401, "login required")
    row = db.q1("SELECT * FROM teacher_sessions WHERE token_hash = ?", db.hash_token(authorization[7:]))
    if not row or row["expires_at"] < db.now():
        raise HTTPException(401, "session expired")
    te = db.q1("SELECT * FROM teachers WHERE id = ?", row["teacher_id"])
    if not te:
        raise HTTPException(401, "session expired")
    return te


def teacher_group(te):
    if not te["group_id"]:
        return None
    return db.q1("""SELECT g.id, g.name AS group_name, c.name AS client_name
                    FROM groups g LEFT JOIN clients c ON c.id = g.client_id WHERE g.id = ?""", te["group_id"])


def teacher_device_or_404(te, device_id: str):
    r = db.q1("SELECT * FROM devices WHERE id = ? AND group_id = ?", device_id, te["group_id"])
    if not r:
        raise HTTPException(404)
    return r


@app.post("/api/teacher/login")
async def teacher_login(request: Request):
    ip = "t:" + client_ip(request)
    recent = [x for x in login_failures.get(ip, []) if x > time.time() - 900]
    if len(recent) >= 10:
        raise HTTPException(429, "too many attempts, try again later")
    b = await request.json()
    te = db.q1("SELECT * FROM teachers WHERE username = ?", str(b.get("username", "")).strip().lower())
    if not te or not db.verify_password(str(b.get("password", "")), te["password_hash"]):
        login_failures[ip] = recent + [time.time()]
        await asyncio.sleep(1)
        raise HTTPException(401, "wrong username or password")
    login_failures.pop(ip, None)
    token = db.new_token()
    exp = (datetime.now(timezone.utc) + timedelta(hours=12)).isoformat()
    db.ex("DELETE FROM teacher_sessions WHERE expires_at < ?", db.now())
    db.ex("INSERT INTO teacher_sessions(token_hash, teacher_id, expires_at) VALUES(?,?,?)", db.hash_token(token), te["id"], exp)
    g = teacher_group(te)
    return {"token": token, "name": te["name"] or te["username"],
            "classroom": g["group_name"] if g else None, "client": g["client_name"] if g else None}


@app.post("/api/teacher/logout")
def teacher_logout(authorization: str = Header(default=""), te=Depends(teacher_auth)):
    db.ex("DELETE FROM teacher_sessions WHERE token_hash = ?", db.hash_token(authorization[7:]))
    return {"ok": True}


@app.get("/api/teacher/me")
def teacher_me(te=Depends(teacher_auth)):
    g = teacher_group(te)
    return {"name": te["name"] or te["username"],
            "classroom": g["group_name"] if g else None, "client": g["client_name"] if g else None}


@app.get("/api/teacher/devices")
def teacher_devices(te=Depends(teacher_auth)):
    if not te["group_id"]:
        return []
    rows = db.q("SELECT id, computer, last_seen, locked FROM devices WHERE group_id = ? ORDER BY computer", te["group_id"])
    # Скорошни сигнали (забранени думи/сайтове) за по 1 точка на карта
    since = (datetime.now(timezone.utc) - timedelta(minutes=5)).isoformat()
    alert_rows = db.q("""SELECT DISTINCT e.device_id FROM events e JOIN devices d ON d.id = e.device_id
                         WHERE d.group_id = ? AND e.action IN ('Keyword', 'WebBlocked') AND e.time > ?""",
                      te["group_id"], since)
    alerted = {r["device_id"] for r in alert_rows}
    return [{"id": r["id"], "computer": r["computer"], "online": _online(r["last_seen"]),
             "locked": bool(r["locked"]), "last_seen": r["last_seen"], "alert": r["id"] in alerted} for r in rows]


@app.post("/api/teacher/devices/{device_id}/command")
async def teacher_device_command(device_id: str, request: Request, te=Depends(teacher_auth)):
    teacher_device_or_404(te, device_id)
    b = await request.json()
    kind = b.get("kind")
    if kind not in TEACHER_COMMANDS:
        raise HTTPException(400, "command not allowed")
    payload = check_command(kind, b.get("payload"))
    queue_command(device_id, kind, payload)
    return {"ok": True}


@app.post("/api/teacher/class/command")
async def teacher_class_command(request: Request, te=Depends(teacher_auth)):
    b = await request.json()
    kind = b.get("kind")
    if kind not in TEACHER_COMMANDS:
        raise HTTPException(400, "command not allowed")
    payload = check_command(kind, b.get("payload"))
    devs = db.q("SELECT id FROM devices WHERE group_id = ?", te["group_id"]) if te["group_id"] else []
    for d in devs:
        queue_command(d["id"], kind, payload)
    return {"sent": len(devs)}


@app.post("/api/teacher/devices/{device_id}/screen/start")
def teacher_screen_start(device_id: str, te=Depends(teacher_auth)):
    teacher_device_or_404(te, device_id)
    screen_viewers[device_id] = time.time() + SCREEN_VIEW_TTL
    queue_command(device_id, "screen_start")
    return {"ok": True}


@app.get("/api/teacher/devices/{device_id}/screen")
def teacher_screen_latest(device_id: str, te=Depends(teacher_auth)):
    teacher_device_or_404(te, device_id)
    screen_viewers[device_id] = time.time() + SCREEN_VIEW_TTL
    fr = screen_frames.get(device_id)
    if not fr or fr[0] < time.time() - SCREEN_FRAME_FRESH:
        return Response(status_code=204)
    return Response(fr[1], media_type="image/jpeg", headers={"Cache-Control": "no-store"})


@app.post("/api/teacher/devices/{device_id}/screen/stop")
def teacher_screen_stop(device_id: str, te=Depends(teacher_auth)):
    teacher_device_or_404(te, device_id)
    screen_viewers.pop(device_id, None)
    screen_frames.pop(device_id, None)
    queue_command(device_id, "screen_stop")
    return {"ok": True}


# ---- събития
@app.get("/api/admin/events")
def list_events(device_id: str | None = None, client_id: int | None = None, action: str | None = None,
                limit: int = 300, admin=Depends(admin_auth)):
    sql = """SELECT e.*, d.computer, d.group_id, g.name AS group_name, c.name AS client_name
             FROM events e JOIN devices d ON d.id = e.device_id JOIN clients c ON c.id = d.client_id
             LEFT JOIN groups g ON g.id = d.group_id WHERE 1=1"""
    args = []
    if device_id:
        sql += " AND e.device_id = ?"; args.append(device_id)
    if client_id:
        sql += " AND d.client_id = ?"; args.append(client_id)
    if action == "web":
        sql += " AND e.action IN ('Keyword', 'WebBlocked')"
    elif action:
        sql += " AND e.action = ?"; args.append(action)
    sql += " ORDER BY e.time DESC LIMIT ?"; args.append(max(1, min(limit, 2000)))
    return [dict(r) for r in db.q(sql, *args)]


@app.get("/api/admin/alerts")
def alerts(after: int = 0, admin=Depends(admin_auth)):
    """Сигнали (забранени думи и сайтове) след даден номер - конзолата ги проверява на всеки 10 секунди."""
    if after <= 0:
        last = db.q1("SELECT MAX(id) m FROM events")["m"] or 0
        return {"last": last, "items": []}
    rows = db.q("""SELECT e.id, e.time, e.action, e.user, e.process_name, e.url, e.keyword, e.text, e.device_id,
                          d.computer, g.name AS group_name, c.name AS client_name
                   FROM events e JOIN devices d ON d.id = e.device_id JOIN clients c ON c.id = d.client_id
                   LEFT JOIN groups g ON g.id = d.group_id
                   WHERE e.id > ? AND e.action IN ('Keyword', 'WebBlocked') ORDER BY e.id LIMIT 200""", after)
    last = db.q1("SELECT MAX(id) m FROM events")["m"] or after
    return {"last": last, "items": [dict(r) for r in rows]}


@app.post("/api/admin/events/{event_id}/allow")
async def allow_event(event_id: int, request: Request, admin=Depends(admin_auth)):
    """Разрешава програмата от събитието в груповата политика (правило по файл)."""
    e = db.q1("SELECT e.*, d.group_id FROM events e JOIN devices d ON d.id = e.device_id WHERE e.id = ?", event_id)
    if not e or not e["group_id"]:
        raise HTTPException(400, "the computer is not in a group")
    if e["action"] not in ("Blocked", "Audit"):
        raise HTTPException(400, "not a program event")
    g = db.q1("SELECT policy_json FROM groups WHERE id = ?", e["group_id"])
    if not g["policy_json"]:
        raise HTTPException(400, "the group has no policy yet")
    pol = json.loads(g["policy_json"])
    target = next((p for p in pol["Profiles"] if p["Id"] == e["profile_id"]), None)
    if not target:
        raise HTTPException(400, "profile not found in group policy")
    path = e["path"] or ""
    low = path.lower()
    if low.startswith(("c:\\users\\", "d:\\", "e:\\", "f:\\")) or "\\appdata\\" in low:
        raise HTTPException(400, "file is in a user-writable folder - add a hash rule from the computer's local panel")
    for pf, var in (("c:\\program files (x86)\\", "%ProgramFiles(x86)%\\"), ("c:\\program files\\", "%ProgramFiles%\\")):
        if low.startswith(pf):
            path = var + path[len(pf):]
            break
    if not any(r["Type"] == "Path" and r["Value"].lower() == path.lower() for r in target["Rules"]):
        target["Rules"].append(rule(e["process_name"] or path, "Path", path))
    return {"revision": save_group_policy(e["group_id"], sanitize(pol))}


# ====================================================================== уеб интерфейс
@app.get("/healthz")
def health():
    return {"ok": True, "version": VERSION}


app.mount("/static", StaticFiles(directory=STATIC), name="static")


@app.middleware("http")
async def no_cache_static(request: Request, call_next):
    # След обновяване на конзолата браузърът трябва да вземе новия интерфейс
    response = await call_next(request)
    if request.url.path in ("/", "/teacher") or request.url.path.startswith("/static/"):
        response.headers["Cache-Control"] = "no-cache"
    return response


@app.get("/teacher")
def teacher_index():
    return FileResponse(os.path.join(STATIC, "teacher.html"), headers={"Cache-Control": "no-store"})


@app.get("/")
def index():
    return FileResponse(os.path.join(STATIC, "index.html"), headers={"Cache-Control": "no-store"})


# ============================================================ инсталатор от сървъра
# „Инсталиране с един ред": компютърът сваля enroll.ps1, той тегли билда (appguard.zip)
# и извиква install.ps1. Свалянето е заключено зад валиден ключ за регистрация на училище.
DIST = os.path.join(os.path.dirname(os.path.abspath(db.DB_PATH)), "dist")
_zip_hash_cache: dict[str, tuple[float, str]] = {}


def _dist_zip() -> str:
    return os.path.join(DIST, "appguard.zip")


def _require_enroll_key(request: Request):
    key = (request.headers.get("X-Enroll-Key") or request.query_params.get("key") or "").strip().upper()
    if not key or not db.q1("SELECT 1 FROM clients WHERE enrollment_key = ?", key):
        raise HTTPException(403, "invalid enrollment key")


def _zip_sha256(path: str) -> str:
    st = os.stat(path)
    cached = _zip_hash_cache.get(path)
    if cached and cached[0] == st.st_mtime:
        return cached[1]
    h = hashlib.sha256()
    with open(path, "rb") as f:
        for chunk in iter(lambda: f.read(1 << 20), b""):
            h.update(chunk)
    digest = h.hexdigest()
    _zip_hash_cache[path] = (st.st_mtime, digest)
    return digest


@app.get("/enroll.ps1")
def enroll_script():
    return FileResponse(os.path.join(STATIC, "enroll.ps1"),
                        media_type="text/plain; charset=utf-8",
                        headers={"Cache-Control": "no-store"})


@app.get("/download/appguard.zip")
def download_build(request: Request):
    _require_enroll_key(request)
    path = _dist_zip()
    if not os.path.exists(path):
        raise HTTPException(404, "no build uploaded to the console yet")
    return FileResponse(path, media_type="application/zip", filename="appguard.zip",
                        headers={"Cache-Control": "no-store"})


@app.get("/download/appguard.sha256")
def download_build_hash(request: Request):
    _require_enroll_key(request)
    path = _dist_zip()
    if not os.path.exists(path):
        raise HTTPException(404, "no build uploaded to the console yet")
    return Response(_zip_sha256(path), media_type="text/plain; charset=utf-8",
                    headers={"Cache-Control": "no-store"})


@app.exception_handler(HTTPException)
async def http_error(request: Request, exc: HTTPException):
    return JSONResponse({"detail": exc.detail}, status_code=exc.status_code)
