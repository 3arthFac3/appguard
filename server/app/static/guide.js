// EduSafe Console - страница „Помощ": ръководство за администратора.
// © NV Technology LTD & TSN
"use strict";

// Всеки раздел: id, заглавие и съдържание (масив от абзаци/списъци).
// "{SERVER}" се заменя с адреса на конзолата, "{TEACHER}" - с адреса на учителския вход.
const GUIDE = {
  bg: {
    title: "Помощ",
    lead: "Всичко, което ви трябва, за да добавите ново училище, да инсталирате EduSafe на компютрите и да ги поддържате.",
    toc: "Съдържание",
    quick_schools: "Бързо инсталиране",
    quick_hint: "Изберете училище, за да получите готовия ред за инсталиране на компютрите му.",
    dl_title: "Файл за инсталиране (двоен клик)",
    dl_hint: "Свалете файла и го пуснете на компютъра – от флашка, споделена папка или като го свалите направо там. Сам иска администраторски права и инсталира EduSafe в избраното училище.",
    dl_school: "Училище", dl_room: "Кабинет", dl_enforce: "Блокиране веднага",
    dl_student: "Ученически компютър", dl_teacher: "Учителски компютър",
    dl_note: "Учителският компютър отива в група „Учителски компютри“ в режим наблюдение. При отваряне Windows може да попита „Да се изпълни ли файлът?“ – изберете „Изпълни“, после „Да“ за администраторски права.",
    dl_teacher_group: "Учителски компютри", dl_file_student: "EduSafe-ученик", dl_file_teacher: "EduSafe-учител",
    no_schools: "Още няма добавени училища. Добавете първо училище от „Училища“.",
    sections: [
      { id: "start", h: "1. Ново училище – от нулата до работещи компютри", body: [
        ["ol",
          "„Училища“ → напишете името на училището → „Добави“.",
          "Задайте акаунтите в Windows (прозорецът се отваря сам): ученически и учителски акаунт с пароли. EduSafe ги създава на всеки компютър.",
          "„Инсталиране“ до училището → въведете кабинета (напр. „Кабинет 1“) → копирайте реда.",
          "На всеки компютър в кабинета пуснете реда в PowerShell като администратор (вижте т. 2).",
          "До минута компютърът се появява в „Компютри“, в избрания кабинет.",
          "Настройте политиката на кабинета (т. 3) и включете „Блокиране“.",
          "Издайте лиценз на училището (т. 6) – иначе след 14 дни пробен период компютрите спират да блокират.",
          "Създайте учителите (т. 5) и им дайте адреса за вход."],
      ]},
      { id: "install", h: "2. Инсталиране на компютър", body: [
        "Изисквания: Windows 10 или 11, акаунт с администраторски права, интернет връзка до {SERVER}.",
        "Най-лесно: в началото на тази страница („Файл за инсталиране“) свалете файла за ученически или учителски компютър и го пуснете с двоен клик на компютъра. Или ръчно:",
        ["ol",
          "Влезте в Windows с администраторски акаунт.",
          "Десен бутон върху „Старт“ → „Терминал (администратор)“ или „Windows PowerShell (администратор)“.",
          "Поставете реда от „Инсталиране“ (десен бутон в прозореца поставя) и натиснете Enter.",
          "Изчакайте „EduSafe е инсталиран“. Програмата се сваля от конзолата и целостта ѝ се проверява преди инсталиране.",
          "Проверете в „Компютри“, че компютърът е „на линия“."],
        "Отметката „Блокиране веднага“: без нея компютърът първо само наблюдава (нищо не спира, но записва какво се пуска). Така можете да видите кои програми ползват в кабинета и да ги разрешите, преди да включите блокирането.",
        "Един и същ ред важи за всички компютри в кабинета. За друг кабинет сменете името в „Инсталиране“ и копирайте новия ред.",
        "Нова версия на EduSafe: пуснете същия ред отново на компютъра – програмата се обновява, настройките остават.",
        "Без интернет към конзолата: „Инсталиране“ → „Другият начин: от папка“ – копирате папката с EduSafe на флашка и пускате install.ps1 от нея.",
      ]},
      { id: "panel", h: "3. Панелът „EduSafe Admin“ на компютъра", body: [
        "Освен тази конзола (с която управлявате всички училища отдалечено), на всеки компютър се инсталира и локален панел „EduSafe – Администриране“ (AppGuardAdmin.exe). С него се настройва самият компютър на място – без интернет и без конзолата.",
        "Кога се появява: инсталира се автоматично заедно с EduSafe – не се сваля отделно. Намира се в C:\\Program Files\\AppGuard\\ и се отваря от пряк път „EduSafe Admin“ в менюто „Старт“.",
        "Защитен е двойно, затова ученик не може да го отвори:",
        ["ul",
          "Иска администраторски права – при отваряне Windows пита „Да“ (UAC).",
          "Иска локална администраторска парола; при първото пускане сам кара да я зададете.",
          "Файловете са в Program Files, където обикновените потребители нямат право да ги променят."],
        "Какво се прави през него (разделите най-горе):",
        ["ul",
          "„Профили и програми“ – режим (само разрешените програми или само наблюдение), блокиране на системните инструменти (cmd, PowerShell, regedit…) и списък с разрешени програми за всеки профил (Базови, Администратори, Персонал, Ученици). Програми се добавят от инсталираните, по файл, по папка или с ръчно правило.",
          "„Потребители“ – Windows акаунтите на компютъра (ученик/учител) и паролите им.",
          "„Настройки“ – уеб филтър, думи за сигнали, свързване с конзолата, език.",
          "„Събития“ – локален дневник: какво е било спряно и кой кога е влизал.",
          "„Лиценз“ – поставяне и проверка на лиценза на училището."],
        "Кога е по-удобен локалният панел вместо конзолата:",
        ["ul",
          "за да подготвите един компютър-образец на място – после с „Вземи от компютър“ в конзолата копирате настройките му в целия кабинет;",
          "когато компютърът няма интернет до конзолата;",
          "за бърза промяна директно на самата машина."],
        "Промените оттук важат само за този компютър. Управлението от конзолата важи за всички компютри в кабинета наведнъж.",
      ]},
      { id: "policy", h: "4. Кабинети и политика (какво е разрешено)", body: [
        "Всеки кабинет има своя политика: кои програми и сайтове са разрешени и за кои акаунти. Отваря се от „Училища“ → училището → кабинета.",
        ["ul",
          "„Общи“ – режим (наблюдение или блокиране), език на съобщенията.",
          "„Профили“ – списъци с разрешени програми. Ученическият профил е строг; „Персонал“ и администраторите обикновено са без ограничения.",
          "„Уеб филтър“ – разрешени или забранени сайтове и забранени думи.",
          "„Потребители“ – кой акаунт с кой профил работи.",
          "„Поддръжка“ – текст на съобщенията. Данните за контакт се вземат от „Настройки“ → „Фирми за поддръжка“."],
        "Най-бързият начин да съберете разрешените програми: оставете кабинета в режим наблюдение един-два дни, после отворете „Събития“ – до всяка програма, която би била спряна, има бутон „Разреши“.",
        "„Вземи от компютър“ копира настройките от компютър, който вече е настроен на място с EduSafe Admin.",
        "След „Запази“ компютрите получават новата политика до няколко минути.",
      ]},
      { id: "remote", h: "5. Управление от конзолата", body: [
        "От „Компютри“ (или за цял кабинет наведнъж) можете да:",
        ["ul",
          "изпратите съобщение на екрана;",
          "заключите и отключите компютъра (напр. по време на контролно);",
          "гледате екрана на живо;",
          "отпишете потребителя, рестартирате или изключите компютъра."],
        "„Сигнали“ показва опити за забранени сайтове и думи. Червената точка в менюто показва нови сигнали.",
      ]},
      { id: "teachers", h: "6. Учители", body: [
        "„Училища“ → щракнете името на училището → „Учители“ → „Нов учител“: потребителско име, име, парола и кабинетът му.",
        "Учителят влиза на {TEACHER} със своето име и парола. Вижда само своите кабинети и може да заключва, отключва и праща съобщения. Не вижда настройките и другите училища.",
        "Ако учител не може да влезе, но в режим „инкогнито“ може – браузърът попълва запазена администраторска парола. Нека изтрие запазената парола за този сайт.",
      ]},
      { id: "license", h: "7. Лиценз", body: [
        "Без лиценз компютрите работят 14 дни в пробен период, после спират да блокират.",
        ["ol",
          "„Училища“ → „Лиценз…“ до училището.",
          "Попълнете брой компютри и дата на изтичане.",
          "Изберете файла с ключа (appguard-license-private.xml от флашката) → „Подпиши и издай“."],
        "Ключът не се качва никъде – подписването става в браузъра ви. Пазете файла само на флашката и на вашия лаптоп; който има ключа, може да издава лицензи.",
        "Лицензът е обвързан с тази конзола: не важи на друг сървър, а компютрите го приемат само ако са свързани с тази конзола.",
        "Всички издадени лицензи се виждат в „Настройки“ → „Лицензи“.",
      ]},
      { id: "settings", h: "8. Настройки", body: [
        ["ul",
          "„Фирми за поддръжка“ – до две фирми с телефон, имейл и уебсайт. Показват се на компютрите при блокирана програма или сайт, на заключения екран и в „Помощ“ от иконата до часовника.",
          "„Администратори“ – добавяне и премахване на администратори на конзолата. Всеки има свое име и парола (поне 10 знака).",
          "Смяна на собствената парола."],
      ]},
      { id: "remove", h: "9. Премахване от компютър", body: [
        "Като администратор на компютъра пуснете в PowerShell:",
        ["code", "powershell -ExecutionPolicy Bypass -File \"C:\\Program Files\\AppGuard\\uninstall.ps1\""],
        "С -RemoveData се изтриват и настройките и дневниците. После изтрийте компютъра от „Компютри“, за да освободи място в лиценза.",
      ]},
      { id: "trouble", h: "10. Чести проблеми", body: [
        ["dl",
          ["Компютърът не се появява в конзолата", "Проверете дали PowerShell е пуснат като администратор, дали компютърът има интернет и дали ключът е на правилното училище. Ако ключът е сменен с „Нов ключ“, старият ред не работи – копирайте новия."],
          ["„Стартирайте PowerShell като администратор“", "Затворете прозореца и го отворете с десен бутон → „Като администратор“."],
          ["Грешка при сваляне на стари Windows 10", "Инсталирайте всички обновления на Windows и опитайте пак, или ползвайте инсталиране от папка."],
          ["Компютърът е „извън линия“", "Изключен е или няма интернет. Командите ще се изпълнят, когато се свърже отново."],
          ["Ученикът вижда „Програмата не е одобрена“", "Програмата не е в разрешените за кабинета. Разрешете я в политиката („Профили“) или с „Разреши“ в „Събития“."],
          ["„Невалиден лиценз“", "Изтекъл, за повече компютри, или издаден за друга конзола. Издайте нов от „Лиценз…“."],
          ["Не мога да вляза като администратор", "След 10 грешни опита входът се блокира за 15 минути от този адрес. Изчакайте или влезте от друг администраторски акаунт."],
          ["Забравена парола на ученическия или учителския акаунт", "„Училища“ → „Акаунти“ → задайте нова парола. Компютрите я прилагат до няколко минути."]],
      ]},
    ],
  },
  en: {
    title: "Help",
    lead: "Everything you need to add a new school, install EduSafe on its computers and keep them running.",
    toc: "Contents",
    quick_schools: "Quick install",
    quick_hint: "Pick a school to get the ready-made install line for its computers.",
    dl_title: "Install file (double-click)",
    dl_hint: "Download the file and run it on the computer – from a USB stick, a shared folder or by downloading it there. It asks for administrator rights and installs EduSafe for the chosen school.",
    dl_school: "School", dl_room: "Classroom", dl_enforce: "Enforce immediately",
    dl_student: "Student computer", dl_teacher: "Teacher computer",
    dl_note: "The teacher computer goes to the group “Teacher computers” in audit mode. Windows may ask whether to run the file – choose “Run”, then “Yes” for administrator rights.",
    dl_teacher_group: "Teacher computers", dl_file_student: "EduSafe-student", dl_file_teacher: "EduSafe-teacher",
    no_schools: "No schools yet. Add a school first under “Schools”.",
    sections: [
      { id: "start", h: "1. New school – from zero to working computers", body: [
        ["ol",
          "“Schools” → type the school name → “Add”.",
          "Set the Windows accounts (the dialog opens by itself): a student and a teacher account with passwords. EduSafe creates them on every computer.",
          "“Install” next to the school → enter the classroom (e.g. “Room 1”) → copy the line.",
          "Run the line on each computer in PowerShell as administrator (see 2).",
          "Within a minute the computer appears under “Computers”, in the chosen classroom.",
          "Set the classroom policy (3) and switch on “Enforce”.",
          "Issue a license for the school (6) – otherwise computers stop blocking after the 14-day trial.",
          "Create the teachers (5) and give them the sign-in address."],
      ]},
      { id: "install", h: "2. Installing on a computer", body: [
        "Requirements: Windows 10 or 11, an administrator account, internet access to {SERVER}.",
        "Easiest: at the top of this page (“Install file”) download the file for a student or teacher computer and double-click it on the computer. Or manually:",
        ["ol",
          "Sign in to Windows with an administrator account.",
          "Right-click “Start” → “Terminal (Admin)” or “Windows PowerShell (Admin)”.",
          "Paste the line from “Install” (right-click pastes) and press Enter.",
          "Wait for “EduSafe installed”. The program is downloaded from the console and its integrity is checked before installing.",
          "Check under “Computers” that the computer is online."],
        "“Enforce immediately”: without it the computer only audits at first (blocks nothing but records what runs), so you can allow the programs the classroom uses before enforcing.",
        "The same line works for every computer in the classroom. For another classroom change the name in “Install” and copy the new line.",
        "New EduSafe version: run the same line again – the program updates, settings are kept.",
        "No internet to the console: “Install” → “The other way: from a folder” – copy the EduSafe folder on a USB stick and run install.ps1 from it.",
      ]},
      { id: "panel", h: "3. The “EduSafe Admin” panel on the computer", body: [
        "Besides this console (which manages all schools remotely), every computer also installs a local panel “EduSafe – Administration” (AppGuardAdmin.exe). It configures that one computer on the spot – without internet and without the console.",
        "When it appears: it is installed automatically together with EduSafe – not downloaded separately. It lives in C:\\Program Files\\AppGuard\\ and opens from the “EduSafe Admin” shortcut in the Start menu.",
        "It is doubly protected, so a student cannot open it:",
        ["ul",
          "It requires administrator rights – Windows asks “Yes” (UAC) when opening.",
          "It asks for a local administrator password; on first run it makes you set one.",
          "The files are in Program Files, where ordinary users cannot change them."],
        "What you do through it (the tabs at the top):",
        ["ul",
          "“Profiles & programs” – mode (allowed programs only, or audit only), blocking system tools (cmd, PowerShell, regedit…) and the list of allowed programs per profile (Base, Administrators, Staff, Students). Programs are added from the installed ones, by file, by folder or with a manual rule.",
          "“Users” – the computer’s Windows accounts (student/teacher) and their passwords.",
          "“Settings” – web filter, alert words, connection to the console, language.",
          "“Events” – a local log: what was stopped and who signed in when.",
          "“License” – apply and check the school’s license."],
        "When the local panel is handier than the console:",
        ["ul",
          "to prepare one reference computer on site – then copy its settings into the whole classroom with “Copy from computer” in the console;",
          "when the computer has no internet to the console;",
          "for a quick change directly on the machine itself."],
        "Changes made here apply to this computer only. Managing from the console applies to all computers in the classroom at once.",
      ]},
      { id: "policy", h: "4. Classrooms and policy (what is allowed)", body: [
        "Each classroom has its own policy: which programs and sites are allowed, and for which accounts. Open it from “Schools” → the school → the classroom.",
        ["ul",
          "“General” – mode (audit or enforce), message language.",
          "“Profiles” – lists of allowed programs. The student profile is strict; “Staff” and administrators are usually unrestricted.",
          "“Web filter” – allowed or blocked sites and blocked words.",
          "“Users” – which account uses which profile.",
          "“Support” – message text. Contact details come from “Settings” → “Support companies”."],
        "Fastest way to collect allowed programs: leave the classroom in audit mode for a day or two, then open “Events” – every program that would have been stopped has an “Allow” button.",
        "“Copy from computer” copies the settings of a computer already configured locally with EduSafe Admin.",
        "After “Save” computers receive the new policy within a few minutes.",
      ]},
      { id: "remote", h: "5. Remote control", body: [
        "From “Computers” (or a whole classroom at once) you can:",
        ["ul", "show a message on screen;", "lock and unlock the computer (e.g. during a test);", "watch the screen live;", "sign the user out, restart or shut down."],
        "“Alerts” shows attempts at blocked sites and words. The red dot in the menu marks new alerts.",
      ]},
      { id: "teachers", h: "6. Teachers", body: [
        "“Schools” → click the school name → “Teachers” → “New teacher”: username, name, password and their classroom.",
        "Teachers sign in at {TEACHER}. They see only their classrooms and can lock, unlock and send messages; they do not see settings or other schools.",
        "If a teacher cannot sign in but can in an incognito window, the browser is filling in a saved administrator password – delete the saved password for this site.",
      ]},
      { id: "license", h: "7. License", body: [
        "Without a license computers run a 14-day trial, then stop blocking.",
        ["ol", "“Schools” → “License…” next to the school.", "Enter the number of computers and the expiry date.", "Choose the key file (appguard-license-private.xml from the USB stick) → “Sign and issue”."],
        "The key is never uploaded – signing happens in your browser. Keep the file only on the USB stick and your laptop; whoever has it can issue licenses.",
        "The license is bound to this console: it is not valid on another server, and computers accept it only when connected to this console.",
        "All issued licenses are listed under “Settings” → “Licences”.",
      ]},
      { id: "settings", h: "8. Settings", body: [
        ["ul",
          "“Support companies” – up to two companies with phone, e-mail and website, shown on computers for a blocked program or site, on the lock screen and in “Help” from the tray icon.",
          "“Administrators” – add and remove console administrators, each with their own name and password (at least 10 characters).",
          "Change your own password."],
      ]},
      { id: "remove", h: "9. Removing from a computer", body: [
        "As an administrator on the computer run in PowerShell:",
        ["code", "powershell -ExecutionPolicy Bypass -File \"C:\\Program Files\\AppGuard\\uninstall.ps1\""],
        "Add -RemoveData to delete settings and logs too. Then delete the computer under “Computers” to free its place in the license.",
      ]},
      { id: "trouble", h: "10. Common problems", body: [
        ["dl",
          ["The computer does not appear in the console", "Check that PowerShell runs as administrator, the computer has internet and the key belongs to the right school. If the key was replaced with “New key”, the old line no longer works – copy the new one."],
          ["“Run PowerShell as administrator”", "Close the window and open it with right-click → “Run as administrator”."],
          ["Download error on old Windows 10", "Install all Windows updates and try again, or install from a folder."],
          ["The computer is offline", "It is off or has no internet. Commands run when it connects again."],
          ["The student sees “This program is not approved”", "The program is not allowed for the classroom. Allow it in the policy (“Profiles”) or with “Allow” under “Events”."],
          ["“Invalid license”", "Expired, for more computers, or issued for another console. Issue a new one from “License…”."],
          ["Cannot sign in as administrator", "After 10 wrong attempts sign-in is blocked for 15 minutes from that address. Wait or use another administrator account."],
          ["Forgotten student or teacher account password", "“Schools” → “Accounts” → set a new password. Computers apply it within a few minutes."]],
      ]},
    ],
  },
};

