using CommandLine;
using EditNET.DataModels;
using NUnit.Framework;

namespace EditNET.Tests
{
    [TestFixture]
    internal class StartupArgumentsTests
    {
        private static StartupArguments Parse(params string[] args)
        {
            ParserResult<StartupArguments> result =
                new Parser(settings => settings.HelpWriter = null).ParseArguments<StartupArguments>(args);
            Assert.That(result.Tag, Is.EqualTo(ParserResultType.Parsed));
            return result.Value;
        }

        [Test]
        public void NoArgumentsOpensNoFiles()
        {
            StartupArguments arguments = Parse();

            Assert.That(arguments.Files ?? [], Is.Empty);
            Assert.That(arguments.Debug, Is.False);
        }

        [Test]
        public void SingleFileIsAccepted()
        {
            StartupArguments arguments = Parse("notes.txt");

            Assert.That(arguments.Files, Is.EqualTo(new[] { "notes.txt" }));
        }

        [Test]
        public void MultipleFilesAreAcceptedInOrder()
        {
            StartupArguments arguments = Parse("first.txt", "second.txt", "third.txt");

            Assert.That(arguments.Files,
                Is.EqualTo(new[] { "first.txt", "second.txt", "third.txt" }));
        }

        [Test]
        public void FilePathsWithSpacesAreKeptIntact()
        {
            StartupArguments arguments = Parse("my notes.txt", "other file.txt");

            Assert.That(arguments.Files,
                Is.EqualTo(new[] { "my notes.txt", "other file.txt" }));
        }

        [Test]
        public void RelativeAndAbsolutePathsAreKeptVerbatim()
        {
            StartupArguments arguments = Parse("relative.txt", "/tmp/absolute.txt", "../parent.txt");

            Assert.That(arguments.Files,
                Is.EqualTo(new[] { "relative.txt", "/tmp/absolute.txt", "../parent.txt" }));
        }

        [Test]
        public void DebugOptionStillWorksWithMultipleFiles()
        {
            StartupArguments arguments = Parse("--debug", "first.txt", "second.txt");

            Assert.That(arguments.Debug, Is.True);
            Assert.That(arguments.Files, Is.EqualTo(new[] { "first.txt", "second.txt" }));
        }
    }
}
