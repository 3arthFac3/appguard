// AppGuard - модели на данните (политика, профили, правила, събития).
// Кодът е C# 5 / .NET Framework 4.8, за да се компилира с вградения в Windows компилатор
// и да работи на всеки Windows 10/11 без допълнителни инсталации.
using System;
using System.Collections.Generic;
using System.Runtime.Serialization;

namespace AppGuard.Core
{
    public static class ProfileMode
    {
        public const string Restricted = "Restricted";     // само разрешените програми
        public const string Unrestricted = "Unrestricted"; // без ограничения
    }

    public static class RuleType
    {
        public const string Path = "Path";           // точно този файл
        public const string Folder = "Folder";       // всичко в тази папка (префикс на пътя)
        public const string Hash = "Hash";           // SHA-256 на файла (за файлове в папки, където потребителят пише)
        public const string Publisher = "Publisher"; // валиден цифров подпис от този издател
    }

    [DataContract]
    public class AppRule
    {
        [DataMember] public string Id;
        [DataMember] public string Name;
        [DataMember] public string Type;
        [DataMember] public string Value;
        [DataMember] public bool Enabled;

        public static AppRule Create(string name, string type, string value)
        {
            AppRule r = new AppRule();
            r.Id = Guid.NewGuid().ToString("N");
            r.Name = name;
            r.Type = type;
            r.Value = value;
            r.Enabled = true;
            return r;
        }
    }

    [DataContract]
    public class Profile
    {
        public const string BaseId = "base"; // базовите правила важат за всички ограничени профили

        [DataMember] public string Id;
        [DataMember] public string Name;
        [DataMember] public string Mode;
        [DataMember] public bool BlockSystemTools;
        [DataMember] public List<string> SystemTools; // напр. cmd.exe, powershell.exe, regedit.exe
        [DataMember] public List<AppRule> Rules;

        // Уеб филтър (Chrome, Edge, Brave) - важи за потребителите с този профил
        [DataMember] public bool WebFilter;
        [DataMember] public List<string> BlockedSites;   // напр. youtube.com, tiktok.com, facebook.com/games
        [DataMember] public List<string> AllowedSites;   // изключения; при AllowOnlyListed - единствените разрешени
        [DataMember] public bool AllowOnlyListed;        // всичко останало е забранено (напр. по време на изпит)
        [DataMember] public bool SafeSearch;             // задължително безопасно търсене в Google/Bing/YouTube
        [DataMember] public bool BlockPrivateBrowsing;   // без InPrivate/инкогнито/гост режим
        [DataMember] public bool MonitorKeywords;        // сигнал към сървъра при забранени думи

        public bool IsBase { get { return Id == BaseId; } }
        public bool IsRestricted { get { return Mode != ProfileMode.Unrestricted; } }
    }

    [DataContract]
    public class UserAssignment
    {
        [DataMember] public string Sid;       // SID на потребител или група
        [DataMember] public string Account;   // само за показване, напр. PC01\ivan
        [DataMember] public bool IsGroup;
        [DataMember] public string ProfileId;
    }

    [DataContract]
    public class SupportInfo
    {
        [DataMember] public string Company;
        [DataMember] public string Phone;
        [DataMember] public string Email;
        [DataMember] public string Website;
        // Втора фирма за поддръжка (по желание) - показва се под първата
        [DataMember] public string Company2;
        [DataMember] public string Phone2;
        [DataMember] public string Email2;
        [DataMember] public string Website2;
        [DataMember] public string MessageBg; // ако е празно - стандартен текст
        [DataMember] public string MessageEn;
    }

    [DataContract]
    public class ServerSettings
    {
        // Подготовка за онлайн управление. Докато Enabled=false, нищо не се изпраща.
        [DataMember] public bool Enabled;
        [DataMember] public string Url;            // напр. https://console.firma.bg
        [DataMember] public string EnrollmentKey;  // ключ за регистриране на компютъра
        [DataMember] public int SyncIntervalSeconds;
        [DataMember] public string Group;          // напр. "СУ Христо Ботев / Кабинет 2"
    }

    [DataContract]
    public class Policy
    {
        public const int CurrentSchema = 1;

        [DataMember] public int Schema;
        [DataMember] public long Revision;          // расте при всяка промяна (нужно за синхронизация)
        [DataMember] public string UpdatedAt;
        [DataMember] public string UpdatedBy;       // "local" или "server"
        [DataMember] public long ServerRevision;    // последната версия, получена от сървъра
        [DataMember] public bool Enforce;           // false = само наблюдение (одит), нищо не се спира
        [DataMember] public string Language;        // "bg" или "en"
        [DataMember] public string DefaultProfileId;
        [DataMember] public string AdministratorsProfileId; // за членове на локалната група Administrators
        [DataMember] public List<Profile> Profiles;
        [DataMember] public List<UserAssignment> Assignments;
        [DataMember] public SupportInfo Support;
        [DataMember] public List<string> Keywords;   // думи, за които се изпраща сигнал (за профили с MonitorKeywords)
        [DataMember] public List<string> SilentBlock; // файлове, които се спират без съобщение (фонови програми на Windows)
        [DataMember] public ServerSettings Server;
        [DataMember] public string AdminPasswordHash; // PBKDF2; само на този компютър

