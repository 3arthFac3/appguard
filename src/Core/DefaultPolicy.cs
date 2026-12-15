using System;
using System.Collections.Generic;

namespace AppGuard.Core
{
    // Начална политика, която се създава при първо стартиране.
    public static class DefaultPolicy
    {
        public const string AdminsId = "admins";
        public const string StaffId = "staff";
        public const string StudentsId = "students";

        public static readonly string[] DefaultSystemTools = new string[]
        {
            "cmd.exe", "powershell.exe", "powershell_ise.exe", "pwsh.exe", "regedit.exe", "reg.exe",
            "mmc.exe", "msiexec.exe", "wscript.exe", "cscript.exe", "mshta.exe", "taskmgr.exe",
            "control.exe", "gpedit.msc", "sc.exe", "net.exe", "net1.exe", "bcdedit.exe", "diskpart.exe",
            "winget.exe", "regsvr32.exe", "certutil.exe", "bitsadmin.exe", "wmic.exe"
        };

        // Програми, които Windows пуска сам във фона при влизане (Copilot, OneDrive, Store).
        // Ако са забранени, се спират тихо - без съобщение към потребителя и без да се повтарят в събитията.
        public static readonly string[] DefaultSilentBlock = new string[]
        {
            "copilotapp.exe", "copilotapphost.exe", "onedrive.exe", "winstore.app.exe"
        };