async function viewHelp() {
  const G = GUIDE[lang] || GUIDE.bg;
  const fill = (s) => s.replace(/\{SERVER\}/g, location.origin).replace(/\{TEACHER\}/g, location.origin + "/teacher");
  const block = (b) => {
    if (typeof b === "string") return h("p", {}, fill(b));
    const [kind, ...items] = b;
    if (kind === "ol" || kind === "ul") return h(kind, {}, items.map((x) => h("li", {}, fill(x))));
    if (kind === "code") return h("pre", { class: "guide-code" }, items[0]);
    if (kind === "dl") return h("dl", { class: "guide-dl" }, items[0].flatMap(([q, a]) => [h("dt", {}, q), h("dd", {}, fill(a))]));
    return null;
  };
  let clients = [];
  try { clients = await api("GET", "/api/admin/clients"); } catch (e) { if (e.message === "401") return; }
  const quick = h("div", { class: "panel guide-quick" },
    h("h3", { style: "margin-top:0" }, G.quick_schools),
    h("p", { class: "muted small" }, G.quick_hint),
    clients.length
      ? h("div", { class: "row wrap" }, clients.map((c) => h("button", { onclick: () => installDialog(c) }, "⬇ " + c.name)))
      : h("p", {}, G.no_schools));
  const dl = clients.length ? installFilePanel(G, clients) : null;
  const secs = G.sections.map((s) => h("section", { class: "panel guide-sec", id: "g-" + s.id }, h("h2", {}, s.h), s.body.map(block)));
  const toc = h("div", { class: "panel guide-toc" }, h("h3", { style: "margin-top:0" }, G.toc),
    h("ol", {}, G.sections.map((s, i) => h("li", {}, h("a", { href: "javascript:void 0",
      onclick: () => secs[i].scrollIntoView({ behavior: "smooth", block: "start" }) }, s.h.replace(/^\d+\.\s*/, ""))))));
  layout("help", [h("h1", {}, G.title), h("p", { class: "muted" }, G.lead),
    dl, h("div", { class: "guide-top" }, toc, quick), ...secs]);
}