        public Profile FindProfile(string id)
        {
            if (Profiles == null || id == null) return null;
            foreach (Profile p in Profiles) if (p.Id == id) return p;
            return null;
        }

        public Profile BaseProfile { get { return FindProfile(Profile.BaseId); } }

        // Попълва липсващи полета (DataContractJsonSerializer не изпълнява инициализатори).
        public void Normalize()
        {
            if (Schema == 0) Schema = CurrentSchema;
            if (string.IsNullOrEmpty(Language)) Language = "bg";
            if (Profiles == null) Profiles = new List<Profile>();
            if (Assignments == null) Assignments = new List<UserAssignment>();
            if (Support == null) Support = new SupportInfo();
            if (Server == null) Server = new ServerSettings();
            if (Keywords == null) Keywords = new List<string>();
            if (SilentBlock == null) SilentBlock = new List<string>(DefaultPolicy.DefaultSilentBlock);
            if (Server.SyncIntervalSeconds <= 0) Server.SyncIntervalSeconds = 300;
            foreach (Profile p in Profiles)
            {
                if (p.Rules == null) p.Rules = new List<AppRule>();
                if (p.SystemTools == null) p.SystemTools = new List<string>();
                if (p.BlockedSites == null) p.BlockedSites = new List<string>();
                if (p.AllowedSites == null) p.AllowedSites = new List<string>();
                if (string.IsNullOrEmpty(p.Mode)) p.Mode = ProfileMode.Restricted;
                foreach (AppRule r in p.Rules) if (string.IsNullOrEmpty(r.Id)) r.Id = Guid.NewGuid().ToString("N");
            }
            if (BaseProfile == null) Profiles.Insert(0, DefaultPolicy.CreateBaseProfile());
        }
    }

    [DataContract]
    public class GuardEvent
    {
        [DataMember] public string Time;        // ISO 8601, UTC
        [DataMember] public string Action;      // Blocked | Audit
        [DataMember] public string Computer;
        [DataMember] public string DeviceId;
        [DataMember] public string User;
        [DataMember] public string UserSid;
        [DataMember] public int SessionId;
        [DataMember] public int ProcessId;
        [DataMember] public string ProcessName;
        [DataMember] public string Path;
        [DataMember] public string ProfileId;
        [DataMember] public string ProfileName;
        [DataMember] public string Reason;
        [DataMember] public string Url;      // за уеб събития
        [DataMember] public string Keyword;  // засечената дума
        [DataMember] public string Text;     // какво е написано
    }

    // Настройки на уеб филтъра, изпращани на агента за конкретния потребител.
    [DataContract]
    public class WebConfig
    {
        [DataMember] public bool Filter;
        [DataMember] public List<string> Blocked;
        [DataMember] public List<string> Allowed;
        [DataMember] public bool AllowOnly;
        [DataMember] public List<string> Keywords; // празно = не се следи
    }

    // Сигнал от агента към услугата.
    [DataContract]
    public class AgentReport
    {
        [DataMember] public string Kind;     // WebBlocked | Keyword | Screen
        [DataMember] public string Url;
        [DataMember] public string Keyword;
        [DataMember] public string Text;
        [DataMember] public string Browser;
        [DataMember] public string Frame;    // Screen: кадър от екрана (JPEG, base64)
    }

    // Съобщение от услугата към агента в сесията на потребителя.
    [DataContract]
    public class AgentMessage
    {
        [DataMember] public string Kind;      // Config | Blocked
        [DataMember] public string Language;
        [DataMember] public string AppName;
        [DataMember] public string Path;
        [DataMember] public SupportInfo Support;
        [DataMember] public bool Enforce;
        [DataMember] public string Text;      // за Kind = Message (съобщение от администратора) и текст при заключване
        [DataMember] public bool Locked;      // Config: компютърът е заключен от администратора
        [DataMember] public WebConfig Web;    // Config: уеб филтър за този потребител
    }

    // Състояние, зададено отдалечено (запазва се и след рестарт).
    [DataContract]
    public class DeviceState
    {
        [DataMember] public bool Locked;
        [DataMember] public string LockMessage;
        [DataMember] public string LockedAt;
        [DataMember] public string AccountsHash;      // кои настройки за акаунти от конзолата са приложени (без паролите)
        [DataMember] public string AccountsError;
        [DataMember] public string AccountsAppliedAt;
    }

    [DataContract]
    public class DeviceInfo
    {
        [DataMember] public string DeviceId;
        [DataMember] public string DeviceToken; // получава се от сървъра при регистрация
        [DataMember] public string EnrolledAt;
    }
}
