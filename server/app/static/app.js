// EduSafe Console - уеб интерфейс (без външни библиотеки)
// © NV Technology LTD & TSN
"use strict";

// ------------------------------------------------------------------ преводи
const T = {
  bg: {
    login: "Вход", username: "Потребител", password: "Парола", signin: "Влез", logout: "Изход",
    menu: "Меню", close: "Затвори",
    al_title: "Вход в конзолата", al_lead: "Влезте с администраторския си акаунт.", al_show: "Покажи паролата", al_secure: "Защитена връзка",
    al_head: "Всички училищни компютри на едно място", al_sub: "Политики, лицензи и сигнали в реално време – от един браузър.",
    al_f1: "Компютри и зали", al_f1t: "Кой е онлайн, какво е пуснато, коя политика важи.", al_f2: "Сигнали на живо", al_f2t: "Забранени сайтове и думи – веднага в конзолата.", al_f3: "Учители", al_f3t: "Всеки учител управлява само своя кабинет.",
    silent_block: "Тихо блокиране (без съобщение) – фонови програми на Windows", silent_hint: "Ако тези програми не са разрешени, се спират, без да се показва съобщение. Windows ги пуска сам при влизане (Copilot, OneDrive, Microsoft Store) и иначе ученикът би виждал съобщение при всяко влизане.",
    auto_sync_title: "Автоматично разпращане", auto_sync: "При запазване веднага да се каже на компютрите да се обновят", auto_sync_hint: "Включено: при всяка промяна онлайн компютрите изтеглят новата политика до секунди. Изключено: прилагат я при редовната проверка (на всеки 5 минути).",
    nav_alerts: "Сигнали", web_filter: "Уеб филтър", Keyword: "Забранена дума", WebBlocked: "Забранен сайт",
    c_alerts: "Сигнали (24 ч.)", alerts_title: "Сигнали – думи и сайтове", all_events: "Всички", programs_only: "Само блокирани програми",
    web_only: "Само сигнали (думи и сайтове)", keyword: "Дума", typed: "Написано", site: "Сайт", browser: "Браузър",
    keywords: "Забранени думи (по една на ред)", keywords_hint: "Когато ученик напише някоя от тези думи в браузъра (търсачка, адресна лента), конзолата веднага показва сигнал: кой компютър, кой потребител, какво е написано и на кой сайт. Част от дума също се засича (напр. „оръж“ хваща „оръжие“, „оръжия“). Паролите никога не се четат.",
    wf_enable: "Включи уеб филтъра за този профил", wf_safe: "Задължително безопасно търсене (Google, Bing, YouTube)",
    wf_private: "Забрани InPrivate / инкогнито / гост режим (за да не се заобикаля филтърът)", wf_monitor: "Сигнализирай при забранени думи",
    wf_allowonly: "Разреши САМО сайтовете от списъка „Разрешени“ (напр. по време на изпит)",
    wf_blocked: "Забранени сайтове (по един на ред, напр. youtube.com или facebook.com/games)", wf_allowed: "Разрешени сайтове (изключения)",
    wf_presets: "Добави готов списък:", p_social: "Социални мрежи", p_video: "Видео", p_games: "Игри", p_chat: "Чат", p_adult: "Сайтове за възрастни",
    wf_hint: "Работи в Microsoft Edge, Google Chrome и Brave. Не разрешавайте други браузъри (напр. Firefox, Opera) в правилата на профила – иначе филтърът може да се заобиколи.",
    notif_on: "Известия на работния плот", notif_ok: "Известията са включени", new_alert: "Нов сигнал",
    nav_devices: "Компютри", nav_groups: "Групи и политики", nav_clients: "Училища", nav_events: "Събития", nav_settings: "Настройки", nav_help: "Помощ", nav_dashboard: "Табло", role_admin: "Администратор",
    set_lic_hint: "Лицензите на всички училища.", set_ev_hint: "Пълен дневник на събитията и алармите.", open_link: "Отвори →",
    c_clients: "Клиенти", c_devices: "Компютри", c_online: "Онлайн", c_enforcing: "С блокиране", c_blocked: "Блокирания (24 ч.)",
    all_clients: "Всички училища", computer: "Компютър", client: "Училище", group: "Зала", mode: "Режим", policy: "Политика",
    last_seen: "Последно", version: "Версия", enforce: "Блокиране", audit: "Наблюдение", synced: "актуална", pending: "изчаква",
    local: "локална", no_group: "без група", no_devices: "Още няма компютри. Добавете клиент и въведете ключа му в EduSafe на компютъра.",
    sync_now: "Синхронизирай сега", send_message: "Изпрати съобщение", message_prompt: "Текст на съобщението до потребителите:",
    delete: "Изтрий", save: "Запази", cancel: "Отказ", ok: "Добре", confirm_title: "Потвърждение", add: "Добави", rename: "Преименувай", note: "Бележка",
    confirm_delete: "Сигурни ли сте?", sent: "Изпратено", saved: "Запазено и изпратено към компютрите",
    recent_events: "Последни събития", commands: "Команди", time: "Време", action: "Действие", user: "Потребител",
    profile: "Профил", app: "Програма", path: "Път", allow: "Разреши", Blocked: "Блокирано", Audit: "Наблюдение",
    groups_title: "Групи и политики", new_group: "Нова група", group_name: "Име на групата (напр. Кабинет 2)",
    devices_n: "компютъра", no_policy: "без политика (компютрите ползват локалните си настройки)",
    edit_policy: "Политика", start_default: "Започни от стандартната", from_device: "Вземи от компютър",
    from_device_hint: "Копира настройките от компютър, който вече е настроен локално.",
    general: "Общи", profiles: "Профили", users: "Потребители", support: "Поддръжка",
    language: "Език на съобщенията", default_profile: "Профил за всички останали", admins_profile: "Профил за администраторите",
    protection: "Режим на защитата", enforce_long: "Блокиране – неразрешените програми се спират",
    audit_long: "Само наблюдение – нищо не се спира, само се записва",
    restricted: "Само разрешените програми", unrestricted: "Без ограничения", base_profile: "Базови (за всички)",
    block_tools: "Блокирай системните инструменти", rules: "Разрешени програми", name: "Име", type: "Вид", value: "Стойност",
    Path: "Файл", Folder: "Папка", Hash: "Отпечатък", Publisher: "Издател",
    new_profile: "Нов профил", profile_name: "Име на профила", assignments_hint: "Име на локален акаунт (напр. Uchitel). Важи на всички компютри в групата.",
    account: "Акаунт", company: "Фирма", phone: "Телефон", email: "Имейл", website: "Уебсайт",
    msg_bg: "Съобщение (BG) – празно = стандартно", msg_en: "Съобщение (EN) – празно = стандартно",
    clients_title: "Училища", new_client: "Ново училище", client_name: "Име (напр. СУ „Христо Ботев“)",
    enroll_key: "Ключ за регистрация", new_key: "Нов ключ", copy: "Копирай", copied: "Копирано",
    enroll_hint: "На всеки компютър: EduSafe Admin → Настройки → Онлайн управление: адрес на сървъра + ключа на клиента + група.",
    server_url: "Адрес на сървъра", events_title: "Събития", only_blocked: "Само блокираните",
    change_pw: "Смяна на паролата", old_pw: "Текуща парола", new_pw: "Нова парола (поне 10 символа)",
    sup_title: "Фирми за поддръжка", sup_hint: "Показват се на компютрите на учениците и учителите, когато има проблем: при блокирана програма или сайт, на заключения екран и в „Помощ“ от иконата до часовника. Първата фирма замества данните от раздел „Поддръжка“ на залите; втората е по желание. Компютрите получават промяната до няколко минути.", sup_first: "Основна фирма", sup_second: "Втора фирма (по желание)", sup_saved: "Запазено. Компютрите получават данните до няколко минути.",
    adm_title: "Администратори", adm_hint: "Всички администратори имат пълен достъп до конзолата. Всеки влиза със собствено име и парола.", adm_new: "Нов администратор", adm_username: "Потребител (латиница, цифри, . _ -)", adm_added: "Администраторът е добавен", adm_you: "(вие)", adm_confirm_del: "Да изтрия ли администратора %s? Той ще бъде изхвърлен от конзолата веднага.",
    move_group: "Премести в група", unsaved: "Има незапазени промени", group_message: "Съобщение до групата",
    no_snapshot: "Няма компютри с изпратени настройки в този клиент.", choose_device: "Изберете компютър:",
    devices_in_group: "Компютри в групата",
    act_lock: "🔒 Заключи", act_unlock: "🔓 Отключи", act_lockscreen: "Заключи сесията", act_logoff: "Отпиши потребителя",
    act_restart: "Рестартирай", act_shutdown: "Изключи", act_message: "Съобщение", act_sync: "Синхронизирай",
    live_screen: "Жив екран", live_waiting: "Изчакване на кадър от компютъра…", live_off: "Спри",
    live_hint: "Показва екрана на ученика на живо (няколко кадъра в секунда). Ученикът вижда надпис, че екранът се наблюдава.",
    live_offline: "Компютърът е офлайн – няма да дойде кадър, докато не се свърже.",
    lock_prompt: "Текст на екрана за заключване (по желание):", delay_prompt: "След колко секунди? (0–600)",
    confirm_restart: "Да се РЕСТАРТИРАТ ли избраните компютри? Незапазената работа ще бъде загубена.",
    confirm_shutdown: "Да се ИЗКЛЮЧАТ ли избраните компютри? Незапазената работа ще бъде загубена.",
    confirm_logoff: "Да се отпишат ли потребителите? Незапазената работа ще бъде загубена.",
    selected: "Избрани", control: "Управление", locked: "Заключен", user_now: "Потребител", ip: "IP адрес",
    info: "Информация", model: "Модел", cpu: "Процесор", ram: "RAM", disk: "Диск C:", free: "свободно", serial: "Сериен номер",
    mac: "MAC адрес", boot: "Стартиран", users_logged: "Влезли потребители", agent_ok: "Агент", expired: "изтекла",
    c_locked: "Заключени", nobody: "никой", whole_group: "Цялата група",
    lic_issued: "Издаден е лиценз %s. Компютрите го получават до минута.", lic_customer: "Организация (пише се в лиценза)", lic_expires: "Валиден до",
    lic_zero: "0 компютъра = без ограничение. Лицензът замества досегашния на клиента.", lic_issue: "Издай лиценза", lic_new: "Нов лиценз",
    lic_nokey: "Тайният ключ не е на сървъра – така е най-сигурно. Издавайте лиценз от Училища → „Лиценз…“: изберете файла с ключа от вашия компютър и браузърът подписва лиценза.",
    lic_paste_title: "Постави лиценз, издаден другаде", nav_licenses: "Лицензи", lic_download: "Изтегли .lic", lic_replaced: "заменен с по-нов",
    lic_sign_issue: "Подпиши и издай", lic_keyfile: "Таен ключ (appguard-license-private.xml от вашия компютър)", lic_key_local: "Ключът се използва само от браузъра на този компютър и не се изпраща към сървъра. Изберете го наново при всяко издаване.", lic_need_key: "Изберете файла с тайния ключ.", lic_bad_key: "Файлът не е валиден таен ключ на EduSafe.", lic_need_https: "Подписването работи само през защитена връзка (https).", lic_need_date: "Изберете дата или „Безсрочен“.",
    lic_server: "само за",
    lic_soon: "изтича след %d дни", lic_valid: "валиден", lic_issued_on: "Издаден", lic_state: "Състояние", lic_by: "Издал",
    lic_empty: "Още няма издадени лицензи от конзолата.", lic_howto: "Лиценз се издава от Клиенти → „Лиценз…“ при съответния клиент. Тук е регистърът на всички издадени лицензи.",
    acc_btn: "Акаунти", acc_title: "Акаунти в Windows", acc_none: "не са зададени", acc_generate: "Генерирай",
    acc_student: "Ученически акаунт", acc_teacher: "Учителски акаунт", r_student: "Ученик", r_teacher: "Учител", acc_pw: "с парола",
    acc_student_hint: "С него влизат учениците. Паролата е една за всички компютри в училището; ученикът не може да я смени.",
    acc_teacher_hint: "Получава профил „Персонал“ във всички кабинети. Учителят може да смени паролата си, но конзолата я връща на всеки 6 часа.",
    acc_intro: "EduSafe задава тези пароли на всички компютри в училището до минута. Така след излизане от акаунта (или заключване) винаги може да се влезе отново със същата парола. Администраторски акаунти не се променят.",
    acc_create: "Създай акаунтите на компютрите, ако липсват", acc_status: "Състояние по компютри", acc_applied: "приложено",
    acc_pending: "изчаква", acc_saved: "Запазено. Компютрите прилагат паролите до минута.",
    acc_empty_pw: "Акаунт без парола – всеки ще може да влезе в него с едно щракване. Да продължа ли?",
    inst_btn: "Инсталиране", inst_title: "Инсталиране на компютър", inst_enforce: "Блокиране веднага (иначе първо само наблюдение)",
    inst_hint: "На всеки компютър: копирайте папката с EduSafe (build) на компютъра, отворете PowerShell като администратор в нея и изпълнете командата. Компютърът се появява в конзолата до минута, в избрания кабинет.",
    inst_web: "От сървъра (един ред) – препоръчано",
    inst_web_hint: "На всеки компютър отворете PowerShell като администратор и изпълнете този ред – сам сваля EduSafe от конзолата и инсталира. Изисква конзолата да е с валиден TLS сертификат (не самоподписан).",
    inst_folder: "Другият начин: от папка с файловете",
    license: "Лиценз", lic_none: "няма – компютрите са в пробен период (14 дни)", lic_set: "Лиценз…", lic_remove: "Премахни лиценза",
    lic_paste: "Поставете текста на лиценза (файлът .lic, издаден с AppGuard-License.ps1):", lic_saved: "Лицензът е записан. Компютрите го получават до минута.",
    lic_invalid: "невалиден лиценз", lic_until: "до", lic_forever: "безсрочен", lic_devices: "компютъра", lic_grace: "изтекъл – гратисен период",
    lic_expired: "ИЗТЕКЪЛ", lt_Trial: "пробен: %d дни", lt_Grace: "лицензът изтича: %d дни", lt_Expired: "без лиценз – без защита",
    lt_TrialOver: "без лиценз – без защита", lt_Invalid: "невалиден лиценз – без защита", lic_limit: "Лимит компютри",
    ago_s: "преди %d сек.", ago_m: "преди %d мин.", ago_h: "преди %d ч.", ago_d: "преди %d дни", never: "никога",
    nav_teachers: "Учители", teachers_title: "Учители", new_teacher: "Нов учител",
    t_username: "Потребител за вход", t_name: "Име (по желание)", t_classroom: "Кабинет (група)", t_password: "Парола (поне 6 символа)",
    t_reset_pw: "Нова парола (празно = без промяна)", t_created: "Създаден", t_edit: "Промени", t_save: "Запази учителя",
    no_teachers: "Още няма учители. Добавете учител и го свържете с кабинет – той ще вижда само неговите компютри.",
    teacher_link: "Учителите влизат на:", t_choose_group: "Изберете кабинет", t_added: "Учителят е добавен",
    t_updated: "Запазено", t_group_req: "Изберете кабинет за учителя.", t_hint: "Учителят вижда екраните на своя кабинет и може да заключва/пише само на него.",
    rooms: "Зали (кабинети)", room: "Зала", teacher_col: "Учител", add_teacher: "Добави учител", no_rooms: "Още няма зали. Добавете зала в полето вдясно.",
    open_school: "Отвори училището", room_has_teacher: "Залата вече има учител.",
  },
  en: {
    login: "Sign in", username: "Username", password: "Password", signin: "Sign in", logout: "Sign out",
    menu: "Menu", close: "Close",
    al_title: "Sign in to the console", al_lead: "Use your administrator account.", al_show: "Show password", al_secure: "Secure connection",
    al_head: "Every school computer in one place", al_sub: "Policies, licenses and live alerts – from one browser.",
    al_f1: "Computers & rooms", al_f1t: "Who is online, what runs, which policy applies.", al_f2: "Live alerts", al_f2t: "Blocked sites and words show up at once.", al_f3: "Teachers", al_f3t: "Each teacher manages only their own classroom.",
    silent_block: "Silent blocking (no message) – Windows background apps", silent_hint: "If these programs are not allowed, they are stopped without showing a message. Windows starts them by itself at sign-in (Copilot, OneDrive, Microsoft Store); otherwise students would see a message at every sign-in.",
    auto_sync_title: "Automatic push", auto_sync: "On save, immediately tell the computers to update", auto_sync_hint: "On: every change reaches online computers within seconds. Off: they apply it at the regular check-in (every 5 minutes).",
    nav_alerts: "Alerts", web_filter: "Web filter", Keyword: "Banned word", WebBlocked: "Blocked site",
    c_alerts: "Alerts (24 h)", alerts_title: "Alerts – words and sites", all_events: "All", programs_only: "Blocked programs only",
    web_only: "Alerts only (words and sites)", keyword: "Word", typed: "Typed", site: "Site", browser: "Browser",
    keywords: "Banned words (one per line)", keywords_hint: "When a student types any of these words in a browser (search engine, address bar), the console shows an alert at once: which computer, which user, what was typed and on which site. Partial words match too. Passwords are never read.",
    wf_enable: "Enable the web filter for this profile", wf_safe: "Force SafeSearch (Google, Bing, YouTube)",
    wf_private: "Disable InPrivate / incognito / guest mode (so the filter can't be bypassed)", wf_monitor: "Alert on banned words",
    wf_allowonly: "Allow ONLY the sites in the \"Allowed\" list (e.g. during an exam)",
    wf_blocked: "Blocked sites (one per line, e.g. youtube.com or facebook.com/games)", wf_allowed: "Allowed sites (exceptions)",
    wf_presets: "Add a ready-made list:", p_social: "Social media", p_video: "Video", p_games: "Games", p_chat: "Chat", p_adult: "Adult sites",
    wf_hint: "Works in Microsoft Edge, Google Chrome and Brave. Do not allow other browsers (e.g. Firefox, Opera) in the profile rules, or the filter can be bypassed.",
    notif_on: "Desktop notifications", notif_ok: "Notifications are on", new_alert: "New alert",
    nav_devices: "Computers", nav_groups: "Groups & policies", nav_clients: "Schools", nav_events: "Events", nav_settings: "Settings", nav_help: "Help", nav_dashboard: "Dashboard", role_admin: "Administrator",
    set_lic_hint: "Licences across all schools.", set_ev_hint: "Full log of events and alerts.", open_link: "Open →",
    c_clients: "Clients", c_devices: "Computers", c_online: "Online", c_enforcing: "Enforcing", c_blocked: "Blocked (24 h)",
    all_clients: "All schools", computer: "Computer", client: "School", group: "Room", mode: "Mode", policy: "Policy",
    last_seen: "Last seen", version: "Version", enforce: "Enforce", audit: "Monitor", synced: "up to date", pending: "pending",
    local: "local", no_group: "no group", no_devices: "No computers yet. Add a client and enter its key in EduSafe on the computer.",
    sync_now: "Sync now", send_message: "Send message", message_prompt: "Message text for the users:",
    delete: "Delete", save: "Save", cancel: "Cancel", ok: "OK", confirm_title: "Please confirm", add: "Add", rename: "Rename", note: "Note",
    confirm_delete: "Are you sure?", sent: "Sent", saved: "Saved and sent to the computers",
    recent_events: "Recent events", commands: "Commands", time: "Time", action: "Action", user: "User",
    profile: "Profile", app: "Application", path: "Path", allow: "Allow", Blocked: "Blocked", Audit: "Monitored",
    groups_title: "Groups & policies", new_group: "New group", group_name: "Group name (e.g. Room 2)",
    devices_n: "computers", no_policy: "no policy (computers use their local settings)",
    edit_policy: "Policy", start_default: "Start from default", from_device: "Copy from computer",
    from_device_hint: "Copies the settings of a computer that was already configured locally.",
    general: "General", profiles: "Profiles", users: "Users", support: "Support",
    language: "Message language", default_profile: "Profile for everyone else", admins_profile: "Profile for administrators",
    protection: "Protection mode", enforce_long: "Enforce – unapproved applications are stopped",
    audit_long: "Monitor only – nothing is stopped, only logged",
    restricted: "Allowed applications only", unrestricted: "Unrestricted", base_profile: "Base (all profiles)",
    block_tools: "Block system tools", rules: "Allowed applications", name: "Name", type: "Type", value: "Value",
    Path: "File", Folder: "Folder", Hash: "Hash", Publisher: "Publisher",
    new_profile: "New profile", profile_name: "Profile name", assignments_hint: "Local account name (e.g. Uchitel). Applies on every computer in the group.",
    account: "Account", company: "Company", phone: "Phone", email: "E-mail", website: "Website",
    msg_bg: "Message (BG) – empty = default", msg_en: "Message (EN) – empty = default",
    clients_title: "Schools", new_client: "New school", client_name: "Name (e.g. Hristo Botev School)",
    enroll_key: "Enrollment key", new_key: "New key", copy: "Copy", copied: "Copied",
    enroll_hint: "On each computer: EduSafe Admin → Settings → Online management: server URL + client key + group.",
    server_url: "Server URL", events_title: "Events", only_blocked: "Blocked only",
    change_pw: "Change password", old_pw: "Current password", new_pw: "New password (at least 10 characters)",
    sup_title: "Support companies", sup_hint: "Shown on student and teacher computers when something goes wrong: a blocked program or site, the lock screen and “Help” from the tray icon. The first company replaces the details in the rooms’ “Support” tab; the second is optional. Computers receive the change within a few minutes.", sup_first: "Main company", sup_second: "Second company (optional)", sup_saved: "Saved. Computers receive the details within a few minutes.",
    adm_title: "Administrators", adm_hint: "Every administrator has full access to the console. Each signs in with their own username and password.", adm_new: "New administrator", adm_username: "Username (latin letters, digits, . _ -)", adm_added: "Administrator added", adm_you: "(you)", adm_confirm_del: "Delete administrator %s? They are signed out of the console at once.",
    move_group: "Move to group", unsaved: "There are unsaved changes", group_message: "Message to group",
    no_snapshot: "No computer of this client has sent its settings yet.", choose_device: "Choose a computer:",
    devices_in_group: "Computers in the group",
    act_lock: "🔒 Lock", act_unlock: "🔓 Unlock", act_lockscreen: "Lock session", act_logoff: "Sign out user",
    act_restart: "Restart", act_shutdown: "Shut down", act_message: "Message", act_sync: "Sync",
    live_screen: "Live screen", live_waiting: "Waiting for a frame from the computer…", live_off: "Stop",
    live_hint: "Shows the student's screen live (a few frames per second). The student sees a notice that the screen is being viewed.",
    live_offline: "The computer is offline – no frame until it connects.",
    lock_prompt: "Text on the lock screen (optional):", delay_prompt: "After how many seconds? (0–600)",
    confirm_restart: "RESTART the selected computers? Unsaved work will be lost.",
    confirm_shutdown: "SHUT DOWN the selected computers? Unsaved work will be lost.",
    confirm_logoff: "Sign out the users? Unsaved work will be lost.",
    selected: "Selected", control: "Control", locked: "Locked", user_now: "User", ip: "IP address",
    info: "Information", model: "Model", cpu: "CPU", ram: "RAM", disk: "Disk C:", free: "free", serial: "Serial number",
    mac: "MAC address", boot: "Booted", users_logged: "Signed-in users", agent_ok: "Agent", expired: "expired",
    c_locked: "Locked", nobody: "nobody", whole_group: "Whole group",
    lic_issued: "Licence %s issued. Computers receive it within a minute.", lic_customer: "Organisation (written in the licence)", lic_expires: "Valid until",
    lic_zero: "0 computers = unlimited. The licence replaces the client's current one.", lic_issue: "Issue licence", lic_new: "New licence",
    lic_nokey: "The private key is not on the server – that is the safest way. Issue licences from Schools → “Licence…”: choose the key file from your computer and the browser signs the licence.",
    lic_paste_title: "Paste a licence issued elsewhere", nav_licenses: "Licences", lic_download: "Download .lic", lic_replaced: "replaced by a newer one",
    lic_sign_issue: "Sign and issue", lic_keyfile: "Private key (appguard-license-private.xml from your computer)", lic_key_local: "The key is used only by this computer's browser and is never sent to the server. Pick it again for every licence.", lic_need_key: "Choose the private key file.", lic_bad_key: "This file is not a valid EduSafe private key.", lic_need_https: "Signing works only over a secure connection (https).", lic_need_date: "Choose a date or “Unlimited”.",
    lic_server: "only for",
    lic_soon: "expires in %d days", lic_valid: "valid", lic_issued_on: "Issued", lic_state: "Status", lic_by: "Issued by",
    lic_empty: "No licences issued from the console yet.", lic_howto: "Issue a licence from Clients → “Licence…” for that client. This is the register of all issued licences.",
    acc_btn: "Accounts", acc_title: "Windows accounts", acc_none: "not set", acc_generate: "Generate",
    acc_student: "Student account", acc_teacher: "Teacher account", r_student: "Student", r_teacher: "Teacher", acc_pw: "with password",
    acc_student_hint: "Students sign in with it. One password for every computer in the school; students cannot change it.",
    acc_teacher_hint: "Gets the Staff profile in every classroom. The teacher may change the password, but the console restores it every 6 hours.",
    acc_intro: "EduSafe sets these passwords on every computer in the school within a minute, so after signing out (or locking) you can always sign back in with the same password. Administrator accounts are never changed.",
    acc_create: "Create the accounts on computers where they are missing", acc_status: "Status per computer", acc_applied: "applied",
    acc_pending: "pending", acc_saved: "Saved. Computers apply the passwords within a minute.",
    acc_empty_pw: "An account without a password – anyone can sign in with one click. Continue?",
    inst_btn: "Install", inst_title: "Install on a computer", inst_enforce: "Enforce immediately (otherwise audit first)",
    inst_hint: "On each computer: copy the EduSafe folder (build) to it, open PowerShell as administrator there and run the command. The computer appears in the console within a minute, in the chosen classroom.",
    inst_web: "From the server (one line) – recommended",
    inst_web_hint: "On each computer open PowerShell as administrator and run this line – it downloads EduSafe from the console and installs it. Requires the console to have a valid TLS certificate (not self-signed).",
    inst_folder: "The other way: from a folder with the files",
    license: "Licence", lic_none: "none – computers run a 14-day trial", lic_set: "Licence…", lic_remove: "Remove licence",
    lic_paste: "Paste the licence text (the .lic file issued with AppGuard-License.ps1):", lic_saved: "Licence saved. Computers receive it within a minute.",
    lic_invalid: "invalid licence", lic_until: "until", lic_forever: "no expiry", lic_devices: "computers", lic_grace: "expired – grace period",
    lic_expired: "EXPIRED", lt_Trial: "trial: %d days", lt_Grace: "licence ends in %d days", lt_Expired: "no licence – unprotected",
    lt_TrialOver: "no licence – unprotected", lt_Invalid: "invalid licence – unprotected", lic_limit: "Computer limit",
    ago_s: "%d s ago", ago_m: "%d min ago", ago_h: "%d h ago", ago_d: "%d days ago", never: "never",
    nav_teachers: "Teachers", teachers_title: "Teachers", new_teacher: "New teacher",
    t_username: "Login username", t_name: "Name (optional)", t_classroom: "Classroom (group)", t_password: "Password (at least 6 characters)",
    t_reset_pw: "New password (blank = unchanged)", t_created: "Created", t_edit: "Edit", t_save: "Save teacher",
    no_teachers: "No teachers yet. Add a teacher and link a classroom - they will see only its computers.",
    teacher_link: "Teachers sign in at:", t_choose_group: "Choose a classroom", t_added: "Teacher added",
    t_updated: "Saved", t_group_req: "Choose a classroom for the teacher.", t_hint: "A teacher sees the screens of their classroom and can lock/message only it.",
    rooms: "Rooms", room: "Room", teacher_col: "Teacher", add_teacher: "Add teacher", no_rooms: "No rooms yet. Add one in the field on the right.",
    open_school: "Open school", room_has_teacher: "This room already has a teacher.",
  },
};
let lang = localStorage.getItem("ag_lang") || "bg";
let VERSION = "";
let VERSION_RAW = "";
fetch("/healthz").then((r) => r.json()).then((j) => { VERSION_RAW = j.version; VERSION = "v" + j.version; document.querySelectorAll(".ver").forEach((e) => (e.textContent = VERSION)); }).catch(() => {});
const t = (k) => (T[lang] && T[lang][k]) || k;

