using System;
using System.Collections.Generic;
using System.Text;

namespace AppGuard.Core
{
    // Преводи: български (bg) и английски (en). Нов текст = нов ред тук.
    public static class Strings
    {
        public static string Lang = "bg";

        private static readonly Dictionary<string, string[]> T = new Dictionary<string, string[]>();

        private static void A(string key, string bg, string en) { T[key] = new string[] { bg, en }; }

        static Strings()
        {
            // --- Агент / съобщение при блокиране ---
            A("blocked.title", "Програмата е блокирана", "Application blocked");
            A("lic.licensed", "Лицензиран за „{0}“ (лиценз {1}, валиден до {2}).", "Licensed to \"{0}\" (licence {1}, valid until {2}).");
            A("lic.forever", "безсрочно", "no expiry");
            A("lic.grace", "Лицензът е изтекъл на {0}. Защитата работи още {1} дни – подновете лиценза.", "The licence expired on {0}. Protection keeps working for {1} more days – please renew.");
            A("lic.trial", "Пробен период – остават {0} дни. Въведете лиценз, за да продължи защитата.", "Trial – {0} days left. Enter a licence to keep protection on.");
            A("lic.expired", "Лицензът е изтекъл на {0}. Защитата е изключена – само се записват събития.", "The licence expired on {0}. Protection is off – events are only logged.");
            A("lic.trialover", "Пробният период е свършил и няма лиценз. Защитата е изключена – само се записват събития.", "The trial has ended and there is no licence. Protection is off – events are only logged.");
            A("lic.invalid", "Лицензът е невалиден. Защитата е изключена.", "The licence is invalid. Protection is off.");
            A("tab.license", "Лиценз", "Licence");
            A("lic.load", "Зареди лиценз от файл...", "Load licence from file...");
            A("lic.paste", "или поставете текста на лиценза тук:", "or paste the licence text here:");
            A("lic.apply", "Приложи", "Apply");
            A("lic.ok", "Лицензът е приложен.", "The licence has been applied.");
            A("lic.bad", "Лицензът не е валиден.", "The licence is not valid.");
            A("lic.info", "Лицензът се издава от фирмата, която поддържа компютрите. При онлайн управление се получава автоматично от сървъра.", "The licence is issued by the support company. With online management it is delivered automatically by the server.");
            A("site.title", "Сайтът е блокиран", "Website blocked");
            A("site.header", "Този сайт не е разрешен", "This website is not allowed");
            A("site.label", "Сайт", "Website");
            A("site.default", "Достъпът до този сайт е забранен на този компютър.", "Access to this website is not allowed on this computer.");
            A("blocked.header", "Стартирането на тази програма не е разрешено", "This application is not allowed to run");
            A("blocked.default",
              "Тази програма не е одобрена за използване на този компютър.\r\n\r\nАко ви е необходима, моля, свържете се с фирмата, която поддържа компютрите.",
              "This application has not been approved for use on this computer.\r\n\r\nIf you need it, please contact the company that maintains these computers.");
            A("audit.title", "Режим на наблюдение", "Monitoring mode");
            A("audit.text", "Тази програма не е в списъка с разрешени. В момента е разрешена, защото защитата е в режим на наблюдение.",
                            "This application is not on the allowed list. It is running only because protection is in monitoring mode.");
            A("support.company", "Фирма", "Company");
            A("support.phone", "Телефон", "Phone");
            A("support.email", "Имейл", "E-mail");
            A("support.web", "Уебсайт", "Website");
            A("support.title", "Техническа поддръжка", "Technical support");
            A("support.none", "Данните за контакт все още не са въведени.", "Contact details have not been entered yet.");
            A("ok", "Разбрах", "OK");
            A("message.title", "Съобщение от администратора", "Message from the administrator");
            A("lock.title", "Компютърът е заключен", "This computer is locked");
            A("lock.default", "Компютърът е заключен от администратора.", "This computer has been locked by the administrator.");
            A("restart.msg", "Компютърът ще се рестартира след {0} секунди.", "This computer will restart in {0} seconds.");
            A("shutdown.msg", "Компютърът ще се изключи след {0} секунди.", "This computer will shut down in {0} seconds.");
            A("tray.tooltip", "Защитата на компютъра е активна", "Computer protection is active");
            A("tray.tooltip.audit", "Защита: режим на наблюдение", "Protection: monitoring mode");
            A("tray.tooltip.offline", "Защитата не отговаря", "Protection service is not responding");
            A("tray.support", "Контакт с поддръжката", "Contact support");
            A("app", "Програма", "Application");
            A("path", "Път", "Path");

            // --- Администраторски панел ---
            A("admin.title", "EduSafe – Администриране", "EduSafe – Administration");
            A("login.title", "Вход", "Sign in");
            A("login.prompt", "Въведете администраторската парола:", "Enter the administrator password:");
            A("login.wrong", "Грешна парола.", "Wrong password.");
            A("login.user", "Потребител (администратор на конзолата):", "Username (console administrator):");
            A("login.pass", "Парола:", "Password:");
            A("login.offline", "Няма връзка с конзолата. Отворете панела, когато компютърът е онлайн.", "No connection to the console. Open the panel when the computer is online.");
            A("login.throttled", "Твърде много опити. Опитайте по-късно.", "Too many attempts. Try again later.");
            A("setpw.title", "Нова парола", "New password");
            A("setpw.prompt", "Задайте администраторска парола за EduSafe (поне 6 символа):", "Set an EduSafe administrator password (at least 6 characters):");
            A("setpw.repeat", "Повторете паролата:", "Repeat the password:");
            A("setpw.mismatch", "Паролите не съвпадат или са по-къси от 6 символа.", "Passwords do not match or are shorter than 6 characters.");
            A("tab.profiles", "Профили и програми", "Profiles and applications");
            A("tab.users", "Потребители", "Users");
            A("tab.settings", "Настройки", "Settings");
            A("tab.events", "Събития", "Events");
            A("profile.base", "Базови (за всички)", "Base (all profiles)");
            A("profile.add", "Нов профил", "New profile");
            A("profile.rename", "Преименувай", "Rename");
            A("profile.delete", "Изтрий", "Delete");
            A("profile.name", "Име на профила:", "Profile name:");
            A("profile.mode", "Режим:", "Mode:");
            A("mode.restricted", "Само разрешените програми", "Allowed applications only");
            A("mode.unrestricted", "Без ограничения", "Unrestricted");
            A("profile.blocktools", "Блокирай системните инструменти:", "Block system tools:");
            A("profile.cannotdelete", "Този профил не може да бъде изтрит, защото се използва.", "This profile cannot be deleted because it is in use.");
            A("rules.name", "Име", "Name");
            A("rules.type", "Вид", "Type");
            A("rules.value", "Стойност", "Value");
            A("rules.fromInstalled", "Добави от инсталираните…", "Add from installed…");
            A("rules.addFile", "Добави файл…", "Add file…");
            A("rules.addFolder", "Добави папка…", "Add folder…");
            A("rules.addManual", "Ръчно правило…", "Manual rule…");
            A("rules.remove", "Премахни", "Remove");
            A("rules.base.hint", "Базовите правила важат за всички ограничени профили. Windows е разрешен автоматично (без системните инструменти).",
                                 "Base rules apply to every restricted profile. Windows itself is allowed automatically (except system tools).");
            A("type.Path", "Файл", "File");
            A("type.Folder", "Папка", "Folder");
            A("type.Hash", "Отпечатък (SHA-256)", "Hash (SHA-256)");
            A("type.Publisher", "Издател (подпис)", "Publisher (signature)");
            A("installed.title", "Инсталирани програми", "Installed applications");
            A("installed.scanning", "Търсене на програми…", "Searching for applications…");
            A("installed.folder", "Разреши цялата папка на програмата (препоръчително)", "Allow the whole program folder (recommended)");
            A("installed.add", "Добави избраните", "Add selected");
            A("file.ruleType", "Как да се разпознава файлът?", "How should the file be recognised?");
            A("file.publisherNone", "Файлът няма валиден цифров подпис.", "The file has no valid digital signature.");
            A("file.userWritable", "Внимание: файлът е в папка, в която потребителите могат да пишат. Препоръчва се правило по отпечатък.",
                                   "Warning: the file is in a folder users can write to. A hash rule is recommended.");
            A("folder.userWritable", "Внимание: потребителите могат да записват файлове в тази папка, така че всяка програма, копирана там, ще бъде разрешена. Продължаване?",
                                     "Warning: users can write to this folder, so any program copied there would be allowed. Continue?");
            A("users.account", "Акаунт", "Account");
            A("users.kind", "Вид", "Kind");
            A("users.profile", "Профил", "Profile");
            A("users.user", "Потребител", "User");
            A("users.group", "Група", "Group");
            A("users.default", "Профил за всички останали:", "Profile for everyone else:");
            A("users.admins", "Профил за администраторите на компютъра:", "Profile for computer administrators:");
            A("users.setProfile", "Задай профил на избраните:", "Set profile for selected:");
            A("users.auto", "(по подразбиране)", "(default)");
            A("users.refresh", "Опресни", "Refresh");
            A("settings.language", "Език / Language:", "Language / Език:");
            A("settings.mode", "Режим на защитата", "Protection mode");
            A("settings.enforce", "Блокиране – неразрешените програми се спират", "Enforce – unapproved applications are stopped");
            A("settings.audit", "Само наблюдение – нищо не се спира, само се записва (за настройка)", "Monitor only – nothing is stopped, only logged (for setup)");
            A("settings.support", "Данни за поддръжка (показват се при блокиране)", "Support details (shown when an app is blocked)");
            A("settings.msgBg", "Съобщение (BG):", "Message (BG):");
            A("settings.msgEn", "Съобщение (EN):", "Message (EN):");
            A("settings.msgHint", "Празно = стандартен текст", "Empty = default text");
            A("settings.server", "Онлайн управление (подготвено, все още по избор)", "Online management (prepared, optional)");
            A("settings.serverEnabled", "Включено", "Enabled");
            A("settings.serverUrl", "Адрес на сървъра:", "Server URL:");
            A("settings.serverKey", "Ключ за регистрация:", "Enrollment key:");
            A("settings.serverGroup", "Група / обект:", "Group / site:");
            A("settings.serverInterval", "Синхронизация (сек.):", "Sync interval (s):");
            A("settings.deviceId", "ID на компютъра:", "Computer ID:");
            A("settings.changePw", "Смяна на паролата…", "Change password…");
            A("settings.langRestart", "Езикът на панела ще се смени при следващо отваряне.", "The panel language will change next time it is opened.");
            A("events.time", "Време", "Time");
            A("events.action", "Действие", "Action");
            A("events.user", "Потребител", "User");
            A("events.profile", "Профил", "Profile");
            A("events.app", "Програма", "Application");
            A("events.path", "Път", "Path");
            A("events.refresh", "Опресни", "Refresh");
            A("events.allow", "Разреши избраните за техния профил", "Allow selected for their profile");
            A("events.allowed", "Добавени правила: {0}. Натиснете „Запази“, за да се приложат.", "Rules added: {0}. Click “Save” to apply them.");
            A("action.Blocked", "Блокирано", "Blocked");
            A("action.Audit", "Наблюдение", "Monitored");
            A("save", "Запази и приложи", "Save and apply");
            A("saved", "Настройките са запазени и приложени.", "Settings saved and applied.");
            A("cancel", "Отказ", "Cancel");
            A("unsaved", "Има незапазени промени. Да се запазят ли?", "There are unsaved changes. Save them?");
            A("svc.running", "Услугата работи", "Service is running");
            A("svc.stopped", "Услугата НЕ работи", "Service is NOT running");
            A("svc.missing", "Услугата не е инсталирана", "Service is not installed");
            A("needAdmin", "Панелът трябва да се стартира като администратор.", "The panel must be run as administrator.");
            A("error", "Грешка", "Error");
            A("confirm.delete", "Да се изтрие ли профилът „{0}“?", "Delete profile “{0}”?");
        }

