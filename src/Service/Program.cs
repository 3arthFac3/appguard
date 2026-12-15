using System;
using System.ServiceProcess;
using AppGuard.Core;

namespace AppGuard.Service
{
    internal class GuardService : ServiceBase
    {
        private Guard guard;

        public GuardService()
        {
            ServiceName = Paths.ServiceName;
            CanStop = true;
            CanShutdown = true;
            CanPauseAndContinue = false;
        }

        protected override void OnStart(string[] args)
        {
            guard = new Guard(false, null);
            guard.Start();
        }

        protected override void OnStop()
        {
            if (guard != null) guard.Dispose();
            guard = null;
        }

        protected override void OnShutdown() { OnStop(); }
    }

    internal static class Program
    {
        // Без параметри: работи като Windows услуга.
        // --console [--audit] [--simulate <profileId>] [--scope <папка>] : ръчно стартиране за тестове.
        private static int Main(string[] args)
        {
            bool console = false, audit = false;
            string simulate = null, scope = null;
            for (int i = 0; i < args.Length; i++)
            {
                string a = args[i].ToLowerInvariant();
                if (a == "--console") console = true;
                else if (a == "--audit") audit = true;
                else if (a == "--simulate" && i + 1 < args.Length) simulate = args[++i];
                else if (a == "--scope" && i + 1 < args.Length) scope = args[++i];
            }

            AppDomain.CurrentDomain.UnhandledException += delegate(object s, UnhandledExceptionEventArgs e)
            {
                Log.Error("Необработена грешка: " + e.ExceptionObject);
            };

            if (!console)
            {
                ServiceBase.Run(new GuardService());
                return 0;
            }

            Log.Console = true;
            Console.OutputEncoding = System.Text.Encoding.UTF8;
            Console.WriteLine("AppGuard - конзолен режим. Данни: " + Paths.DataDir);
            if (audit) Console.WriteLine("Принудителен режим на наблюдение: нищо няма да бъде спирано.");
            if (simulate != null) Console.WriteLine("Симулация: всички потребители са в профил '" + simulate + "'.");
            Console.WriteLine("Натиснете Enter за изход.");
            if (scope != null) Console.WriteLine("Проверяват се само програми в: " + scope);
            using (Guard g = new Guard(audit, simulate))
            {
                g.TestScope = scope;
                g.Start();
                Console.ReadLine();
            }
            return 0;
        }
    }
}
