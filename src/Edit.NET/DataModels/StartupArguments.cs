using System.Collections.Generic;
using CommandLine;
using JetBrains.Annotations;

namespace EditNET.DataModels
{
    [UsedImplicitly]
    public class StartupArguments
    {
        [Value(0, MetaName = "files", Required = false, HelpText = "The paths of the files to open")]
        public IEnumerable<string>? Files { get; [UsedImplicitly] set; }

        [Option('d', "debug", Required = false, HelpText = "Whether to run in debug mode")]
        public bool Debug { get; [UsedImplicitly] set; }
    }
}