        public static string Get(string key) { return Get(key, Lang); }

        public static string Get(string key, string lang)
        {
            string[] v;
            if (!T.TryGetValue(key, out v)) return key;
            return lang == "en" ? v[1] : v[0];
        }

        // Пълният текст на съобщението при блокиране.
        public static string BuildBlockedMessage(SupportInfo s, string lang)
        {
            StringBuilder sb = new StringBuilder();
            string custom = s == null ? null : (lang == "en" ? s.MessageEn : s.MessageBg);
            sb.Append(string.IsNullOrEmpty(custom) ? Get("blocked.default", lang) : custom);
            string contacts = BuildContacts(s, lang);
            if (contacts.Length > 0) sb.Append("\r\n\r\n").Append(contacts);
            return sb.ToString();
        }

        public static string BuildContacts(SupportInfo s, string lang)
        {
            if (s == null) return "";
            string a = ContactBlock(s.Company, s.Phone, s.Email, s.Website, lang);
            string b = ContactBlock(s.Company2, s.Phone2, s.Email2, s.Website2, lang);
            if (a.Length > 0 && b.Length > 0) return a + "\r\n\r\n" + b;
            return a.Length > 0 ? a : b;
        }

        private static string ContactBlock(string company, string phone, string email, string web, string lang)
        {
            StringBuilder sb = new StringBuilder();
            if (!string.IsNullOrEmpty(company)) sb.Append(Get("support.company", lang)).Append(": ").Append(company).Append("\r\n");
            if (!string.IsNullOrEmpty(phone)) sb.Append(Get("support.phone", lang)).Append(": ").Append(phone).Append("\r\n");
            if (!string.IsNullOrEmpty(email)) sb.Append(Get("support.email", lang)).Append(": ").Append(email).Append("\r\n");
            if (!string.IsNullOrEmpty(web)) sb.Append(Get("support.web", lang)).Append(": ").Append(web).Append("\r\n");
            return sb.ToString().TrimEnd();
        }
    }
}