// Файл .cmd, който сам иска администраторски права и пуска реда за инсталиране.
// Командата за PowerShell е в -EncodedCommand (UTF-16LE, base64), за да няма кирилица и кавички в .cmd файла.
function installCmd(key, group, enforce) {
  const o = location.origin, g = group.replace(/'/g, "''");
  const ps = `& ([scriptblock]::Create((irm ${o}/enroll.ps1))) -ServerUrl ${o} -Key ${key} -Group '${g}'${enforce ? " -Enforce" : ""}`;
  const bytes = new Uint8Array(ps.length * 2);
  for (let i = 0; i < ps.length; i++) { const c = ps.charCodeAt(i); bytes[2 * i] = c & 255; bytes[2 * i + 1] = c >> 8; }
  let bin = ""; bytes.forEach((b) => (bin += String.fromCharCode(b)));
  return ["@echo off",
    "rem EduSafe install. Console: " + o,
    "net session >nul 2>&1",
    "if errorlevel 1 (",
    "  powershell -NoProfile -Command \"Start-Process -FilePath '%~f0' -Verb RunAs\"",
    "  exit /b",
    ")",
    "powershell -NoProfile -ExecutionPolicy Bypass -EncodedCommand " + btoa(bin),
    "echo.",
    "pause", ""].join("\r\n");
}

function installFilePanel(G, clients) {
  const sel = h("select", {}, clients.map((c) => h("option", { value: c.id }, c.name)));
  const room = h("input", { type: "text", value: "Кабинет 1", maxlength: 100 });
  const enf = h("input", { type: "checkbox" });
  const save = (teacher) => {
    const c = clients.find((x) => String(x.id) === sel.value);
    const group = teacher ? G.dl_teacher_group : (room.value.trim() || "Кабинет 1");
    const text = installCmd(c.enrollment_key, group, !teacher && enf.checked);
    const a = h("a", { href: URL.createObjectURL(new Blob([text], { type: "application/octet-stream" })),
      download: `${teacher ? G.dl_file_teacher : G.dl_file_student}-${c.name.replace(/[\\/:*?"<>|]+/g, "").trim()}.cmd` });
    document.body.append(a); a.click(); setTimeout(() => { URL.revokeObjectURL(a.href); a.remove(); }, 1000);
  };
  return h("div", { class: "panel guide-dl-panel" },
    h("h3", { style: "margin-top:0" }, G.dl_title),
    h("p", { class: "muted small" }, G.dl_hint),
    h("div", { class: "row wrap" },
      h("label", { class: "f" }, h("span", {}, G.dl_school), sel),
      h("label", { class: "f" }, h("span", {}, G.dl_room), room),
      h("label", { class: "f", style: "align-self:end" }, h("span", {}, enf, " " + G.dl_enforce))),
    h("div", { class: "row wrap", style: "margin-top:10px" },
      h("button", { class: "primary", onclick: () => save(false) }, "⬇ " + G.dl_student),
      h("button", { onclick: () => save(true) }, "⬇ " + G.dl_teacher)),
    h("p", { class: "muted small", style: "margin-bottom:0" }, G.dl_note));
}
