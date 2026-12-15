// AppGuard Console - обяснения при задържане на мишката върху име на поле, колона, бутон или раздел.
// Ключовете са същите като в преводите (T) в app.js. Надписите с обяснение са с пунктирана линия.
"use strict";

const HELP = {
  bg: {
    // табло
    c_clients: "Брой организации (училища, офиси), които обслужвате.",
    c_devices: "Брой компютри с инсталиран AppGuard, регистрирани в конзолата.",
    c_online: "Компютри, които са се свързали със сървъра през последните няколко минути.",
    c_enforcing: "Компютри в режим „Блокиране“. Останалите само наблюдават и нищо не спират.",
    c_locked: "Компютри, заключени от конзолата. На екрана им стои екранът за заключване.",
    c_blocked: "Колко пъти за последните 24 часа е спряна неразрешена програма.",
    c_alerts: "Сигнали за забранени думи и сайтове за последните 24 часа.",

    // колони
    computer: "Името на компютъра в Windows.",
    user_now: "Потребителят, който в момента е влязъл в Windows на компютъра.",
    user: "Акаунтът в Windows – влезлият потребител или този, при когото е станало събитието.",
    client: "Организацията, към която е регистриран компютърът (по ключа за регистрация).",
    group: "Кабинетът или групата. Всички компютри в една група получават една и съща политика.",
    mode: "„Блокиране“ – неразрешените програми се спират. „Наблюдение“ – само се записват.",
    policy: "„актуална“ – компютърът има последната версия на политиката. „изчаква“ – ще я получи при следващата връзка.",
    last_seen: "Кога компютърът се е свързал последно със сървъра.",
    version: "Версията на AppGuard на компютъра.",
    time: "Кога е станало събитието (по часовника на компютъра).",
    action: "„Блокирано“ – програмата е спряна. „Наблюдение“ – щеше да бъде спряна. Сигналите са за думи и сайтове.",
    profile: "Профилът (ученици, персонал, администратори) определя какви програми и сайтове са разрешени.",
    app: "Името на програмата (файла), която е стартирана.",
    path: "Пълният път до файла на програмата.",
    enroll_key: "Ключът, който се въвежда на компютъра при инсталация, за да се регистрира към този клиент. Пазете го като парола.",
    ip: "Локалният IP адрес на компютъра в мрежата на училището.",
    nav_licenses: "Регистър на всички издадени лицензи – за кой клиент, за колко компютъра и до кога.",
    lic_limit: "Колко компютъра може да регистрира клиентът. 0 = без ограничение.",
    lic_expires: "След тази дата има още 14 дни гратисен период, после защитата на компютрите спира.",
    lic_customer: "Името, което се записва в лиценза и се вижда в админ панела на компютрите.",
    license: "Лицензът на клиента, издаден от вас с AppGuard-License.ps1. Компютрите го получават автоматично. Без лиценз компютърът работи 14 дни пробно, след това само наблюдава и не блокира нищо.",

    // информация за компютъра
    model: "Производител и модел на компютъра.",
    cpu: "Процесор.",
    ram: "Оперативна памет.",
    disk: "Размер и свободно място на системния диск.",
    serial: "Сериен номер от BIOS – полезен за гаранция и инвентаризация.",
    mac: "Физически адрес на мрежовата карта.",
    boot: "Кога компютърът е включен последно.",
    users_logged: "Всички потребители с отворена сесия в момента.",
    agent_ok: "Агентът показва съобщенията и следи браузъра. Ако липсва, AppGuard го пуска отново сам.",

    // действия
    act_lock: "Заключва компютъра с екран на AppGuard. Не може да се ползва, докато не го отключите от конзолата. Остава заключен и след рестарт.",
    act_unlock: "Маха заключването от конзолата.",
    act_lockscreen: "Заключва сесията на Windows (като Win+L). Потребителят влиза отново със своята парола.",
    act_logoff: "Затваря сесията на потребителя. Незапазената работа се губи.",
    act_restart: "Рестартира компютъра след зададените секунди. Потребителят вижда предупреждение.",
    act_shutdown: "Изключва компютъра след зададените секунди.",
    act_message: "Показва съобщение на екрана на всички влезли потребители.",
    act_sync: "Компютърът веднага взема последната политика и изпраща събитията си.",
    sync_now: "Компютърът веднага взема последната политика и изпраща събитията си.",

    // политика – раздели
    general: "Режим на защитата, език и кой профил за кого важи по подразбиране.",
    profiles: "Какви програми може да пуска всеки профил (ученици, персонал, администратори).",
    web_filter: "Забранени сайтове, безопасно търсене и сигнали за думи.",
    users: "Кой акаунт в Windows кой профил ползва.",
    support: "Данните на поддържащата фирма, които се показват в съобщенията.",

    // политика – общи
    protection: "Дали AppGuard спира неразрешените програми или само записва какво би спрял.",
    enforce_long: "Неразрешените програми се затварят веднага и потребителят вижда съобщение.",
    audit_long: "Нищо не се спира. Подходящо първите дни – виждате в „Събития“ какво би било блокирано и го разрешавате.",
    language: "Езикът на съобщенията, които виждат потребителите на компютрите.",
    default_profile: "Профилът за всички акаунти, които не са изброени в „Потребители“. Обикновено „Ученици“ – най-строгият.",
    admins_profile: "Профилът за локалните администратори на Windows. Обикновено „Без ограничения“, за да може фирмата да поддържа компютъра.",
    silent_block: "Програми, които Windows пуска сам. Ако не са разрешени, се спират тихо – без съобщение и без да пълнят събитията. Едно име на файл на ред.",

    // политика – профили
    restricted: "Пускат се само програмите от „Разрешени програми“ (плюс базовите за всички).",
    unrestricted: "Всичко е разрешено. За администратори.",
    base_profile: "Програми, разрешени за всички профили – Windows, антивирус, AppGuard. Не ги махайте.",
    block_tools: "Спира cmd, PowerShell, regedit, диспечера на задачите и др., дори да са в Windows. Препоръчва се за ученици.",
    rules: "Списък с програмите, които този профил може да пуска.",
    name: "Описателно име – само за вас.",
    type: "Как се разпознава програмата: по файл, по папка, по издател (цифров подпис) или по отпечатък на файла.",
    value: "Пътят, папката, издателят или отпечатъкът, според вида. Може с %ProgramFiles% и подобни.",
    Path: "Точно един файл, напр. C:\\Program Files\\App\\app.exe.",
    Folder: "Всички програми в папката и подпапките ѝ.",
    Publisher: "Всички програми, подписани от този издател – остават разрешени и след обновяване.",
    Hash: "Точно този файл (SHA-256). Ако се смени дори с един байт, вече не е разрешен.",

    // уеб филтър
    keywords: "Думи, при които учителят получава сигнал, ако ученик ги напише в браузъра. Една на ред; част от дума също се хваща.",
    wf_enable: "Включва забранените сайтове и останалите настройки по-долу за този профил.",
    wf_safe: "Търсачките показват само безопасни резултати и в YouTube се включва ограничен режим. Потребителят не може да го изключи.",
    wf_private: "Без частни прозорци и гост режим – иначе филтърът и сигналите се заобикалят.",
    wf_monitor: "Изпраща сигнал към конзолата при написана забранена дума.",
    wf_allowonly: "Всички сайтове са забранени, освен изброените в „Разрешени“. Подходящо за изпит или контролна.",
    wf_blocked: "Тези сайтове не се отварят. Забраната важи и за поддомейните (youtube.com спира и m.youtube.com).",
    wf_allowed: "Изключения – отварят се, дори да попадат в забранените или в режим „само разрешените“.",
    wf_presets: "Добавя готов списък със сайтове към забранените. Можете после да махнете отделни редове.",
    p_adult: "Най-известните сайтове за възрастни и всички домейни .xxx, .porn, .sex, .adult.",
    p_social: "Facebook, Instagram, TikTok, Snapchat, X, Reddit, Pinterest.",
    p_video: "YouTube, Twitch, Netflix, Vbox7, Kick.",
    p_games: "Roblox, Poki, CrazyGames, Miniclip, Y8, Friv, Steam, Epic Games и др.",
    p_chat: "Discord, WhatsApp Web, Messenger, Telegram Web, Viber.",

    // потребители и поддръжка
    account: "Името на акаунта в Windows (напр. Uchitel) или група. Важи на всички компютри в групата.",
    company: "Името на фирмата, която поддържа компютрите.",
    phone: "Телефон за връзка – показва се в съобщението при блокиране.",
    email: "Имейл за връзка – показва се в съобщението при блокиране.",
    website: "Уебсайт на фирмата.",
    msg_bg: "Ваш текст на съобщението при блокиране на български. Празно – стандартният текст.",
    msg_en: "Ваш текст на съобщението при блокиране на английски. Празно – стандартният текст.",
  },
  en: {
    c_clients: "Number of organisations (schools, offices) you support.",
    c_devices: "Computers with AppGuard registered in the console.",
    c_online: "Computers that contacted the server in the last few minutes.",
    c_enforcing: "Computers in Enforce mode. The others only audit and stop nothing.",
    c_locked: "Computers locked from the console.",
    c_blocked: "How many times a disallowed application was stopped in the last 24 hours.",
    c_alerts: "Keyword and website alerts in the last 24 hours.",
    computer: "The Windows computer name.",
    user_now: "The user currently signed in to Windows.",
    user: "The Windows account – the signed-in user, or the one the event happened under.",
    client: "The organisation the computer is registered to (by enrollment key).",
    group: "Classroom or group. All computers in a group get the same policy.",
    mode: "Enforce – disallowed apps are stopped. Audit – they are only logged.",
    policy: "Synced – the computer has the latest policy. Pending – it will get it on its next connection.",
    last_seen: "When the computer last contacted the server.",
    version: "AppGuard version on the computer.",
    time: "When the event happened (computer clock).",
    action: "Blocked – the app was stopped. Audit – it would have been stopped. Alerts are for keywords and websites.",
    profile: "The profile (students, staff, administrators) decides which apps and sites are allowed.",
    app: "The application (file) that was started.",
    path: "Full path to the application file.",
    enroll_key: "Entered on the computer during installation to register it with this client. Keep it like a password.",
    ip: "The computer's local IP address.",
    nav_licenses: "Register of all issued licences – for which client, how many computers and until when.",
    lic_limit: "How many computers the client may register. 0 = unlimited.",
    lic_expires: "After this date there is a 14-day grace period, then protection on the computers stops.",
    lic_customer: "The name written into the licence and shown in the admin panel on the computers.",
    license: "The client's licence, issued by you with AppGuard-License.ps1. Computers receive it automatically. Without a licence a computer runs a 14-day trial, then only audits and blocks nothing.",
    model: "Manufacturer and model.", cpu: "Processor.", ram: "Memory.", disk: "Size and free space of the system drive.",
    serial: "BIOS serial number – useful for warranty and inventory.", mac: "Network card hardware address.",
    boot: "When the computer was last started.", users_logged: "All users with an open session.",
    agent_ok: "The agent shows messages and watches the browser. If it is missing, AppGuard restarts it.",
    act_lock: "Locks the computer with the AppGuard screen until you unlock it from the console. Survives a restart.",
    act_unlock: "Removes the console lock.",
    act_lockscreen: "Locks the Windows session (like Win+L). The user signs in again with their password.",
    act_logoff: "Signs the user out. Unsaved work is lost.",
    act_restart: "Restarts the computer after the given seconds, with a warning.",
    act_shutdown: "Shuts the computer down after the given seconds.",
    act_message: "Shows a message on the screen of all signed-in users.",
    act_sync: "The computer fetches the latest policy and uploads its events now.",
    sync_now: "The computer fetches the latest policy and uploads its events now.",
    general: "Protection mode, language and default profiles.",
    profiles: "Which applications each profile may run.",
    web_filter: "Blocked websites, safe search and keyword alerts.",
    users: "Which Windows account uses which profile.",
    support: "Support company details shown in messages.",
    protection: "Whether AppGuard stops disallowed apps or only logs what it would stop.",
    enforce_long: "Disallowed apps are closed immediately and the user sees a message.",
    audit_long: "Nothing is stopped. Useful for the first days – see in Events what would be blocked and allow it.",
    language: "Language of the messages users see.",
    default_profile: "Profile for all accounts not listed under Users. Usually Students – the strictest.",
    admins_profile: "Profile for local Windows administrators. Usually Unrestricted, so the support company can maintain the PC.",
    silent_block: "Apps Windows starts by itself. If not allowed they are stopped quietly – no message, no event flood. One file name per line.",
    restricted: "Only the listed applications run (plus the base ones for everyone).",
    unrestricted: "Everything is allowed. For administrators.",
    base_profile: "Applications allowed for every profile – Windows, antivirus, AppGuard. Do not remove them.",
    block_tools: "Stops cmd, PowerShell, regedit, Task Manager etc., even though they are part of Windows. Recommended for students.",
    rules: "Applications this profile may run.",
    name: "A descriptive name, for you only.",
    type: "How the application is recognised: file, folder, publisher (digital signature) or file hash.",
    value: "The path, folder, publisher or hash, depending on the type. Variables like %ProgramFiles% work.",
    Path: "Exactly one file, e.g. C:\\Program Files\\App\\app.exe.",
    Folder: "All applications in the folder and its subfolders.",
    Publisher: "All applications signed by this publisher – stay allowed after updates.",
    Hash: "Exactly this file (SHA-256). Any change makes it disallowed.",
    keywords: "Words that alert the teacher when a student types them in the browser. One per line; partial words match too.",
    wf_enable: "Turns on blocked sites and the settings below for this profile.",
    wf_safe: "Search engines show only safe results and YouTube Restricted Mode is on. Users cannot turn it off.",
    wf_private: "No private windows or guest mode – otherwise the filter and alerts can be bypassed.",
    wf_monitor: "Sends an alert to the console when a listed keyword is typed.",
    wf_allowonly: "Every site is blocked except those under Allowed. Useful for exams.",
    wf_blocked: "These sites will not open. Subdomains are included (youtube.com also blocks m.youtube.com).",
    wf_allowed: "Exceptions – open even if blocked or in allow-only mode.",
    wf_presets: "Adds a ready-made list to the blocked sites. You can remove single lines afterwards.",
    p_adult: "The best-known adult sites plus every .xxx, .porn, .sex and .adult domain.",
    p_social: "Facebook, Instagram, TikTok, Snapchat, X, Reddit, Pinterest.",
    p_video: "YouTube, Twitch, Netflix, Vbox7, Kick.",
    p_games: "Roblox, Poki, CrazyGames, Miniclip, Y8, Friv, Steam, Epic Games and more.",
    p_chat: "Discord, WhatsApp Web, Messenger, Telegram Web, Viber.",
    account: "Windows account name (e.g. Uchitel) or group. Applies on every computer in the group.",
    company: "Name of the company supporting the computers.",
    phone: "Contact phone – shown in the block message.",
    email: "Contact e-mail – shown in the block message.",
    website: "Company website.",
    msg_bg: "Your own block message in Bulgarian. Empty – the standard text.",
    msg_en: "Your own block message in English. Empty – the standard text.",
  },
};