// ------------------------------------------------------------------ помощни
function h(tag, attrs, ...children) {
  const el = document.createElement(tag);
  for (const [k, v] of Object.entries(attrs || {})) {
    if (v === null || v === undefined || v === false) continue;
    if (k.startsWith("on")) el.addEventListener(k.slice(2), v);
    else if (k === "class") el.className = v;
    else if (k === "value") el.value = v;
    else if (k === "checked") el.checked = !!v;
    else el.setAttribute(k, v === true ? "" : v);
  }
  for (const c of children.flat()) {
    if (c === null || c === undefined || c === false) continue;
    el.append(c instanceof Node ? c : document.createTextNode(String(c)));
  }
  return el;
}
const $app = () => document.getElementById("app");

// Вградени икони (SVG, без външни зависимости)
function svgEl(cls, paths) {
  const s = h("span", { class: cls });
  s.innerHTML = '<svg viewBox="0 0 24 24" fill="none" stroke="currentColor" stroke-width="2" stroke-linecap="round" stroke-linejoin="round">' + paths + '</svg>';
  return s;
}
const NAV_ICONS = {
  dashboard: '<rect x="3" y="3" width="7" height="9" rx="1.5"/><rect x="14" y="3" width="7" height="5" rx="1.5"/><rect x="14" y="12" width="7" height="9" rx="1.5"/><rect x="3" y="16" width="7" height="5" rx="1.5"/>',
  teachers: '<circle cx="9" cy="8" r="3.5"/><path d="M2.5 20c.8-3.5 3.4-5.5 6.5-5.5s5.7 2 6.5 5.5M16 11.5a3 3 0 1 0 0-6M18 14.8c1.8.7 3 2.5 3.5 5.2"/>',
  devices:  '<rect x="3" y="4" width="18" height="12" rx="1.5"/><path d="M8 20h8M12 16v4"/>',
  groups:   '<path d="M12 3l9 5-9 5-9-5 9-5zM3 13l9 5 9-5"/>',
  clients:  '<path d="M3 21h18M5 21V7l7-4 7 4v14M9 9h.01M9 13h.01M9 17h.01M15 9h.01M15 13h.01M15 17h.01"/>',
  licenses: '<circle cx="8" cy="15" r="4"/><path d="M11 12l9-9M17 6l2 2M14 9l2 2"/>',
  alerts:   '<path d="M18 8a6 6 0 0 0-12 0c0 7-3 9-3 9h18s-3-2-3-9M13.7 21a2 2 0 0 1-3.4 0"/>',
  events:   '<path d="M8 6h13M8 12h13M8 18h13M3 6h.01M3 12h.01M3 18h.01"/>',
  help:     '<circle cx="12" cy="12" r="9"/><path d="M9.5 9a2.5 2.5 0 1 1 3.5 2.3c-.6.3-1 .9-1 1.6V14M12 17h.01"/>',
  settings: '<circle cx="12" cy="12" r="3"/><path d="M12 2v3M12 19v3M2 12h3M19 12h3M4.9 4.9l2 2M17.1 17.1l2 2M19.1 4.9l-2 2M6.9 17.1l-2 2"/>',
  teachers: '<path d="M9 11a3 3 0 1 0 0-6 3 3 0 0 0 0 6zM3 20a6 6 0 0 1 12 0M16 11a3 3 0 1 0-1-5.8M21 20a6 6 0 0 0-5-5.9"/>',
};