        public static Profile CreateBaseProfile()
        {
            Profile p = new Profile();
            p.Id = Profile.BaseId;
            p.Name = "Base";
            p.Mode = ProfileMode.Restricted;
            p.SystemTools = new List<string>();
            p.Rules = new List<AppRule>();
            // Windows се разрешава по подразбиране от самия механизъм (с изключение на системните
            // инструменти и папките, в които обикновен потребител може да пише).
            p.Rules.Add(AppRule.Create("AppGuard", RuleType.Folder, @"%ProgramFiles%\AppGuard\"));
            p.Rules.Add(AppRule.Create("Windows Defender", RuleType.Folder, @"%ProgramFiles%\Windows Defender\"));
            p.Rules.Add(AppRule.Create("Windows Defender Platform", RuleType.Folder, @"%ProgramData%\Microsoft\Windows Defender\Platform\"));
            p.Rules.Add(AppRule.Create("Microsoft Edge WebView2", RuleType.Folder, @"%ProgramFiles(x86)%\Microsoft\EdgeWebView\"));
            p.Rules.Add(AppRule.Create("Microsoft Edge Update", RuleType.Folder, @"%ProgramFiles(x86)%\Microsoft\EdgeUpdate\"));
            p.Rules.Add(AppRule.Create("Microsoft Common Files", RuleType.Folder, @"%ProgramFiles%\Common Files\microsoft shared\"));
            p.Rules.Add(AppRule.Create("Windows shell components", RuleType.Folder, @"%ProgramFiles%\WindowsApps\MicrosoftWindows."));
            p.Rules.Add(AppRule.Create("Windows App Runtime", RuleType.Folder, @"%ProgramFiles%\WindowsApps\Microsoft.WindowsAppRuntime."));
            p.Rules.Add(AppRule.Create("Calculator", RuleType.Folder, @"%ProgramFiles%\WindowsApps\Microsoft.WindowsCalculator_"));
            p.Rules.Add(AppRule.Create("Notepad", RuleType.Folder, @"%ProgramFiles%\WindowsApps\Microsoft.WindowsNotepad_"));
            p.Rules.Add(AppRule.Create("Paint", RuleType.Folder, @"%ProgramFiles%\WindowsApps\Microsoft.Paint_"));
            p.Rules.Add(AppRule.Create("Photos", RuleType.Folder, @"%ProgramFiles%\WindowsApps\Microsoft.Windows.Photos_"));
            p.Rules.Add(AppRule.Create("Snipping Tool", RuleType.Folder, @"%ProgramFiles%\WindowsApps\Microsoft.ScreenSketch_"));
            p.Rules.Add(AppRule.Create("Windows Security", RuleType.Folder, @"%ProgramFiles%\WindowsApps\Microsoft.SecHealthUI_"));
            return p;
        }

        // Сайтове за възрастни - забранени за учениците по подразбиране.
        public static readonly string[] AdultSites = {
            "xxx", "porn", "sex", "adult", "pornhub.com", "xvideos.com", "xnxx.com", "xhamster.com", "redtube.com", "youporn.com", "tube8.com", "spankbang.com", "eporner.com", "beeg.com", "tnaflix.com", "youjizz.com", "motherless.com", "porn.com", "porntrex.com", "hqporner.com", "txxx.com", "upornia.com", "xozilla.com", "fapster.xxx", "brazzers.com", "bangbros.com", "realitykings.com", "naughtyamerica.com", "chaturbate.com", "stripchat.com", "bongacams.com", "livejasmin.com", "cam4.com", "camsoda.com", "myfreecams.com", "onlyfans.com", "fansly.com", "manyvids.com", "rule34.xxx", "e-hentai.org", "nhentai.net", "hanime.tv", "hentaihaven.xxx", "literotica.com", "adultfriendfinder.com"
        };

        public static Policy Create()
        {
            Policy pol = new Policy();
            pol.Schema = Policy.CurrentSchema;
            pol.Revision = 1;
            pol.UpdatedAt = DateTime.UtcNow.ToString("o");
            pol.UpdatedBy = "local";
            // Започваме в режим "само наблюдение", за да не блокираме нищо важно, преди
            // администраторът да е прегледал дневника и да е одобрил програмите.
            pol.Enforce = false;
            pol.Language = "bg";
            pol.Profiles = new List<Profile>();
            pol.Profiles.Add(CreateBaseProfile());

            Profile admins = new Profile();
            admins.Id = AdminsId; admins.Name = "Администратори / Administrators";
            admins.Mode = ProfileMode.Unrestricted;
            admins.SystemTools = new List<string>(); admins.Rules = new List<AppRule>();
            pol.Profiles.Add(admins);

            Profile staff = new Profile();
            staff.Id = StaffId; staff.Name = "Персонал / Staff";
            staff.Mode = ProfileMode.Restricted;
            staff.BlockSystemTools = true;
            staff.SystemTools = new List<string>(DefaultSystemTools);
            staff.Rules = new List<AppRule>();
            staff.Rules.Add(AppRule.Create("Microsoft Edge", RuleType.Folder, @"%ProgramFiles(x86)%\Microsoft\Edge\Application\"));
            pol.Profiles.Add(staff);

            Profile students = new Profile();
            students.Id = StudentsId; students.Name = "Ученици / Students";
            students.Mode = ProfileMode.Restricted;
            students.BlockSystemTools = true;
            students.SystemTools = new List<string>(DefaultSystemTools);
            students.Rules = new List<AppRule>();
            students.Rules.Add(AppRule.Create("Microsoft Edge", RuleType.Folder, @"%ProgramFiles(x86)%\Microsoft\Edge\Application\"));
            students.WebFilter = true;
            students.SafeSearch = true;
            students.BlockPrivateBrowsing = true;
            students.MonitorKeywords = true;
            students.BlockedSites = new List<string>(AdultSites);
            students.AllowedSites = new List<string>();
            pol.Profiles.Add(students);

            pol.DefaultProfileId = StudentsId;      // непознат потребител = най-строгият профил
            pol.AdministratorsProfileId = AdminsId; // локалните администратори - без ограничения
            pol.Assignments = new List<UserAssignment>();
            pol.Support = new SupportInfo();
            pol.Keywords = new List<string>();
            pol.SilentBlock = new List<string>(DefaultSilentBlock);
            pol.Server = new ServerSettings();
            pol.Server.SyncIntervalSeconds = 300;
            return pol;
        }
    }
}