(function () {
  // Надписи, които са стойности, а не имена на полета, не получават обяснение
  const SKIP = "td, option, select, textarea, input, a, h1, h2, nav";
  let byText = null, byTextLang = null;

  function index() {
    if (byTextLang === lang) return byText;
    byText = new Map();
    const help = HELP[lang] || HELP.bg;
    for (const k of Object.keys(help)) {
      const txt = t(k);
      if (txt && txt !== k) byText.set(txt.trim(), help[k]);
    }
    byTextLang = lang;
    return byText;
  }

  function annotate(root) {
    const map = index();
    const walker = document.createTreeWalker(root, NodeFilter.SHOW_TEXT);
    for (let n = walker.nextNode(); n; n = walker.nextNode()) {
      const txt = n.nodeValue.trim();
      if (!txt) continue;
      const help = map.get(txt) || map.get(txt.replace(/^\+\s*/, ""));
      const el = n.parentElement;
      if (!help || !el || el.dataset.help || el.closest(SKIP) || el.closest("#help-tip")) continue;
      // Отметка в label - текстът е след нея; обяснението отива на целия label
      el.dataset.help = help;
      el.classList.add("has-help");
    }
  }

  const tip = document.createElement("div");
  tip.id = "help-tip";
  tip.setAttribute("role", "tooltip");
  document.addEventListener("DOMContentLoaded", () => document.body.append(tip));
  if (document.body) document.body.append(tip);

  // Обяснението излиза, след като мишката стои върху името HELP_DELAY милисекунди
  const HELP_DELAY = 4000;
  let current = null, timer = null;
  function hide() { clearTimeout(timer); timer = null; tip.classList.remove("show"); }
  function show(el) {
    tip.textContent = el.dataset.help;
    tip.classList.add("show");
    const r = el.getBoundingClientRect();
    const w = tip.offsetWidth, hgt = tip.offsetHeight;
    let x = Math.min(Math.max(8, r.left), window.innerWidth - w - 8);
    let y = r.bottom + 8;
    if (y + hgt > window.innerHeight - 8) y = r.top - hgt - 8;
    tip.style.left = x + "px";
    tip.style.top = Math.max(8, y) + "px";
  }
  document.addEventListener("mouseover", (e) => {
    const el = e.target.closest && e.target.closest("[data-help]");
    if (el === current) return;
    current = el;
    hide();
    if (el) timer = setTimeout(() => { if (current === el && el.isConnected) show(el); }, HELP_DELAY);
  });
  document.addEventListener("mousedown", () => { hide(); });
  window.addEventListener("scroll", () => { hide(); current = null; }, true);

  // Конзолата пренарежда страницата при всяка промяна - обясненията се добавят автоматично
  let pending = false;
  new MutationObserver(() => {
    if (pending) return;
    pending = true;
    setTimeout(() => { pending = false; annotate(document.body); }, 30);
  }).observe(document.documentElement, { childList: true, subtree: true, characterData: true });
  if (document.body) annotate(document.body);
})();
