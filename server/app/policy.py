"""Политики: начален шаблон (същият като в клиента) и почистване на входни данни."""
import copy
import uuid

SYSTEM_TOOLS = [
    "cmd.exe", "powershell.exe", "powershell_ise.exe", "pwsh.exe", "regedit.exe", "reg.exe",
    "mmc.exe", "msiexec.exe", "wscript.exe", "cscript.exe", "mshta.exe", "taskmgr.exe",
    "control.exe", "gpedit.msc", "sc.exe", "net.exe", "net1.exe", "bcdedit.exe", "diskpart.exe",
    "winget.exe", "regsvr32.exe", "certutil.exe", "bitsadmin.exe", "wmic.exe",
]

RULE_TYPES = {"Path", "Folder", "Hash", "Publisher"}


def rule(name, rtype, value):
    return {"Id": uuid.uuid4().hex, "Name": name, "Type": rtype, "Value": value, "Enabled": True}


# Фонови програми на Windows, които се спират тихо (без съобщение), ако не са разрешени
SILENT_BLOCK = ("copilotapp.exe", "copilotapphost.exe", "onedrive.exe", "winstore.app.exe")


# Сайтове за възрастни - забранени за учениците по подразбиране (готов списък и в конзолата).
ADULT_SITES = (
    "xxx", "porn", "sex", "adult", "pornhub.com", "xvideos.com", "xnxx.com", "xhamster.com", "redtube.com", "youporn.com", "tube8.com", "spankbang.com", "eporner.com", "beeg.com", "tnaflix.com", "youjizz.com", "motherless.com", "porn.com", "porntrex.com", "hqporner.com", "txxx.com", "upornia.com", "xozilla.com", "fapster.xxx", "brazzers.com", "bangbros.com", "realitykings.com", "naughtyamerica.com", "chaturbate.com", "stripchat.com", "bongacams.com", "livejasmin.com", "cam4.com", "camsoda.com", "myfreecams.com", "onlyfans.com", "fansly.com", "manyvids.com", "rule34.xxx", "e-hentai.org", "nhentai.net", "hanime.tv", "hentaihaven.xxx", "literotica.com", "adultfriendfinder.com",
)


def default_policy() -> dict:
    base_rules = [
        rule("AppGuard", "Folder", r"%ProgramFiles%\AppGuard" + "\\"),
        rule("Windows Defender", "Folder", r"%ProgramFiles%\Windows Defender" + "\\"),
        rule("Windows Defender Platform", "Folder", r"%ProgramData%\Microsoft\Windows Defender\Platform" + "\\"),
        rule("Microsoft Edge WebView2", "Folder", r"%ProgramFiles(x86)%\Microsoft\EdgeWebView" + "\\"),
        rule("Microsoft Edge Update", "Folder", r"%ProgramFiles(x86)%\Microsoft\EdgeUpdate" + "\\"),
        rule("Microsoft Common Files", "Folder", r"%ProgramFiles%\Common Files\microsoft shared" + "\\"),
        rule("Windows shell components", "Folder", r"%ProgramFiles%\WindowsApps\MicrosoftWindows."),
        rule("Windows App Runtime", "Folder", r"%ProgramFiles%\WindowsApps\Microsoft.WindowsAppRuntime."),
        rule("Calculator", "Folder", r"%ProgramFiles%\WindowsApps\Microsoft.WindowsCalculator_"),
        rule("Notepad", "Folder", r"%ProgramFiles%\WindowsApps\Microsoft.WindowsNotepad_"),
        rule("Paint", "Folder", r"%ProgramFiles%\WindowsApps\Microsoft.Paint_"),
        rule("Photos", "Folder", r"%ProgramFiles%\WindowsApps\Microsoft.Windows.Photos_"),
        rule("Snipping Tool", "Folder", r"%ProgramFiles%\WindowsApps\Microsoft.ScreenSketch_"),
        rule("Windows Security", "Folder", r"%ProgramFiles%\WindowsApps\Microsoft.SecHealthUI_"),
    ]
    edge = r"%ProgramFiles(x86)%\Microsoft\Edge\Application" + "\\"
    return {
        "Enforce": False,
        "Language": "bg",
        "DefaultProfileId": "students",
        "AdministratorsProfileId": "admins",
        "Profiles": [
            {"Id": "base", "Name": "Base", "Mode": "Restricted", "BlockSystemTools": False, "SystemTools": [], "Rules": base_rules},
            {"Id": "admins", "Name": "Администратори / Administrators", "Mode": "Unrestricted", "BlockSystemTools": False, "SystemTools": [], "Rules": []},
            {"Id": "staff", "Name": "Персонал / Staff", "Mode": "Restricted", "BlockSystemTools": True,
             "SystemTools": list(SYSTEM_TOOLS), "Rules": [rule("Microsoft Edge", "Folder", edge)]},
            {"Id": "students", "Name": "Ученици / Students", "Mode": "Restricted", "BlockSystemTools": True,
             "SystemTools": list(SYSTEM_TOOLS), "Rules": [rule("Microsoft Edge", "Folder", edge)],
             "WebFilter": True, "SafeSearch": True, "BlockPrivateBrowsing": True, "MonitorKeywords": True,
             "BlockedSites": list(ADULT_SITES), "AllowedSites": [], "AllowOnlyListed": False},
        ],
        "Keywords": [],
        "SilentBlock": list(SILENT_BLOCK),
        "Assignments": [],
        "Support": {"Company": "", "Phone": "", "Email": "", "Website": "", "MessageBg": "", "MessageEn": ""},
    }