function toast(msg, err) {
  const el = document.getElementById("toast");
  el.textContent = msg;
  el.className = "toast" + (err ? " err" : "");
  clearTimeout(toast._t);
  toast._t = setTimeout(() => el.classList.add("hidden"), 3000);
}

// Диалози със стила на конзолата вместо системните confirm/prompt на браузъра
function modalAsk(opts) {
  return new Promise((resolve) => {
    let done = false;
    const finish = (v) => { if (done) return; done = true; document.removeEventListener("keydown", onKey); ov.remove(); resolve(v); };
    const onKey = (e) => {
      if (e.key === "Escape") finish(opts.cancelValue);
      else if (e.key === "Enter" && !opts.multiline) { const b = ov.querySelector("button.primary, button.danger"); if (b) { e.preventDefault(); b.click(); } }
    };
    const buttons = opts.buttons.map((b) => h("button", { class: b.class || "", onclick: () => finish(b.value) }, b.label));
    const ov = h("div", { class: "overlay", onclick: (e) => { if (e.target === ov) finish(opts.cancelValue); } },
      h("div", { class: "panel dialog ask" },
        opts.title ? h("h3", { style: "margin:0 0 10px" }, opts.title) : null,
        opts.body,
        h("div", { class: "row ask-actions" }, h("div", { class: "spacer" }), ...buttons)));
    document.body.append(ov);
    document.addEventListener("keydown", onKey);
    if (opts.focus) setTimeout(() => { opts.focus.focus(); if (opts.focus.select) opts.focus.select(); }, 30);
  });
}
function confirmDlg(msg, o) {
  o = o || {};
  return modalAsk({
    title: o.title || t("confirm_title"),
    body: h("p", { style: "margin:0;white-space:pre-wrap;line-height:1.5" }, msg),
    cancelValue: false,
    buttons: [{ label: o.cancel || t("cancel"), value: false }, { label: o.ok || t("ok"), class: o.danger ? "danger" : "primary", value: true }],
  });
}
function promptDlg(msg, def, o) {
  o = o || {};
  const inp = o.multiline ? h("textarea", { rows: 3, style: "width:100%;box-sizing:border-box" }) : h("input", { type: "text", style: "width:100%;box-sizing:border-box" });
  inp.value = def == null ? "" : def;
  return modalAsk({
    title: o.title || "",
    multiline: o.multiline,
    body: h("div", {}, msg ? h("p", { style: "margin:0 0 8px;white-space:pre-wrap;line-height:1.5" }, msg) : null, inp),
    cancelValue: null,
    focus: inp,
    buttons: [{ label: o.cancel || t("cancel"), value: null }, { label: o.ok || t("ok"), class: "primary", value: "\u0000ok" }],
  }).then((v) => (v === "\u0000ok" ? inp.value : null));
}

async function api(method, url, body) {
  const res = await fetch(url, {
    method,
    headers: Object.assign({ "Content-Type": "application/json" },
      localStorage.getItem("ag_token") ? { Authorization: "Bearer " + localStorage.getItem("ag_token") } : {}),
    body: body !== undefined ? JSON.stringify(body) : undefined,
  });
  if (res.status === 401 && !url.endsWith("/login")) { localStorage.removeItem("ag_token"); route(); throw new Error("401"); }
  const data = res.headers.get("content-type")?.includes("json") ? await res.json() : null;
  if (!res.ok) {
    let m = (data && data.detail) || res.statusText;
    if (m === "this room already has a teacher") m = t("room_has_teacher");
    toast(m, true); throw new Error(m);
  }
  return data;
}

function ago(iso) {
  if (!iso) return t("never");
  const s = Math.max(0, (Date.now() - new Date(iso).getTime()) / 1000);
  if (s < 60) return t("ago_s").replace("%d", Math.round(s));
  if (s < 3600) return t("ago_m").replace("%d", Math.round(s / 60));
  if (s < 86400) return t("ago_h").replace("%d", Math.round(s / 3600));
  return t("ago_d").replace("%d", Math.round(s / 86400));
}
const fmtTime = (iso) => iso ? new Date(iso).toLocaleString(lang === "bg" ? "bg-BG" : "en-GB") : "";

