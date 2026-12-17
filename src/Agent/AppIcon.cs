using System.Drawing;
using System.IO;
using System.Reflection;

namespace AppGuard.Agent
{
    // Иконата на EduSafe (щитът), вградена в програмата при компилиране (build.ps1: /resource).
    internal static class AppIcon
    {
        public static Icon Get(int size)
        {
            try
            {
                using (Stream s = Assembly.GetExecutingAssembly().GetManifestResourceStream("EduSafe.ico"))
                    if (s != null) return new Icon(s, size, size);
            }
            catch { }
            return SystemIcons.Shield;
        }
    }
}