def _s(v, maxlen=2000):
    return str(v)[:maxlen] if v is not None else ""


def _list(v, maxlen, maxitems):
    out = []
    for x in (v or [])[:maxitems]:
        s = str(x).strip()[:maxlen]
        if s and s.lower() not in (o.lower() for o in out):
            out.append(s)
    return out


def normalize_site(s: str) -> str:
    """'https://www.YouTube.com/' -> 'www.youtube.com' (същото като на клиента)."""
    s = str(s).strip().lower()
    if "://" in s:
        s = s.split("://", 1)[1]
    s = s.rstrip("/")
    return "" if (not s or " " in s or len(s) > 500) else s


def _sites(v):
    out = []
    for x in (v or [])[:2000]:
        n = normalize_site(x)
        if n and n not in out:
            out.append(n)
    return out


def sanitize(p: dict) -> dict:
    """Пропуска само познатите полета (сървърът не управлява паролата и връзката)."""
    if not isinstance(p, dict):
        raise ValueError("policy must be an object")
    out = {
        "Enforce": bool(p.get("Enforce")),
        # Авто-разпращане: при запазване веднага да се каже на компютрите да се обновят (по подразбиране включено)
        "AutoPush": p.get("AutoPush", True) is not False,
        "Language": "en" if p.get("Language") == "en" else "bg",
        "DefaultProfileId": _s(p.get("DefaultProfileId"), 64),
        "AdministratorsProfileId": _s(p.get("AdministratorsProfileId"), 64),
        "Profiles": [],
        "Assignments": [],
        "Support": {},
        "Keywords": _list(p.get("Keywords"), 100, 500),
        # По-стари политики нямат това поле - тогава важи стандартният списък
        "SilentBlock": _list(p.get("SilentBlock"), 100, 200) if "SilentBlock" in p else list(SILENT_BLOCK),
    }
    ids = set()
    for pr in p.get("Profiles") or []:
        pid = _s(pr.get("Id"), 64) or uuid.uuid4().hex[:12]
        if pid in ids:
            continue
        ids.add(pid)
        rules = []
        for r in pr.get("Rules") or []:
            if r.get("Type") not in RULE_TYPES or not r.get("Value"):
                continue
            rules.append({"Id": _s(r.get("Id"), 64) or uuid.uuid4().hex, "Name": _s(r.get("Name"), 200),
                          "Type": r["Type"], "Value": _s(r.get("Value"), 1000), "Enabled": r.get("Enabled", True) is not False})
        out["Profiles"].append({
            "Id": pid,
            "Name": _s(pr.get("Name"), 200) or pid,
            "Mode": "Unrestricted" if pr.get("Mode") == "Unrestricted" else "Restricted",
            "BlockSystemTools": bool(pr.get("BlockSystemTools")),
            "SystemTools": [_s(t, 100) for t in (pr.get("SystemTools") or []) if str(t).strip()],
            "Rules": rules,
            "WebFilter": bool(pr.get("WebFilter")),
            "BlockedSites": _sites(pr.get("BlockedSites")),
            "AllowedSites": _sites(pr.get("AllowedSites")),
            "AllowOnlyListed": bool(pr.get("AllowOnlyListed")),
            "SafeSearch": bool(pr.get("SafeSearch")),
            "BlockPrivateBrowsing": bool(pr.get("BlockPrivateBrowsing")),
            "MonitorKeywords": bool(pr.get("MonitorKeywords")),
        })
    if "base" not in ids:
        out["Profiles"].insert(0, copy.deepcopy(default_policy()["Profiles"][0]))
    for a in p.get("Assignments") or []:
        if a.get("ProfileId") not in ids:
            continue
        out["Assignments"].append({"Sid": _s(a.get("Sid"), 200), "Account": _s(a.get("Account"), 200),
                                   "IsGroup": bool(a.get("IsGroup")), "ProfileId": a["ProfileId"]})
    s = p.get("Support") or {}
    for k in ("Company", "Phone", "Email", "Website", "MessageBg", "MessageEn"):
        out["Support"][k] = _s(s.get(k), 2000)
    return out


def from_snapshot(snapshot: dict) -> dict:
    """Политика от компютър -> групова политика. Присвояванията по SID важат само за този компютър,
    затова се превръщат в присвоявания по име на акаунт."""
    p = sanitize(snapshot)
    for a in p["Assignments"]:
        if a["Account"] and not a["IsGroup"]:
            a["Account"] = a["Account"].split("\\")[-1]
            a["Sid"] = ""
    p["Assignments"] = [a for a in p["Assignments"] if not a["Sid"] or a["IsGroup"] is False]
    return p