// Състояние на лиценза на компютъра - показва се само ако не е наред
function licTag(d) {
  const s = d.license_status;
  if (!s || s === "Licensed") return null;
  const bad = s === "Expired" || s === "TrialOver" || s === "Invalid";
  return h("span", { class: "tag " + (bad ? "bad" : "warn") }, t("lt_" + s).replace("%d", d.license_days ?? "?"));
}
function licText(l) {
  if (!l) return h("span", { class: "muted" }, t("lic_none"));
  if (!l.valid) return h("span", { class: "tag bad" }, t("lic_invalid"));
  const exp = l.Expires ? t("lic_until") + " " + l.Expires : t("lic_forever");
  const st = l.status === "Expired" ? h("span", { class: "tag bad" }, t("lic_expired")) : l.status === "Grace" ? h("span", { class: "tag warn" }, t("lic_grace")) : null;
  return h("span", {}, h("b", {}, l.Id), " · " + exp + " · " + (l.MaxDevices ? l.MaxDevices + " " + t("lic_devices") : "∞") + " ", st,
    h("div", { class: "muted small" }, l.Customer + (l.Server ? " · " + t("lic_server") + " " + l.Server : "")));
}
// Подписване на лиценз в браузъра с тайния ключ от компютъра на администратора.
// Ключът се чете само тук (в паметта на страницата) и никога не се изпраща към сървъра.
const b64url = (bytes) => btoa(String.fromCharCode(...new Uint8Array(bytes))).replace(/\+/g, "-").replace(/\//g, "_").replace(/=+$/, "");
async function importLicenseKey(file) {
  const xml = new DOMParser().parseFromString(await file.text(), "application/xml");
  const g = (tag) => { const el = xml.getElementsByTagName(tag)[0]; if (!el) throw new Error("key"); return el.textContent.trim().replace(/\+/g, "-").replace(/\//g, "_").replace(/=+$/, ""); };
  const jwk = { kty: "RSA", n: g("Modulus"), e: g("Exponent"), d: g("D"), p: g("P"), q: g("Q"), dp: g("DP"), dq: g("DQ"), qi: g("InverseQ"), alg: "RS256", ext: false };
  return crypto.subtle.importKey("jwk", jwk, { name: "RSASSA-PKCS1-v1_5", hash: "SHA-256" }, false, ["sign"]);
}
async function signLicense(key, payload) {
  const body = "AGL1." + b64url(new TextEncoder().encode(JSON.stringify(payload)));
  const sig = await crypto.subtle.sign("RSASSA-PKCS1-v1_5", key, new TextEncoder().encode(body));
  return body + "." + b64url(sig);
}

async function licenseDialog(c) {
  const meta = await api("GET", "/api/admin/licenses");
  const close = () => ov.remove();
  const done = (msg) => { close(); toast(msg); route(); };
  // Издаване (само ако тайният ключ е на сървъра)
  const nextYear = new Date(Date.now() + 365 * 864e5).toISOString().slice(0, 10);
  const cust = h("input", { type: "text", value: c.license && c.license.valid ? c.license.Customer : c.name, style: "width:100%" });
  const maxd = h("input", { type: "number", min: 0, value: c.license && c.license.valid ? c.license.MaxDevices : Math.max(10, c.device_count), style: "width:110px" });
  const noexp = h("input", { type: "checkbox" });
  const exp = h("input", { type: "date", value: nextYear });
  noexp.onchange = () => (exp.disabled = noexp.checked);
  const issue = async () => {
    try {
      const r = await api("POST", `/api/admin/clients/${c.id}/license/issue`,
        { Customer: cust.value.trim(), MaxDevices: Number(maxd.value || 0), Expires: noexp.checked ? "" : exp.value });
      done(t("lic_issued").replace("%s", r.license.Id));
    } catch (e) { /* грешката вече е показана */ }
  };
  const issueBox = meta.can_issue
    ? h("div", {},
        h("label", { class: "f" }, h("span", {}, t("lic_customer")), cust),
        h("div", { class: "row" },
          h("label", { class: "f" }, h("span", {}, t("lic_limit")), maxd),
          h("label", { class: "f" }, h("span", {}, t("lic_expires")), exp),
          h("label", { class: "f", style: "align-self:end" }, h("span", {}, noexp, " " + t("lic_forever")))),
        h("p", { class: "muted small" }, t("lic_zero")),
        h("button", { class: "primary", onclick: issue }, t("lic_issue")))
    : (() => {
        const keyIn = h("input", { type: "file", accept: ".xml" });
        const btn = h("button", { class: "primary" }, t("lic_sign_issue"));
        btn.onclick = async () => {
          if (!window.crypto || !crypto.subtle) { toast(t("lic_need_https"), true); return; }
          if (!keyIn.files[0]) { toast(t("lic_need_key"), true); return; }
          if (!noexp.checked && !exp.value) { toast(t("lic_need_date"), true); return; }
          btn.disabled = true;
          try {
            let key;
            try { key = await importLicenseKey(keyIn.files[0]); } catch (e) { toast(t("lic_bad_key"), true); return; }
            const payload = { Id: meta.next_id, Customer: cust.value.trim() || c.name, MaxDevices: Math.max(0, parseInt(maxd.value || "0", 10) || 0),
              Issued: new Date().toLocaleDateString("sv-SE"), Expires: noexp.checked ? "" : exp.value, Server: location.hostname.toLowerCase() };
            const text = await signLicense(key, payload);
            keyIn.value = "";
            try {
              const r = await api("POST", `/api/admin/clients/${c.id}/license/signed`, { License: text });
              done(t("lic_issued").replace("%s", r.license.Id));
            } catch (e) { /* грешката вече е показана (напр. ключът не е на тази конзола) */ }
          } finally { btn.disabled = false; }
        };
        return h("div", {},
          h("label", { class: "f" }, h("span", {}, t("lic_customer")), cust),
          h("div", { class: "row" },
            h("label", { class: "f" }, h("span", {}, t("lic_limit")), maxd),
            h("label", { class: "f" }, h("span", {}, t("lic_expires")), exp),
            h("label", { class: "f", style: "align-self:end" }, h("span", {}, noexp, " " + t("lic_forever")))),
          h("p", { class: "muted small" }, t("lic_zero")),
          h("label", { class: "f" }, h("span", {}, t("lic_keyfile")), keyIn),
          h("p", { class: "muted small" }, t("lic_key_local")),
          btn);
      })();
  // Поставяне на лиценз, издаден другаде
  const ta = h("textarea", { rows: 4, style: "width:100%;font-family:Consolas,monospace;font-size:12px" });
  const paste = async (text) => {
    try { await api("PUT", `/api/admin/clients/${c.id}/license`, { License: text }); done(t("lic_saved")); }
    catch (e) { /* грешката вече е показана */ }
  };
  const ov = h("div", { class: "overlay", onclick: (e) => { if (e.target === ov) close(); } },
    h("div", { class: "panel dialog" },
      h("div", { class: "row" }, h("h3", { style: "margin:0" }, t("license") + " – " + c.name), h("div", { class: "spacer" }), h("button", { onclick: close }, "✕")),
      h("div", { style: "margin:8px 0 14px" }, t("license") + ": ", licText(c.license)),
      h("h4", {}, t("lic_new")), issueBox,
      h("details", { style: "margin-top:16px" }, h("summary", {}, t("lic_paste_title")),
        h("p", { class: "muted small" }, t("lic_paste")), ta,
        h("div", { class: "row", style: "margin-top:8px" },
          h("button", { onclick: () => paste(ta.value) }, t("save")),
          c.license ? h("button", { class: "danger", onclick: async () => { if (await confirmDlg(t("confirm_delete"), { danger: true, ok: t("lic_remove") })) paste(""); } }, t("lic_remove")) : null))));
  document.body.append(ov);
}

// Акаунтите в Windows на училището: ученик и учител с пароли, които EduSafe задава на всички компютри
async function accountsDialog(c) {
  const a = await api("GET", `/api/admin/clients/${c.id}/accounts`);
  const get = (role, def) => a.Items.find((i) => i.Role === role) || { Name: def, Password: "" };
  const st = get("student", "Uchenik"), te = get("teacher", "Uchitel");
  const gen = () => { const w = "abcdefghjkmnpqrstuvwxyz", d = "23456789"; let s = ""; const r = new Uint32Array(8); crypto.getRandomValues(r);
    for (let i = 0; i < 6; i++) s += w[r[i] % w.length]; return s[0].toUpperCase() + s.slice(1) + d[r[6] % d.length] + d[r[7] % d.length]; };
  const row = (label, acc, hint) => {
    const on = h("input", { type: "checkbox", checked: !!a.Items.find((i) => i.Name === acc.Name) || a.Items.length === 0 });
    const name = h("input", { type: "text", value: acc.Name, style: "width:160px" });
    const pw = h("input", { type: "password", value: acc.Password, style: "width:180px", autocomplete: "new-password" });
    const eye = h("button", { class: "small", onclick: () => (pw.type = pw.type === "password" ? "text" : "password") }, "👁");
    const g = h("button", { class: "small", onclick: () => { pw.value = gen(); pw.type = "text"; } }, t("acc_generate"));
    return { on, name, pw, el: h("div", { class: "panel", style: "margin:8px 0;padding:10px" },
      h("label", { class: "f" }, h("span", {}, on, " " + label)),
      h("div", { class: "row" }, h("label", { class: "f" }, h("span", {}, t("account")), name),
        h("label", { class: "f" }, h("span", {}, t("password")), h("div", { class: "row" }, pw, eye, g))),
      h("p", { class: "muted small", style: "margin:4px 0 0" }, hint)) };
  };
  const rs = row(t("acc_student"), st, t("acc_student_hint")), rt = row(t("acc_teacher"), te, t("acc_teacher_hint"));
  const create = h("input", { type: "checkbox", checked: a.Create !== false });
  const devs = a.devices.length ? h("table", { style: "margin-top:6px" }, h("tbody", {}, a.devices.map((d) => h("tr", {},
    h("td", {}, d.computer), h("td", {}, d.error ? h("span", { class: "tag bad" }, d.error) : d.applied ? h("span", { class: "tag ok" }, t("acc_applied")) : h("span", { class: "tag warn" }, t("acc_pending"))))))) : null;
  const close = () => ov.remove();
  const save = async () => {
    const items = [];
    if (rs.on.checked) items.push({ Role: "student", Name: rs.name.value.trim(), Password: rs.pw.value });
    if (rt.on.checked) items.push({ Role: "teacher", Name: rt.name.value.trim(), Password: rt.pw.value });
    if (items.some((i) => !i.Password) && !(await confirmDlg(t("acc_empty_pw")))) return;
    try { await api("PUT", `/api/admin/clients/${c.id}/accounts`, { Create: create.checked, Items: items }); close(); toast(t("acc_saved")); route(); }
    catch (e) { /* грешката вече е показана */ }
  };
  const ov = h("div", { class: "overlay", onclick: (e) => { if (e.target === ov) close(); } },
    h("div", { class: "panel dialog" },
      h("div", { class: "row" }, h("h3", { style: "margin:0" }, t("acc_title") + " – " + c.name), h("div", { class: "spacer" }), h("button", { onclick: close }, "✕")),
      h("p", { class: "muted small" }, t("acc_intro")),
      rs.el, rt.el,
      h("label", { class: "f" }, h("span", {}, create, " " + t("acc_create"))),
      devs ? h("details", {}, h("summary", {}, t("acc_status")), devs) : null,
      h("div", { class: "row", style: "margin-top:10px" }, h("button", { class: "primary", onclick: save }, t("save")), h("div", { class: "spacer" }), h("button", { onclick: close }, t("cancel")))));
  document.body.append(ov);
}

function installDialog(c) {
  const grp = h("input", { type: "text", value: "Кабинет 1", style: "width:220px" });
  const enforce = h("input", { type: "checkbox" });
  const web = h("textarea", { rows: 3, readonly: true, style: "width:100%;font-family:Consolas,monospace;font-size:12px" });
  const out = h("textarea", { rows: 2, readonly: true, style: "width:100%;font-family:Consolas,monospace;font-size:12px" });
  const esc = (s) => s.replace(/'/g, "''");
  const upd = () => {
    const sfx = enforce.checked ? " -Enforce" : "";
    web.value = `powershell -ExecutionPolicy Bypass -Command "& ([scriptblock]::Create((irm ${location.origin}/enroll.ps1))) -ServerUrl ${location.origin} -Key ${c.enrollment_key} -Group '${esc(grp.value)}'${sfx}"`;
    out.value = `powershell -ExecutionPolicy Bypass -File .\\install.ps1 -ServerUrl ${location.origin} -EnrollmentKey ${c.enrollment_key} -Group "${grp.value.replace(/"/g, "")}"` + sfx;
  };
  grp.oninput = upd; enforce.onchange = upd; upd();
  const copyBtn = (ta) => h("button", { class: "small", onclick: () => { navigator.clipboard.writeText(ta.value); toast(t("copied")); } }, t("copy"));
  const ov = h("div", { class: "overlay", onclick: (e) => { if (e.target === ov) ov.remove(); } },
    h("div", { class: "panel dialog" },
      h("div", { class: "row" }, h("h3", { style: "margin:0" }, t("inst_title") + " – " + c.name), h("div", { class: "spacer" }), h("button", { onclick: () => ov.remove() }, "✕")),
      h("div", { class: "row" }, h("label", { class: "f" }, h("span", {}, t("group")), grp),
        h("label", { class: "f", style: "align-self:end" }, h("span", {}, enforce, " " + t("inst_enforce")))),
      h("h4", { style: "margin:16px 0 4px" }, t("inst_web")),
      h("p", { class: "muted small", style: "margin-top:0" }, t("inst_web_hint")),
      web,
      h("div", { class: "row", style: "margin-top:6px" }, copyBtn(web)),
      h("details", { style: "margin-top:16px" },
        h("summary", { style: "cursor:pointer" }, t("inst_folder")),
        h("p", { class: "muted small" }, t("inst_hint")),
        out,
        h("div", { class: "row", style: "margin-top:6px" }, copyBtn(out)))));
  document.body.append(ov);
}

async function liveScreenDialog(id, name, online) {
  try { await api("POST", `/api/admin/devices/${id}/screen/start`); } catch (e) { return; }
  const img = h("img", { style: "max-width:100%;max-height:68vh;border-radius:8px;display:none;background:#0b1220" });
  const status = h("div", { class: "muted small" }, online ? t("live_waiting") : t("live_offline"));
  let timer = null, curUrl = null, stopped = false;
  const close = async () => {
    if (stopped) return; stopped = true;
    clearInterval(timer);
    if (curUrl) URL.revokeObjectURL(curUrl);
    ov.remove();
    try { await api("POST", `/api/admin/devices/${id}/screen/stop`); } catch (e) { /* няма значение */ }
  };
  const tick = async () => {
    try {
      const res = await fetch(`/api/admin/devices/${id}/screen`, { headers: { Authorization: "Bearer " + localStorage.getItem("ag_token") } });
      if (res.status === 200) {
        const url = URL.createObjectURL(await res.blob());
        img.src = url; img.style.display = "block"; status.style.display = "none";
        if (curUrl) URL.revokeObjectURL(curUrl);
        curUrl = url;
      }
    } catch (e) { /* пропускаме един кадър */ }
  };
  timer = setInterval(tick, 350);
  const ov = h("div", { class: "overlay", onclick: (e) => { if (e.target === ov) close(); } },
    h("div", { class: "panel dialog", style: "width:min(960px,100%)" },
      h("div", { class: "row" }, h("h3", { style: "margin:0" }, t("live_screen") + " – " + name), h("div", { class: "spacer" }), h("button", { onclick: close }, "✕")),
      h("p", { class: "muted small" }, t("live_hint")),
      status, img,
      h("div", { class: "row", style: "margin-top:10px" }, h("div", { class: "spacer" }), h("button", { class: "primary", onclick: close }, t("live_off")))));
  document.body.append(ov);
}

async function downloadLicense(id) {
  const res = await fetch("/api/admin/licenses/" + encodeURIComponent(id) + "/file", { headers: { Authorization: "Bearer " + localStorage.getItem("ag_token") } });
  if (!res.ok) return toast(res.statusText, true);
  const a = h("a", { href: URL.createObjectURL(await res.blob()), download: id + ".lic" });
  document.body.append(a); a.click(); a.remove();
}

async function viewLicenses() {
  const r = await api("GET", "/api/admin/licenses");
  const st = (x) => x.status === "Expired" ? h("span", { class: "tag bad" }, t("lic_expired"))
    : x.status === "Grace" ? h("span", { class: "tag warn" }, t("lic_grace"))
    : x.days_left >= 0 && x.days_left <= 30 ? h("span", { class: "tag warn" }, t("lic_soon").replace("%d", x.days_left))
    : h("span", { class: "tag ok" }, t("lic_valid"));
  const rows = r.items.map((x) => h("tr", {},
    h("td", {}, h("b", {}, x.id), x.active ? null : h("div", { class: "muted small" }, t("lic_replaced"))),
    h("td", {}, x.client_id ? h("a", { href: "#/devices?client=" + x.client_id }, x.client_name || "—") : "—", h("div", { class: "muted small" }, x.customer)),
    h("td", {}, x.device_count + " / " + (x.max_devices || "∞")),
    h("td", {}, x.issued), h("td", {}, x.expires || t("lic_forever")),
    h("td", {}, x.active ? st(x) : h("span", { class: "tag" }, "—")),
    h("td", {}, x.issued_by || ""),
    h("td", {}, h("button", { class: "small", onclick: () => downloadLicense(x.id) }, t("lic_download")))));
  layout("licenses", [h("h1", {}, t("nav_licenses")),
    r.can_issue ? h("div", { class: "notice" }, t("lic_howto")) : h("div", { class: "notice" }, t("lic_nokey")),
    r.items.length ? h("div", { class: "table-wrap" }, h("table", {},
      h("thead", {}, h("tr", {}, [t("license"), t("client"), t("c_devices"), t("lic_issued_on"), t("lic_expires"), t("lic_state"), t("lic_by"), ""].map((x) => h("th", {}, x)))),
      h("tbody", {}, rows))) : h("div", { class: "panel empty" }, t("lic_empty"))]);
}

function modeTag(d) {
  if (d.license_status && ["Expired", "TrialOver", "Invalid"].includes(d.license_status)) return h("span", { class: "tag bad" }, t("lt_" + d.license_status));
  if (d.enforce === null || d.enforce === undefined) return h("span", { class: "tag" }, "—");
  return d.enforce ? h("span", { class: "tag ok" }, t("enforce")) : h("span", { class: "tag warn" }, t("audit"));
}
function policyTag(d) {
  if (!d.group_revision) return h("span", { class: "tag" }, t("local"));
  return d.server_revision === d.group_revision ? h("span", { class: "tag ok" }, t("synced")) : h("span", { class: "tag warn" }, t("pending"));
}

// ------------------------------------------------------------------ отдалечени действия
const ACTIONS = ["lock", "unlock", "message", "lockscreen", "logoff", "restart", "shutdown", "sync"];

// send(kind, payload) изпраща командата; връща true при успех
async function runAction(kind, send) {
  let payload;
  if (kind === "message") { payload = await promptDlg(t("message_prompt")); if (!payload) return; }
  else if (kind === "lock") { payload = await promptDlg(t("lock_prompt"), ""); if (payload === null) return; }
  else if (kind === "logoff") { if (!(await confirmDlg(t("confirm_logoff"), { danger: true }))) return; }
  else if (kind === "restart" || kind === "shutdown") {
    if (!(await confirmDlg(t(kind === "restart" ? "confirm_restart" : "confirm_shutdown"), { danger: true }))) return;
    payload = await promptDlg(t("delay_prompt"), "60"); if (payload === null) return;
  }
  const r = await send(kind, payload);
  toast(t("sent") + (r && r.sent !== undefined ? ": " + r.sent : ""));
}

function actionBar(send) {
  return h("div", { class: "row actions" }, ACTIONS.map((k) =>
    h("button", { class: (k === "restart" || k === "shutdown" || k === "logoff") ? "danger" : (k === "lock" ? "primary" : ""),
      onclick: () => runAction(k, send) }, t("act_" + k))));
}

function lockTag(d) { return d.locked ? h("span", { class: "tag bad" }, "🔒 " + t("locked")) : null; }

// ------------------------------------------------------------------ рамка
function layout(active, content) {
  const nav = [["dashboard", "nav_dashboard"], ["clients", "nav_clients"], ["devices", "nav_devices"], ["alerts", "nav_alerts"],
    ["teachers", "nav_teachers"], ["licenses", "nav_licenses"], ["settings", "nav_settings"], ["help", "nav_help"]];
  const links = () => nav.map(([id, k]) => h("a", { href: "#/" + id, class: active === id ? "active" : "", "aria-current": active === id ? "page" : null, onclick: closeMenu },
    svgEl("nav-ic", NAV_ICONS[id] || ""), h("span", {}, t(k)),
    id === "alerts" ? h("span", { class: "badge alert-badge" + (alerts.unseen ? "" : " hidden") }, String(alerts.unseen)) : null));
  const toggleLang = () => { lang = lang === "bg" ? "en" : "bg"; localStorage.setItem("ag_lang", lang); closeMenu(); route(); };
  const logout = async () => { closeMenu(); try { await api("POST", "/api/admin/logout"); } catch (e) {} localStorage.removeItem("ag_token"); route(); };
  const brand = () => h("a", { class: "brand", href: "#/dashboard" }, h("img", { class: "brand-mark", src: "/static/logo-mark.png", alt: "" }), h("span", { class: "brand-word" }, "Edu", h("b", {}, "Safe")));
  const user = localStorage.getItem("ag_user") || "admin";
  const burger = h("button", { class: "burger", type: "button", "aria-label": t("menu"), "aria-expanded": "false",
    onclick: () => (document.body.classList.contains("menu-open") ? closeMenu() : openMenu()) }, h("span", {}), h("span", {}), h("span", {}));
  const side = h("aside", { class: "side", "aria-label": t("menu") },
    h("div", { class: "side-head" }, brand(), h("button", { class: "side-x", type: "button", "aria-label": t("close"), onclick: closeMenu }, "✕")),
    h("nav", { class: "side-nav" }, links()),
    h("div", { class: "side-foot" },
      h("div", { class: "side-user" }, h("span", { class: "avatar" }, user.slice(0, 1).toUpperCase()),
        h("span", { class: "side-user-txt" }, h("b", {}, user), h("span", {}, t("role_admin")))),
      h("div", { class: "side-btns" },
        h("button", { type: "button", class: "small", onclick: toggleLang }, lang === "bg" ? "English" : "Български"),
        h("button", { type: "button", class: "small", onclick: logout }, t("logout"))),
      h("small", { class: "ver" }, VERSION)));
  document.body.classList.remove("menu-open");
  $app().replaceChildren(
    h("div", { class: "shell" },
      side,
      h("div", { class: "shell-main" },
        h("div", { class: "mob-top" }, brand(), burger),
        h("main", {}, content))),
    h("div", { class: "scrim", onclick: closeMenu }));
}

function openMenu() {
  document.body.classList.add("menu-open");
  document.querySelector(".burger")?.setAttribute("aria-expanded", "true");
  document.querySelector(".side-nav a.active, .side-nav a")?.focus();
}
function closeMenu() {
  document.body.classList.remove("menu-open");
  document.querySelector(".burger")?.setAttribute("aria-expanded", "false");
}
document.addEventListener("keydown", (e) => { if (e.key === "Escape" && document.body.classList.contains("menu-open")) closeMenu(); });

// ------------------------------------------------------------------ вход
function viewLogin() {
  const u = h("input", { type: "text", autocomplete: "username", autocapitalize: "none", spellcheck: "false" });
  const p = h("input", { type: "password", autocomplete: "current-password" });
  const eye = h("button", { type: "button", class: "al-eye", "aria-label": t("al_show"),
    onclick: () => { p.type = p.type === "password" ? "text" : "password"; eye.classList.toggle("on", p.type === "text"); p.focus(); } });
  eye.innerHTML = '<svg viewBox="0 0 24 24" width="18" height="18" fill="none" stroke="currentColor" stroke-width="1.8" stroke-linecap="round" stroke-linejoin="round"><path d="M2 12s3.6-7 10-7 10 7 10 7-3.6 7-10 7S2 12 2 12z"/><circle cx="12" cy="12" r="3"/></svg>';
  const btn = h("button", { class: "primary al-btn", type: "submit" }, t("signin"));
  const submit = async (e) => {
    e.preventDefault();
    btn.disabled = true; btn.classList.add("busy");
    try {
      const r = await api("POST", "/api/admin/login", { username: u.value.trim(), password: p.value });
      localStorage.setItem("ag_token", r.token);
      localStorage.setItem("ag_user", u.value.trim());
      location.hash = "#/dashboard"; route(); alerts.last = 0; pollAlerts();
    } catch (err) { p.select(); }
    finally { btn.disabled = false; btn.classList.remove("busy"); }
  };
  const feat = (icon, title, text) => h("li", {}, h("span", { class: "al-ic" }, icon), h("div", {}, h("b", {}, title), h("span", {}, text)));
  $app().replaceChildren(h("div", { class: "al-wrap" },
    h("div", { class: "al-glow g1" }), h("div", { class: "al-glow g2" }),
    h("div", { class: "al-shell" },
      h("section", { class: "al-hero" },
        h("div", { class: "al-brand" }, h("img", { class: "brand-mark", src: "/static/logo-mark.png", alt: "" }), h("span", { class: "brand-word" }, "Edu", h("b", {}, "Safe")), h("span", { class: "al-pill" }, "Console")),
        h("h2", {}, t("al_head")),
        h("p", {}, t("al_sub")),
        h("ul", { class: "al-feats" },
          feat("◎", t("al_f1"), t("al_f1t")),
          feat("⌁", t("al_f2"), t("al_f2t")),
          feat("✦", t("al_f3"), t("al_f3t")))),
      h("form", { class: "al-card", onsubmit: submit },
        h("h1", {}, t("al_title")),
        h("p", { class: "al-lead" }, t("al_lead")),
        h("label", { class: "f" }, h("span", {}, t("username")), u),
        h("label", { class: "f" }, h("span", {}, t("password")), h("div", { class: "al-pw" }, p, eye)),
        btn,
        h("div", { class: "al-foot" }, h("span", { class: "al-lock" }, "🔒 " + t("al_secure")), h("span", { class: "ver" }, VERSION))))));
  u.focus();
}

// ------------------------------------------------------------------ компютри
async function viewDevices(params) {
  const [ov, clients] = await Promise.all([api("GET", "/api/admin/overview"), api("GET", "/api/admin/clients")]);
  const cid = params.get("client") || "";
  const devices = await api("GET", "/api/admin/devices" + (cid ? "?client_id=" + cid : ""));
  const sel = h("select", { onchange: (e) => { location.hash = "#/devices" + (e.target.value ? "?client=" + e.target.value : ""); } },
    h("option", { value: "" }, t("all_clients")), clients.map((c) => h("option", { value: c.id, selected: String(c.id) === cid }, c.name)));
  const cardMeta = {
    clients:    ["i-blue",  '<path d="M3 21h18M5 21V7l7-4 7 4v14M9 9h.01M9 13h.01M9 17h.01M15 9h.01M15 13h.01M15 17h.01"/>'],
    devices:    ["i-blue",  '<rect x="3" y="4" width="18" height="12" rx="1.5"/><path d="M8 20h8M12 16v4"/>'],
    online:     ["i-green", '<path d="M5 12.5a10 10 0 0 1 14 0M8.5 16a5 5 0 0 1 7 0M12 19.5h.01"/>'],
    enforcing:  ["i-green", '<path d="M12 3l7 3v5c0 4.5-3 7.5-7 9-4-1.5-7-4.5-7-9V6z"/><path d="M9 12l2 2 4-4"/>'],
    locked:     ["",        '<rect x="5" y="11" width="14" height="10" rx="2"/><path d="M8 11V7a4 4 0 0 1 8 0v4"/>'],
    blocked24h: ["i-amber", '<circle cx="12" cy="12" r="9"/><path d="M5.6 5.6l12.8 12.8"/>'],
    alerts24h:  ["i-amber", '<path d="M18 8a6 6 0 0 0-12 0c0 7-3 9-3 9h18s-3-2-3-9M13.7 21a2 2 0 0 1-3.4 0"/>'],
  };
  const cardIcon = (paths) => { const s = h("span", { class: "ic" });
    s.innerHTML = '<svg viewBox="0 0 24 24" fill="none" stroke="currentColor" stroke-width="2" stroke-linecap="round" stroke-linejoin="round">' + paths + '</svg>'; return s; };
  const cards = h("div", { class: "cards" },
    [["clients", "c_clients"], ["devices", "c_devices"], ["online", "c_online"], ["enforcing", "c_enforcing"], ["locked", "c_locked"], ["blocked24h", "c_blocked"], ["alerts24h", "c_alerts"]]
      .map(([k, l]) => h("div", { class: "card " + cardMeta[k][0] }, cardIcon(cardMeta[k][1]), h("div", { class: "v" }, ov[k]), h("div", { class: "l" }, t(l)))));
  const selectedIds = () => [...document.querySelectorAll("input.sel:checked")].map((c) => c.value);
  const selInfo = h("span", { class: "muted" });
  const bar = h("div", { class: "panel selbar hidden" }, h("div", { class: "row" }, h("b", {}, t("selected") + ": "), selInfo),
    actionBar((kind, payload) => api("POST", "/api/admin/commands", { device_ids: selectedIds(), kind, payload })));
  const updateBar = () => { const n = selectedIds().length; selInfo.textContent = n; bar.classList.toggle("hidden", n === 0); };
  const all = h("input", { type: "checkbox", onclick: (e) => e.stopPropagation(),
    onchange: (e) => { document.querySelectorAll("input.sel").forEach((c) => (c.checked = e.target.checked)); updateBar(); } });
  const table = devices.length ? h("div", { class: "table-wrap" }, h("table", {},
    h("thead", {}, h("tr", {}, h("th", { style: "width:28px" }, all), [t("computer"), t("user_now"), t("client"), t("group"), t("mode"), t("policy"), t("last_seen")].map((x) => h("th", {}, x)))),
    h("tbody", {}, devices.map((d) => h("tr", { class: "click", onclick: () => (location.hash = "#/device/" + d.id) },
      h("td", { onclick: (e) => e.stopPropagation() }, h("input", { type: "checkbox", class: "sel", value: d.id, onchange: updateBar })),
      h("td", {}, h("span", { class: "dot" + (d.online ? " on" : "") }), d.computer || d.id, " ", lockTag(d), " ", licTag(d),
        h("div", { class: "muted small" }, [d.info.LocalIp, d.note].filter(Boolean).join(" · "))),
      h("td", {}, d.online ? (d.info.ActiveUser || h("span", { class: "muted" }, t("nobody"))) : h("span", { class: "muted" }, "—")),
      h("td", {}, d.client_name), h("td", {}, d.group_name || h("span", { class: "muted" }, t("no_group"))),
      h("td", {}, modeTag(d)), h("td", {}, policyTag(d)), h("td", { title: fmtTime(d.last_seen) }, ago(d.last_seen))))))) : h("div", { class: "panel empty" }, t("no_devices"));
  layout("devices", [h("div", { class: "row" }, h("h1", {}, t("nav_devices")), h("div", { class: "spacer" }), sel), cards, bar, table]);
}

async function viewDevice(id) {
  const d = await api("GET", "/api/admin/devices/" + encodeURIComponent(id));
  const [groups, events] = await Promise.all([api("GET", "/api/admin/groups?client_id=" + d.client_id), api("GET", "/api/admin/events?limit=100&device_id=" + encodeURIComponent(id))]);
  const gsel = h("select", { onchange: async (e) => { await api("PUT", "/api/admin/devices/" + id, { group_id: e.target.value ? +e.target.value : null }); toast(t("saved")); route(); } },
    h("option", { value: "" }, "—"), groups.map((g) => h("option", { value: g.id, selected: g.id === d.group_id }, g.name)));
  const note = h("input", { type: "text", value: d.note || "", style: "width:320px" });
  const info = h("div", { class: "panel" },
    h("div", { class: "grid3" },
      h("div", {}, h("div", { class: "muted small" }, t("client")), d.client_name),
      h("div", {}, h("div", { class: "muted small" }, t("mode")), modeTag(d)),
      h("div", {}, h("div", { class: "muted small" }, t("policy")), policyTag(d), " ", h("span", { class: "muted small" }, "rev. " + (d.server_revision || 0))),
      h("div", {}, h("div", { class: "muted small" }, t("last_seen")), h("span", { class: "dot" + (d.online ? " on" : "") }), ago(d.last_seen), h("span", { class: "muted small" }, " · " + (d.last_ip || ""))),
      h("div", {}, h("div", { class: "muted small" }, "Windows"), d.os_version || "—"),
      h("div", {}, h("div", { class: "muted small" }, "ID"), h("span", { class: "small" }, d.id))),
    h("div", { class: "row", style: "margin-top:14px" },
      h("span", {}, t("move_group") + ":"), gsel,
      h("span", { style: "margin-left:16px" }, t("note") + ":"), note,
      h("button", { onclick: async () => { await api("PUT", "/api/admin/devices/" + id, { note: note.value }); toast(t("saved")); } }, t("save"))),
    h("div", { class: "row", style: "margin-top:14px" }, h("div", { class: "spacer" }),
      h("button", { class: "small danger", onclick: async () => { if (await confirmDlg(t("confirm_delete"), { danger: true, ok: t("delete") })) { await api("DELETE", "/api/admin/devices/" + id); location.hash = "#/devices"; } } }, t("delete"))));
  const control = h("div", { class: "panel" }, h("h3", { style: "margin-top:0" }, t("control")),
    actionBar((kind, payload) => api("POST", `/api/admin/devices/${id}/commands`, { kind, payload })),
    h("div", { class: "row", style: "margin-top:10px" },
      h("button", { onclick: () => liveScreenDialog(id, d.computer || d.id, d.online) }, "🖥  " + t("live_screen"))));
  const i = d.info || {};
  const fld = (label, value) => h("div", {}, h("div", { class: "muted small" }, t(label)), value || "—");
  const infoPanel = h("div", { class: "panel" }, h("h3", { style: "margin-top:0" }, t("info")), h("div", { class: "grid3" },
    fld("user_now", d.online ? (i.ActiveUser || t("nobody")) : "—"),
    fld("users_logged", (i.Users || []).join(", ")),
    fld("ip", [i.LocalIp, d.last_ip ? "(" + d.last_ip + ")" : ""].filter(Boolean).join(" ")),
    fld("license", d.license_status ? (d.license_status === "Licensed" ? (d.license_id || "✓") : licTag(d)) : null),
    fld("acc_title", d.accounts_error ? h("span", { class: "tag bad" }, d.accounts_error) : d.accounts_hash ? h("span", { class: "tag ok" }, t("acc_applied")) : null),
    fld("model", [i.Manufacturer, i.Model].filter(Boolean).join(" ")),
    fld("cpu", i.Cpu), fld("ram", i.RamGB ? i.RamGB + " GB" : ""),
    fld("disk", i.DiskTotalGB ? i.DiskFreeGB + " / " + i.DiskTotalGB + " GB " + t("free") : ""),
    fld("boot", i.LastBoot ? fmtTime(i.LastBoot) + " (" + ago(i.LastBoot) + ")" : ""),
    fld("serial", i.SerialNumber), fld("mac", i.MacAddress),
    fld("agent_ok", i.AgentsConnected !== undefined ? String(i.AgentsConnected) : ""),
    fld("version", d.agent_version)));
  const cmds = h("div", { class: "table-wrap" }, h("table", {}, h("tbody", {}, d.commands.map((c) =>
    h("tr", {}, h("td", {}, fmtTime(c.created_at)), h("td", {}, c.kind), h("td", {}, c.payload ? JSON.parse(c.payload) : ""),
      h("td", {}, c.delivered_at === "expired" ? h("span", { class: "tag" }, t("expired")) : c.delivered_at ? h("span", { class: "tag ok" }, "✓ " + fmtTime(c.delivered_at)) : h("span", { class: "tag warn" }, t("pending"))))))));
  layout("devices", [h("h1", {}, h("span", { class: "dot" + (d.online ? " on" : "") }), d.computer || d.id, " ", lockTag(d)), control, info, infoPanel,
    h("h2", {}, t("recent_events")), eventsTable(events, false),
    d.commands.length ? [h("h2", {}, t("commands")), cmds] : null]);
}

// ------------------------------------------------------------------ събития
function eventsTable(events, showComputer) {
  if (!events.length) return h("div", { class: "panel empty" }, "—");
  return h("div", { class: "table-wrap" }, h("table", {},
    h("thead", {}, h("tr", {}, [t("time"), showComputer ? t("computer") : null, t("action"), t("user"), t("profile"), t("app"), t("path"), ""].filter((x) => x !== null).map((x) => h("th", {}, x)))),
    h("tbody", {}, events.map((e) => h("tr", {},
      h("td", { style: "white-space:nowrap" }, fmtTime(e.time)),
      showComputer ? h("td", {}, h("a", { href: "#/device/" + e.device_id }, e.computer || e.device_id), h("div", { class: "muted small" }, e.client_name)) : null,
      h("td", {}, h("span", { class: "tag " + (e.action === "Audit" ? "warn" : "bad") }, t(e.action))),
      h("td", {}, e.user), h("td", {}, e.profile_name), h("td", {}, e.process_name),
      e.action === "Keyword" ? h("td", {}, h("b", {}, "„" + (e.text || "") + "“"), h("div", { class: "muted small" }, t("keyword") + ": " + (e.keyword || "") + (e.url ? " · " + e.url : "")))
        : h("td", { class: "path" }, h("div", { class: "path-in", title: e.url || e.path || "" }, e.url || e.path)),
      h("td", {}, (e.action === "Blocked" || e.action === "Audit") ? h("button", { class: "small", title: t("allow"), onclick: async () => { await api("POST", `/api/admin/events/${e.id}/allow`); toast(t("saved")); } }, t("allow")) : null))))));
}

async function viewEvents(params) {
  const f = params.get("f") || (params.get("blocked") === "1" ? "Blocked" : "");
  const events = await api("GET", "/api/admin/events?limit=500" + (f ? "&action=" + f : ""));
  const sel = h("select", { onchange: (e) => (location.hash = "#/events" + (e.target.value ? "?f=" + e.target.value : "")) },
    [["", "all_events"], ["Blocked", "programs_only"], ["web", "web_only"]].map(([v, k]) => h("option", { value: v, selected: v === f }, t(k))));
  layout("events", [h("div", { class: "row" }, h("h1", {}, t("events_title")), h("div", { class: "spacer" }), sel), eventsTable(events, true)]);
}

// ------------------------------------------------------------------ сигнали (думи и сайтове)
const alerts = { last: 0, unseen: Number(localStorage.getItem("ag_unseen") || 0) };

function setUnseen(n) {
  alerts.unseen = n;
  localStorage.setItem("ag_unseen", String(n));
  document.querySelectorAll(".alert-badge").forEach((b) => { b.textContent = String(n); b.classList.toggle("hidden", !n); });
}

function alertText(a) {
  const who = (a.computer || "") + (a.group_name ? " (" + a.group_name + ")" : "") + " · " + (a.user || "");
  return a.action === "Keyword" ? `${who}: „${a.text || ""}“ [${t("keyword")}: ${a.keyword}]` : `${who}: ${t("WebBlocked")} – ${a.url}`;
}

function beep() {
  try {
    const ctx = new (window.AudioContext || window.webkitAudioContext)();
    const o = ctx.createOscillator(), g = ctx.createGain();
    o.frequency.value = 880; g.gain.value = 0.08; o.connect(g); g.connect(ctx.destination);
    o.start(); o.stop(ctx.currentTime + 0.25);
  } catch (e) {}
}

async function pollAlerts() {
  if (!localStorage.getItem("ag_token")) return;
  try {
    const r = await api("GET", "/api/admin/alerts?after=" + alerts.last);
    const fresh = alerts.last > 0 ? r.items : [];
    alerts.last = r.last;
    if (!fresh.length) return;
    setUnseen(alerts.unseen + fresh.length);
    beep();
    toast("🔔 " + alertText(fresh[fresh.length - 1]) + (fresh.length > 1 ? ` (+${fresh.length - 1})` : ""), true);
    if (window.Notification && Notification.permission === "granted")
      fresh.slice(-3).forEach((a) => new Notification("EduSafe · " + t("new_alert"), { body: alertText(a), tag: "ag" + a.id }));
    const pg = (location.hash.replace(/^#\/?/, "") || "").split(/[/?]/)[0];
    if (pg === "alerts") route();
  } catch (e) {}
}
setInterval(pollAlerts, 10000);

async function viewAlerts() {
  setUnseen(0);
  const events = await api("GET", "/api/admin/events?limit=500&action=web");
  const nbtn = window.Notification ? (Notification.permission === "granted" ? h("span", { class: "tag ok" }, "✓ " + t("notif_ok"))
    : h("button", { onclick: async () => { await Notification.requestPermission(); route(); } }, "🔔 " + t("notif_on"))) : null;
  layout("alerts", [h("div", { class: "row" }, h("h1", {}, t("alerts_title")), h("div", { class: "spacer" }), h("a", { href: "#/events", class: "btn small" }, t("nav_events")), nbtn), eventsTable(events, true)]);
}

// ------------------------------------------------------------------ клиенти
async function viewClients() {
  const clients = await api("GET", "/api/admin/clients");
  const name = h("input", { type: "text", placeholder: t("client_name"), style: "width:360px" });
  // След създаване на училище веднага се задават акаунтите и паролите
  const add = async () => { if (!name.value.trim()) return; const c = await api("POST", "/api/admin/clients", { name: name.value.trim() }); await route(); accountsDialog({ ...c, accounts: [] }); };
  const rows = clients.map((c) => h("tr", {},
    h("td", {}, h("a", { href: "#/client/" + c.id }, c.name)),
    h("td", {}, h("span", { class: "key" }, c.enrollment_key), " ",
      h("button", { class: "small", onclick: () => { navigator.clipboard.writeText(c.enrollment_key); toast(t("copied")); } }, t("copy")),
      " ", h("button", { class: "small", onclick: async () => { if (await confirmDlg(t("confirm_delete"), { danger: true })) { await api("POST", `/api/admin/clients/${c.id}/rotate-key`); route(); } } }, t("new_key"))),
    h("td", {}, c.device_count + (c.license && c.license.valid && c.license.MaxDevices ? " / " + c.license.MaxDevices : "")),
    h("td", {}, licText(c.license)),
    h("td", {}, c.accounts && c.accounts.length ? c.accounts.map((x) => h("div", { class: "small" },
      (x.Role === "student" ? t("r_student") : t("r_teacher")), " ", h("span", { class: "key" }, x.Name),
      x.HasPassword ? h("span", { class: "muted" }, " · " + t("acc_pw")) : null))
      : h("span", { class: "muted small" }, t("acc_none"))),
    h("td", {}, h("button", { class: "small", onclick: () => accountsDialog(c) }, t("acc_btn")), " ",
      h("button", { class: "small", onclick: () => installDialog(c) }, t("inst_btn")), " ",
      h("button", { class: "small", onclick: () => licenseDialog(c) }, t("lic_set")), " ",
      h("button", { class: "small", onclick: async () => { const n = await promptDlg(t("client_name"), c.name); if (n) { await api("PUT", "/api/admin/clients/" + c.id, { name: n }); route(); } } }, t("rename")),
      " ", h("button", { class: "small danger", onclick: async () => { if (await confirmDlg(t("confirm_delete") + " " + c.name, { danger: true, ok: t("delete") })) { await api("DELETE", "/api/admin/clients/" + c.id); route(); } } }, t("delete")))));
  layout("clients", [h("h1", {}, t("clients_title")),
    h("div", { class: "notice" }, t("enroll_hint"), h("br"), t("server_url") + ": ", h("span", { class: "key" }, location.origin)),
    h("div", { class: "panel row" }, name, h("button", { class: "primary", onclick: add }, t("add"))),
    clients.length ? h("div", { class: "table-wrap" }, h("table", {},
      h("thead", {}, h("tr", {}, [t("client"), t("enroll_key"), t("c_devices"), t("license"), t("acc_title"), ""].map((x) => h("th", {}, x)))), h("tbody", {}, rows))) : null]);
}

// ------------------------------------------------------------------ групи
async function viewGroups() {
  const [groups, clients] = await Promise.all([api("GET", "/api/admin/groups"), api("GET", "/api/admin/clients")]);
  const content = [h("h1", {}, t("groups_title"))];
  for (const c of clients) {
    const name = h("input", { type: "text", placeholder: t("group_name"), style: "width:280px" });
    const mine = groups.filter((g) => g.client_id === c.id);
    content.push(h("div", { class: "panel" },
      h("div", { class: "row" }, h("h3", { style: "margin:0" }, c.name), h("div", { class: "spacer" }), name,
        h("button", { onclick: async () => { if (name.value.trim()) { await api("POST", "/api/admin/groups", { client_id: c.id, name: name.value.trim() }); route(); } } }, t("new_group"))),
      h("table", { style: "margin-top:10px" }, h("tbody", {}, mine.map((g) => h("tr", { class: "click", onclick: () => (location.hash = "#/group/" + g.id) },
        h("td", { style: "width:35%" }, h("b", {}, g.name)),
        h("td", {}, g.device_count + " " + t("devices_n")),
        h("td", {}, g.has_policy ? h("span", { class: "tag ok" }, "rev. " + g.policy_revision + " · " + ago(g.updated_at)) : h("span", { class: "muted" }, t("no_policy")))))))));
  }
  if (!clients.length) content.push(h("div", { class: "panel empty" }, h("a", { href: "#/clients" }, t("new_client"))));
  layout("groups", content);
}

// ------------------------------------------------------------------ редактор на политика
let editor = null; // { gid, policy, dirty }

async function viewGroup(gid) {
  const groups = await api("GET", "/api/admin/groups");
  const g = groups.find((x) => String(x.id) === String(gid));
  if (!g) { location.hash = "#/groups"; return; }
  const data = await api("GET", `/api/admin/groups/${gid}/policy`);
  const devices = await api("GET", "/api/admin/devices?group_id=" + gid);
  if (!editor || editor.gid !== gid) editor = { gid, policy: data.policy, dirty: false, tab: "general", profile: "students" };
  else if (!editor.dirty) editor.policy = data.policy;

  const header = h("div", { class: "row" },
    h("h1", {}, g.client_name + " / " + g.name), h("div", { class: "spacer" }),
    h("button", { class: "small", onclick: async () => { const n = await promptDlg(t("group_name"), g.name); if (n) { await api("PUT", "/api/admin/groups/" + gid, { name: n }); route(); } } }, t("rename")),
    h("button", { class: "small danger", onclick: async () => { if (await confirmDlg(t("confirm_delete"), { danger: true, ok: t("delete") })) { await api("DELETE", "/api/admin/groups/" + gid); location.hash = "#/groups"; } } }, t("delete")));

  const devList = h("div", { class: "panel" }, h("h3", { style: "margin-top:0" }, t("devices_in_group") + " (" + devices.length + ")"),
    devices.length ? h("div", { class: "row" }, devices.map((d) => h("a", { href: "#/device/" + d.id, class: "tag" }, h("span", { class: "dot" + (d.online ? " on" : "") }), d.computer || d.id, d.locked ? " 🔒" : ""))) : h("span", { class: "muted" }, "—"),
    devices.length ? [h("h3", {}, t("control") + " – " + t("whole_group")),
      actionBar((kind, payload) => api("POST", `/api/admin/groups/${gid}/commands`, { kind, payload }))] : null);

  if (!editor.policy) {
    const all = await api("GET", "/api/admin/devices?client_id=" + g.client_id);
    const withSnap = [];
    for (const d of all) { const full = await api("GET", "/api/admin/devices/" + d.id); if (full.has_snapshot) withSnap.push(d); }
    const dsel = h("select", {}, withSnap.map((d) => h("option", { value: d.id }, (d.computer || d.id) + (d.group_name ? " (" + d.group_name + ")" : ""))));
    layout("groups", [header, devList, h("div", { class: "panel" },
      h("p", {}, t("no_policy")),
      h("div", { class: "row" }, h("button", { class: "primary", onclick: () => { editor.policy = data.default; editor.dirty = true; route(); } }, t("start_default"))),
      h("h3", {}, t("from_device")), h("p", { class: "muted" }, t("from_device_hint")),
      withSnap.length ? h("div", { class: "row" }, t("choose_device"), dsel,
        h("button", { onclick: async () => { await api("POST", `/api/admin/groups/${gid}/policy/from-device/${dsel.value}`); editor = null; toast(t("saved")); route(); } }, t("from_device")))
        : h("p", { class: "muted" }, t("no_snapshot")))]);
    return;
  }
  layout("groups", [header, devList, policyEditor(gid, data.revision)]);
}

function policyEditor(gid, revision) {
  const p = editor.policy;
  const dirty = () => { editor.dirty = true; saveBtn.disabled = false; dirtyNote.classList.remove("hidden"); };
  const saveBtn = h("button", { class: "primary", disabled: !editor.dirty, onclick: async () => {
    await api("PUT", `/api/admin/groups/${gid}/policy`, p); editor.dirty = false; toast(t("saved")); route(); } }, t("save"));
  const dirtyNote = h("span", { class: "tag warn" + (editor.dirty ? "" : " hidden") }, t("unsaved"));
  const tabs = [["general", "general"], ["profiles", "profiles"], ["web", "web_filter"], ["users", "users"], ["support", "support"]];
  p.Keywords = p.Keywords || [];
  p.Profiles.forEach((x) => { x.BlockedSites = x.BlockedSites || []; x.AllowedSites = x.AllowedSites || []; });
  const body = h("div");
  const profName = (pr) => pr.Id === "base" ? t("base_profile") : pr.Name;
  const profOptions = (selected) => p.Profiles.filter((x) => x.Id !== "base").map((x) => h("option", { value: x.Id, selected: x.Id === selected }, x.Name));

  function render() {
    tabBar.querySelectorAll("button").forEach((b) => b.classList.toggle("active", b.dataset.tab === editor.tab));
    body.replaceChildren();
    if (editor.tab === "general") {
      body.append(
        h("h3", {}, t("protection")),
        h("label", { class: "f" }, h("input", { type: "radio", name: "mode", checked: p.Enforce, onchange: () => { p.Enforce = true; dirty(); } }), " " + t("enforce_long")),
        h("label", { class: "f" }, h("input", { type: "radio", name: "mode", checked: !p.Enforce, onchange: () => { p.Enforce = false; dirty(); } }), " " + t("audit_long")),
        h("div", { class: "grid3" },
          h("label", { class: "f" }, h("span", {}, t("language")), h("select", { onchange: (e) => { p.Language = e.target.value; dirty(); } },
            h("option", { value: "bg", selected: p.Language === "bg" }, "Български"), h("option", { value: "en", selected: p.Language === "en" }, "English"))),
          h("label", { class: "f" }, h("span", {}, t("default_profile")), h("select", { onchange: (e) => { p.DefaultProfileId = e.target.value; dirty(); } }, profOptions(p.DefaultProfileId))),
          h("label", { class: "f" }, h("span", {}, t("admins_profile")), h("select", { onchange: (e) => { p.AdministratorsProfileId = e.target.value; dirty(); } }, profOptions(p.AdministratorsProfileId)))),
        h("label", { class: "f" }, h("span", {}, t("silent_block")),
          h("input", { type: "text", style: "width:100%", value: (p.SilentBlock || []).join(", "), onchange: (e) => { p.SilentBlock = e.target.value.split(/[,;\s]+/).filter(Boolean); dirty(); } })),
        h("p", { class: "muted small" }, t("silent_hint")),
        h("h3", {}, t("auto_sync_title")),
        h("label", { class: "f" }, h("span", {}, h("input", { type: "checkbox", checked: p.AutoPush !== false, onchange: (e) => { p.AutoPush = e.target.checked; dirty(); } }), " " + t("auto_sync"))),
        h("p", { class: "muted small" }, t("auto_sync_hint")));
    } else if (editor.tab === "profiles") {
      const pr = p.Profiles.find((x) => x.Id === editor.profile) || p.Profiles[0];
      editor.profile = pr.Id;
      const list = h("div", { class: "row" }, p.Profiles.map((x) => h("button", { class: x.Id === pr.Id ? "primary" : "", onclick: () => { editor.profile = x.Id; render(); } }, profName(x))),
        h("button", { onclick: async () => { const n = await promptDlg(t("profile_name")); if (!n) return;
          const id = Math.random().toString(36).slice(2, 12);
          const st = p.Profiles.find((x) => x.Id === "students");
          p.Profiles.push({ Id: id, Name: n, Mode: "Restricted", BlockSystemTools: true, SystemTools: st ? [...st.SystemTools] : [], Rules: [] });
          editor.profile = id; dirty(); render(); } }, "+ " + t("new_profile")));
      const isBase = pr.Id === "base";
      const ruleName = h("input", { type: "text", placeholder: t("name") });
      const ruleType = h("select", {}, ["Folder", "Path", "Hash", "Publisher"].map((x) => h("option", { value: x }, t(x))));
      const ruleValue = h("input", { type: "text", placeholder: "%ProgramFiles%\\Mozilla Firefox\\", style: "flex:1;min-width:300px" });
      const settings = isBase ? null : h("div", {},
        h("div", { class: "row", style: "margin:10px 0" },
          h("input", { type: "text", value: pr.Name, onchange: (e) => { pr.Name = e.target.value; dirty(); } }),
          h("select", { onchange: (e) => { pr.Mode = e.target.value; dirty(); render(); } },
            h("option", { value: "Restricted", selected: pr.Mode === "Restricted" }, t("restricted")),
            h("option", { value: "Unrestricted", selected: pr.Mode === "Unrestricted" }, t("unrestricted"))),
          h("div", { class: "spacer" }),
          ["admins", "staff", "students"].includes(pr.Id) || p.DefaultProfileId === pr.Id || p.AdministratorsProfileId === pr.Id ? null :
            h("button", { class: "small danger", onclick: async () => { if (!(await confirmDlg(t("confirm_delete"), { danger: true, ok: t("delete") }))) return; p.Profiles = p.Profiles.filter((x) => x !== pr);
              p.Assignments = p.Assignments.filter((a) => a.ProfileId !== pr.Id); editor.profile = "students"; dirty(); render(); } }, t("delete"))),
        pr.Mode === "Unrestricted" ? null : h("label", { class: "f" }, h("span", {}, h("input", { type: "checkbox", checked: pr.BlockSystemTools, onchange: (e) => { pr.BlockSystemTools = e.target.checked; dirty(); } }), " " + t("block_tools")),
          h("input", { type: "text", style: "width:100%", value: pr.SystemTools.join(", "), onchange: (e) => { pr.SystemTools = e.target.value.split(/[,;\s]+/).filter(Boolean); dirty(); } })));
      const rules = pr.Mode === "Unrestricted" ? null : h("div", {},
        h("h3", {}, t("rules")),
        h("div", { class: "table-wrap" }, h("table", {},
          h("thead", {}, h("tr", {}, [t("name"), t("type"), t("value"), ""].map((x) => h("th", {}, x)))),
          h("tbody", {}, pr.Rules.map((r) => h("tr", {}, h("td", {}, r.Name), h("td", {}, t(r.Type)), h("td", { class: "path" }, r.Value),
            h("td", {}, h("button", { class: "small danger", onclick: () => { pr.Rules = pr.Rules.filter((x) => x !== r); dirty(); render(); } }, "✕"))))))),
        h("div", { class: "row", style: "margin-top:10px" }, ruleName, ruleType, ruleValue,
          h("button", { onclick: () => { if (!ruleValue.value.trim()) return;
            pr.Rules.push({ Id: Math.random().toString(36).slice(2), Name: ruleName.value.trim() || ruleValue.value.trim(), Type: ruleType.value, Value: ruleValue.value.trim(), Enabled: true });
            dirty(); render(); } }, t("add"))));
      body.append(list, settings, rules);
    } else if (editor.tab === "web") {
      const lines = (v) => v.split(/[\r\n,]+/).map((x) => x.trim()).filter(Boolean);
      const profiles = p.Profiles.filter((x) => x.Id !== "base");
      const pr = profiles.find((x) => x.Id === editor.webProfile) || profiles.find((x) => x.Id === "students") || profiles[0];
      editor.webProfile = pr.Id;
      const cb = (k, label, rerender) => h("label", { class: "f" }, h("span", {}, h("input", { type: "checkbox", checked: !!pr[k],
        onchange: (e) => { pr[k] = e.target.checked; dirty(); if (rerender) render(); } }), " " + t(label)));
      const PRESETS = {
        p_social: ["facebook.com", "instagram.com", "tiktok.com", "snapchat.com", "x.com", "twitter.com", "reddit.com", "pinterest.com"],
        p_video: ["youtube.com", "twitch.tv", "netflix.com", "vbox7.com", "kick.com"],
        p_games: ["roblox.com", "poki.com", "crazygames.com", "miniclip.com", "y8.com", "friv.com", "agame.com", "store.steampowered.com", "epicgames.com"],
        p_chat: ["discord.com", "web.whatsapp.com", "messenger.com", "web.telegram.org", "viber.com"],
        // Най-посещаваните сайтове за възрастни + цели домейни от първо ниво (.xxx, .porn, .sex, .adult).
        // Допълва се от задължителното безопасно търсене и от сигналите за думи.
        p_adult: ["xxx", "porn", "sex", "adult", "pornhub.com", "xvideos.com", "xnxx.com", "xhamster.com", "redtube.com", "youporn.com",
          "tube8.com", "spankbang.com", "eporner.com", "beeg.com", "tnaflix.com", "youjizz.com", "motherless.com", "porn.com",
          "porntrex.com", "hqporner.com", "txxx.com", "upornia.com", "xozilla.com", "fapster.xxx", "brazzers.com", "bangbros.com",
          "realitykings.com", "naughtyamerica.com", "chaturbate.com", "stripchat.com", "bongacams.com", "livejasmin.com", "cam4.com",
          "camsoda.com", "myfreecams.com", "onlyfans.com", "fansly.com", "manyvids.com", "rule34.xxx", "e-hentai.org", "nhentai.net",
          "hanime.tv", "hentaihaven.xxx", "literotica.com", "adultfriendfinder.com"],
      };
      const blockedTa = h("textarea", { rows: 8, disabled: !pr.WebFilter, oninput: (e) => { pr.BlockedSites = lines(e.target.value); dirty(); } }, pr.BlockedSites.join("\n"));
      body.append(
        h("h3", {}, t("keywords")),
        h("p", { class: "muted small" }, t("keywords_hint")),
        h("textarea", { rows: 5, oninput: (e) => { p.Keywords = lines(e.target.value.replace(/,/g, "\n")); dirty(); } }, p.Keywords.join("\n")),
        h("h3", {}, t("profile")),
        h("div", { class: "row" }, profiles.map((x) => h("button", { class: x.Id === pr.Id ? "primary" : "", onclick: () => { editor.webProfile = x.Id; render(); } },
          x.Name, x.WebFilter ? " 🌐" : "", x.MonitorKeywords ? " 🔔" : ""))),
        h("div", { class: "panel", style: "margin-top:10px" },
          cb("WebFilter", "wf_enable", true),
          pr.WebFilter ? [cb("SafeSearch", "wf_safe"), cb("BlockPrivateBrowsing", "wf_private"), cb("AllowOnlyListed", "wf_allowonly")] : null,
          cb("MonitorKeywords", "wf_monitor"),
          pr.WebFilter ? h("div", { class: "grid2" },
            h("label", { class: "f" }, h("span", {}, t("wf_blocked")), blockedTa,
              h("div", { class: "row", style: "margin-top:6px" }, h("span", { class: "muted small" }, t("wf_presets")),
                Object.keys(PRESETS).map((k) => h("button", { class: "small", onclick: () => {
                  PRESETS[k].forEach((d) => { if (!pr.BlockedSites.includes(d)) pr.BlockedSites.push(d); }); dirty(); render(); } }, "+ " + t(k))))),
            h("label", { class: "f" }, h("span", {}, t("wf_allowed")),
              h("textarea", { rows: 8, oninput: (e) => { pr.AllowedSites = lines(e.target.value); dirty(); } }, pr.AllowedSites.join("\n")))) : null,
          h("p", { class: "muted small" }, "ℹ️ " + t("wf_hint"))));
    } else if (editor.tab === "users") {
      const acc = h("input", { type: "text", placeholder: "Uchitel" });
      const ps = h("select", {}, profOptions("staff"));
      body.append(h("p", { class: "muted" }, t("assignments_hint")),
        h("div", { class: "table-wrap" }, h("table", {},
          h("thead", {}, h("tr", {}, [t("account"), t("profile"), ""].map((x) => h("th", {}, x)))),
          h("tbody", {}, p.Assignments.map((a) => h("tr", {}, h("td", {}, a.Account || a.Sid),
            h("td", {}, h("select", { onchange: (e) => { a.ProfileId = e.target.value; dirty(); } }, profOptions(a.ProfileId))),
            h("td", {}, h("button", { class: "small danger", onclick: () => { p.Assignments = p.Assignments.filter((x) => x !== a); dirty(); render(); } }, "✕"))))))),
        h("div", { class: "row", style: "margin-top:10px" }, acc, ps, h("button", { onclick: () => {
          if (!acc.value.trim()) return; p.Assignments.push({ Sid: "", Account: acc.value.trim(), IsGroup: false, ProfileId: ps.value }); dirty(); render(); } }, t("add"))));
    } else if (editor.tab === "support") {
      const s = p.Support;
      const f = (k, label) => h("label", { class: "f" }, h("span", {}, t(label)), h("input", { type: "text", value: s[k] || "", oninput: (e) => { s[k] = e.target.value; dirty(); } }));
      const ta = (k, label) => h("label", { class: "f" }, h("span", {}, t(label)), h("textarea", { oninput: (e) => { s[k] = e.target.value; dirty(); } }, s[k] || ""));
      body.append(h("div", { class: "grid2" }, f("Company", "company"), f("Phone", "phone"), f("Email", "email"), f("Website", "website")), ta("MessageBg", "msg_bg"), ta("MessageEn", "msg_en"));
    }
  }
  const tabBar = h("div", { class: "tabs" }, tabs.map(([id, k]) => h("button", { "data-tab": id, onclick: () => { editor.tab = id; render(); } }, t(k))));
  render();
  return h("div", { class: "panel" },
    h("div", { class: "row" }, h("h3", { style: "margin:0" }, t("edit_policy") + " · rev. " + revision), h("div", { class: "spacer" }), dirtyNote, saveBtn),
    tabBar, body);
}

// ------------------------------------------------------------------ настройки
async function viewSettings() {
  const [admins, sup] = await Promise.all([api("GET", "/api/admin/admins"), api("GET", "/api/admin/settings/support")]);
  const companies = sup.Companies;
  const supField = (c, k, label, type) => h("label", { class: "f" }, h("span", {}, t(label)),
    h("input", { type: "text", inputmode: type || "text", value: c[k] || "", maxlength: 200, oninput: (e) => { c[k] = e.target.value; } }));
  const supportPanel = h("div", { class: "panel", style: "max-width:860px" },
    h("h3", { style: "margin-top:0" }, t("sup_title")),
    h("p", { class: "muted small" }, t("sup_hint")),
    h("div", { class: "sup-grid" }, companies.map((c, i) => h("div", { class: "sup-card" },
      h("h4", {}, t(i === 0 ? "sup_first" : "sup_second")),
      supField(c, "Company", "company"), supField(c, "Phone", "phone", "tel"),
      supField(c, "Email", "email", "email"), supField(c, "Website", "website")))),
    h("div", { class: "row end" }, h("button", { class: "primary", onclick: async () => {
      try { await api("PUT", "/api/admin/settings/support", { Companies: companies }); toast(t("sup_saved")); } catch (e) {}
    } }, t("save"))));
  const o = h("input", { type: "password", autocomplete: "current-password" });
  const n = h("input", { type: "password", autocomplete: "new-password" });
  const au = h("input", { type: "text", autocomplete: "off", placeholder: "ivan.petrov" });
  const ap = h("input", { type: "password", autocomplete: "new-password" });
  const addAdmin = async () => {
    try {
      await api("POST", "/api/admin/admins", { username: au.value.trim(), password: ap.value });
      toast(t("adm_added")); route();
    } catch (e) {}
  };
  const adminsPanel = h("div", { class: "panel", style: "max-width:640px" },
    h("h3", { style: "margin-top:0" }, t("adm_title")),
    h("p", { class: "muted small" }, t("adm_hint")),
    h("div", { class: "table-wrap" }, h("table", {},
      h("thead", {}, h("tr", {}, h("th", {}, t("username")), h("th", {}, t("t_created")), h("th", {}))),
      h("tbody", {}, admins.map((a) => h("tr", {},
        h("td", {}, h("span", { class: "key" }, a.username), a.me ? h("span", { class: "tag" }, " " + t("adm_you")) : null),
        h("td", { class: "muted small" }, ago(a.created_at)),
        h("td", {}, a.me ? null : h("div", { class: "row", style: "justify-content:flex-end" },
          h("button", { class: "small danger", onclick: async () => {
            if (await confirmDlg(t("adm_confirm_del").replace("%s", a.username), { danger: true, ok: t("delete") })) {
              await api("DELETE", "/api/admin/admins/" + a.id); route();
            } } }, t("delete"))))))))),
    h("h3", {}, t("adm_new")),
    h("div", { class: "grid2" },
      h("label", { class: "f" }, h("span", {}, t("adm_username")), au),
      h("label", { class: "f" }, h("span", {}, t("new_pw")), ap)),
    h("div", { class: "row end" }, h("button", { class: "primary", onclick: addAdmin }, t("add"))));
  layout("settings", [h("h1", {}, t("nav_settings")), supportPanel, adminsPanel, h("div", { class: "panel", style: "max-width:420px" },
    h("h3", { style: "margin-top:0" }, t("change_pw")),
    h("label", { class: "f" }, h("span", {}, t("old_pw")), o),
    h("label", { class: "f" }, h("span", {}, t("new_pw")), n),
    h("div", { class: "row end" }, h("button", { class: "primary", onclick: async () => { await api("POST", "/api/admin/password", { old: o.value, new: n.value }); o.value = n.value = ""; toast(t("saved")); } }, t("save")))),
    h("div", { class: "panel", style: "max-width:420px" },
      h("h3", { style: "margin-top:0" }, t("nav_licenses")),
      h("p", { class: "muted small" }, t("set_lic_hint")),
      h("a", { href: "#/licenses", class: "btn small" }, t("open_link"))),
    h("div", { class: "panel", style: "max-width:420px" },
      h("h3", { style: "margin-top:0" }, t("nav_events")),
      h("p", { class: "muted small" }, t("set_ev_hint")),
      h("a", { href: "#/events", class: "btn small" }, t("open_link")))]);
}

// ------------------------------------------------------------------ маршрути
// ------------------------------------------------------------------ страница на училище (зали + учител на всяка)
async function viewClient(id) {
  const clients = await api("GET", "/api/admin/clients");
  const c = clients.find((x) => String(x.id) === String(id));
  if (!c) { location.hash = "#/clients"; return; }
  const [groups, teachers] = await Promise.all([
    api("GET", "/api/admin/groups?client_id=" + id),
    api("GET", "/api/admin/teachers")]);
  const mine = teachers.filter((te) => String(te.client_id) === String(c.id));
  const teacherOf = (gid) => mine.find((te) => te.group_id === gid);

  const title = h("div", { class: "row" },
    h("h1", { style: "margin:0" }, c.name), h("div", { class: "spacer" }),
    h("a", { href: "#/devices?client=" + c.id, class: "btn small" }, t("nav_devices")),
    h("button", { class: "small", onclick: () => accountsDialog(c) }, t("acc_btn")),
    h("button", { class: "small", onclick: () => installDialog(c) }, t("inst_btn")),
    h("button", { class: "small", onclick: () => licenseDialog(c) }, t("lic_set")));

  const nameIn = h("input", { type: "text", placeholder: t("group_name"), style: "width:260px" });
  const addRoom = async () => { if (nameIn.value.trim()) { await api("POST", "/api/admin/groups", { client_id: c.id, name: nameIn.value.trim() }); route(); } };

  const rowFor = (g) => {
    const te = teacherOf(g.id);
    const teacherCell = te
      ? h("div", { class: "row", style: "gap:8px" },
          h("span", {}, h("b", {}, te.name || te.username), " ", h("span", { class: "key" }, te.username)),
          h("button", { class: "small", onclick: () => teacherDialog(te, groups) }, t("t_edit")),
          h("button", { class: "small danger", onclick: async () => { if (await confirmDlg(t("confirm_delete"), { danger: true, ok: t("delete") })) { await api("DELETE", "/api/admin/teachers/" + te.id); route(); } } }, t("delete")))
      : h("button", { class: "small primary", onclick: () => addTeacherDialog(g) }, "＋ " + t("add_teacher"));
    return h("tr", {},
      h("td", { style: "width:32%" }, h("a", { href: "#/group/" + g.id }, h("b", {}, g.name))),
      h("td", {}, g.device_count + " " + t("devices_n") + (g.has_policy ? "" : " · " + t("no_policy"))),
      h("td", {}, teacherCell));
  };

  const roomsPanel = h("div", { class: "panel" },
    h("div", { class: "row" }, h("h3", { style: "margin:0" }, t("rooms")), h("div", { class: "spacer" }), nameIn,
      h("button", { onclick: addRoom }, t("new_group"))),
    groups.length
      ? h("div", { class: "table-wrap", style: "margin-top:12px" }, h("table", {},
          h("thead", {}, h("tr", {}, h("th", {}, t("room")), h("th", {}, t("c_devices")), h("th", {}, t("teacher_col")))),
          h("tbody", {}, groups.map(rowFor))))
      : h("div", { class: "empty" }, t("no_rooms")));

  layout("clients", [
    h("div", {}, h("a", { href: "#/clients", class: "muted small" }, "← " + t("clients_title"))),
    title,
    h("div", { class: "notice", style: "margin-top:12px" }, t("enroll_key") + ": ", h("span", { class: "key" }, c.enrollment_key),
      " ", h("button", { class: "small", onclick: () => { navigator.clipboard.writeText(c.enrollment_key); toast(t("copied")); } }, t("copy"))),
    roomsPanel,
  ]);
}

function addTeacherDialog(group) {
  const u = h("input", { type: "text", autocomplete: "off", style: "width:100%", placeholder: "ivanova" });
  const nm = h("input", { type: "text", style: "width:100%" });
  const pw = h("input", { type: "text", autocomplete: "new-password", style: "width:100%" });
  const close = () => ov.remove();
  const save = async () => {
    try {
      await api("POST", "/api/admin/teachers",
        { username: u.value.trim(), name: nm.value.trim(), group_id: group.id, password: pw.value });
      close(); toast(t("t_added")); route();
    } catch (e) {}
  };
  const ov = h("div", { class: "overlay", onclick: (e) => { if (e.target === ov) close(); } },
    h("div", { class: "panel dialog" },
      h("div", { class: "row" }, h("h3", { style: "margin:0" }, t("add_teacher") + " – " + group.name), h("div", { class: "spacer" }), h("button", { onclick: close }, "✕")),
      h("label", { class: "f" }, h("span", {}, t("t_username")), u),
      h("label", { class: "f" }, h("span", {}, t("t_name")), nm),
      h("label", { class: "f" }, h("span", {}, t("t_password")), pw),
      h("p", { class: "muted small" }, t("t_hint")),
      h("div", { class: "row end", style: "margin-top:10px" }, h("button", { class: "primary", onclick: save }, t("t_save")))));
  document.body.append(ov);
  u.focus();
}

// ------------------------------------------------------------------ учители
function groupLabel(g) { return (g.client_name ? g.client_name + " · " : "") + g.name; }

async function viewTeachers() {
  const [teachers, groups] = await Promise.all([
    api("GET", "/api/admin/teachers"), api("GET", "/api/admin/groups")]);
  const u = h("input", { type: "text", autocomplete: "off", placeholder: "ivanova" });
  const nm = h("input", { type: "text", autocomplete: "off" });
  const gsel = h("select", {}, h("option", { value: "" }, t("t_choose_group")),
    groups.map((g) => h("option", { value: g.id }, groupLabel(g))));
  const pw = h("input", { type: "text", autocomplete: "new-password" });
  const add = async () => {
    if (!gsel.value) { toast(t("t_group_req"), true); return; }
    try {
      await api("POST", "/api/admin/teachers",
        { username: u.value.trim(), name: nm.value.trim(), group_id: Number(gsel.value), password: pw.value });
      toast(t("t_added")); route();
    } catch (e) {}
  };
  const loginUrl = location.origin + "/teacher";
  const form = h("div", { class: "panel" },
    h("h3", { style: "margin-top:0" }, t("new_teacher")),
    h("div", { class: "grid2" },
      h("label", { class: "f" }, h("span", {}, t("t_username")), u),
      h("label", { class: "f" }, h("span", {}, t("t_name")), nm),
      h("label", { class: "f" }, h("span", {}, t("t_classroom")), gsel),
      h("label", { class: "f" }, h("span", {}, t("t_password")), pw)),
    h("p", { class: "muted small" }, t("t_hint")),
    h("div", { class: "row end" }, h("button", { class: "primary", onclick: add }, t("add"))));
  const table = teachers.length ? h("div", { class: "table-wrap" }, h("table", {},
    h("thead", {}, h("tr", {}, h("th", {}, t("t_name")), h("th", {}, t("t_username")), h("th", {}, t("t_classroom")),
      h("th", {}, t("t_created")), h("th", {}))),
    h("tbody", {}, teachers.map((te) => h("tr", {},
      h("td", {}, te.name || "—"),
      h("td", {}, h("span", { class: "key" }, te.username)),
      h("td", {}, te.group_id ? (te.client_name ? te.client_name + " · " : "") + (te.group_name || "") : h("span", { class: "tag warn" }, t("no_group"))),
      h("td", { class: "muted small" }, ago(te.created_at)),
      h("td", {}, h("div", { class: "row", style: "justify-content:flex-end;gap:7px" },
        h("button", { class: "small", onclick: () => teacherDialog(te, groups) }, t("t_edit")),
        h("button", { class: "small danger", onclick: async () => { if (await confirmDlg(t("confirm_delete"), { danger: true, ok: t("delete") })) { await api("DELETE", "/api/admin/teachers/" + te.id); route(); } } }, t("delete")))))))))
    : h("div", { class: "empty" }, t("no_teachers"));
  layout("teachers", [
    h("h1", {}, t("teachers_title")),
    h("div", { class: "notice" }, t("teacher_link") + " ", h("a", { href: loginUrl, target: "_blank" }, loginUrl)),
    form, table,
  ]);
}

function teacherDialog(te, groups) {
  const nm = h("input", { type: "text", value: te.name || "", style: "width:100%" });
  const gsel = h("select", { style: "width:100%" },
    groups.map((g) => h("option", { value: g.id, selected: g.id === te.group_id }, groupLabel(g))));
  const pw = h("input", { type: "text", autocomplete: "new-password", style: "width:100%" });
  const close = () => ov.remove();
  const save = async () => {
    try {
      await api("PUT", "/api/admin/teachers/" + te.id,
        { name: nm.value.trim(), group_id: Number(gsel.value) || te.group_id, password: pw.value || undefined });
      close(); toast(t("t_updated")); route();
    } catch (e) {}
  };
  const ov = h("div", { class: "overlay", onclick: (e) => { if (e.target === ov) close(); } },
    h("div", { class: "panel dialog" },
      h("div", { class: "row" }, h("h3", { style: "margin:0" }, (te.name || te.username)), h("div", { class: "spacer" }), h("button", { onclick: close }, "✕")),
      h("label", { class: "f" }, h("span", {}, t("t_name")), nm),
      h("label", { class: "f" }, h("span", {}, t("t_classroom")), gsel),
      h("label", { class: "f" }, h("span", {}, t("t_reset_pw")), pw),
      h("div", { class: "row end", style: "margin-top:10px" }, h("button", { class: "primary", onclick: save }, t("t_save")))));
  document.body.append(ov);
}

async function route() {
  document.documentElement.lang = lang;
  if (!localStorage.getItem("ag_token")) return viewLogin();
  const hash = location.hash.replace(/^#\/?/, "") || "dashboard";
  const [path, query] = hash.split("?");
  const params = new URLSearchParams(query || "");
  const [page, arg] = path.split("/");
  if (page !== "group" && editor && editor.dirty && !(await confirmDlg(t("unsaved")))) { location.hash = "#/group/" + editor.gid; return; }
  if (page !== "group") editor = null;
  try {
    if (page === "device") await viewDevice(decodeURIComponent(arg));
    else if (page === "groups") await viewGroups();
    else if (page === "group") await viewGroup(arg);
    else if (page === "dashboard") await viewDashboard();
    else if (page === "room") await viewRoom(arg);
    else if (page === "clients") await viewClients();
    else if (page === "client") await viewClient(arg);
    else if (page === "teachers") await viewTeachers();
    else if (page === "licenses") await viewLicenses();
    else if (page === "events") await viewEvents(params);
    else if (page === "alerts") await viewAlerts();
    else if (page === "settings") viewSettings();
    else if (page === "help") await viewHelp();
    else await viewDevices(params);
  } catch (e) { if (e.message !== "401") console.error(e); }
}
window.addEventListener("hashchange", route);
setInterval(() => { const pg = (location.hash.replace(/^#\/?/, "") || "dashboard").split(/[/?]/)[0];
  if (localStorage.getItem("ag_token") && (pg === "devices" || pg === "device" || pg === "dashboard" || pg === "room") && !document.querySelector("input:focus, input.sel:checked")) route(); }, 15000);
route();
pollAlerts();
