// Versione condivisa da CorbolSup.exe e dall'installer. Cambiala qui (o con bump-version.ps1) prima di una nuova distribuzione.
using System.Reflection;

[assembly: AssemblyProduct("CorbolSup")]
[assembly: AssemblyCopyright(CorbolSup.AppVersion.Copyright)]
[assembly: AssemblyVersion("0.4.0.0")]
[assembly: AssemblyFileVersion("0.4.0.0")]

namespace CorbolSup
{
    static class AppVersion
    {
        public const string Author = "Mauro Corboli";
        public const string Copyright = "Copyright © 2026 " + Author + " - MIT License";
        public const string RepoUrl = "https://github.com/corbolma/CorbolSup";
        public const string Text = "0.4.0";
    }
}
