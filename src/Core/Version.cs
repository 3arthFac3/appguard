using System.Reflection;

[assembly: AssemblyVersion("0.5.0.0")]
[assembly: AssemblyFileVersion("0.5.0.0")]
[assembly: AssemblyInformationalVersion("0.5.0-alpha")]
[assembly: AssemblyProduct("EduSafe")]
[assembly: AssemblyCompany("NV Technology LTD & TSN")]
[assembly: AssemblyCopyright("© NV Technology LTD & TSN")]
[assembly: AssemblyTrademark("EduSafe – NV Technology LTD & TSN")]

namespace AppGuard.Core
{
    // Номер на версията (SemVer). Сменя се при всяко издание - вижте CHANGELOG.md.
    public static class AppVersion
    {
        public const string Current = "0.5.0-alpha";
        internal const string Origin = "EduSafe · NV Technology LTD & TSN";
    }
}
