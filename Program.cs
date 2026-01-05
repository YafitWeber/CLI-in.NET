using System;
using System.CommandLine;
using System.IO;
using System.Linq;

// יצירת פקודת השורש
var rootCommand = new RootCommand("CLI Tool to bundle code files into a single file");

// הגדרת פקודת ה-bundle והאופציות שלה
var bundleCommand = new Command("bundle", "Bundle code files to a single output file");

var bundleOption = new Option<FileInfo>(new[] { "--output", "-o" }, "Path and name of the output file");
var languageOption = new Option<string>(new[] { "--language", "-l" }, "Programming language to bundle (or 'all')");
var noteOption = new Option<bool>(new[] { "--note", "-n" }, "Add source code annotations (file name and path)");
var sortOption = new Option<bool>(new[] { "--sort", "-s" }, () => false, "Sort files by name (ABC)");
var authorOption = new Option<string>(new[] { "--author", "-a" }, "Name of the author to include in the header");
var removeEmptyLineOption = new Option<bool>(new[] { "--remove-empty-lines", "-r" }, "Remove empty lines from the bundled code");

bundleCommand.AddOption(bundleOption);
bundleCommand.AddOption(languageOption);
bundleCommand.AddOption(noteOption);
bundleCommand.AddOption(sortOption);
bundleCommand.AddOption(authorOption);
bundleCommand.AddOption(removeEmptyLineOption);

bundleCommand.SetHandler((FileInfo? output, bool note, string? language, bool sort, string? author, bool removeEmptyLines) =>
{
    try
    {
        if (output == null || string.IsNullOrEmpty(language))
        {
            PrintError("Error: Missing required parameters (output or language).");
            return;
        }

        string currentDirectory = Directory.GetCurrentDirectory();
        string searchPattern = (language == "all") ? "*.*" : "*." + language.TrimStart('.');

        // רשימת תיקיות להחרגה
        string[] excludedFolders = { "bin", "obj", ".vs", "debug", "release", ".git" };

        var files = Directory.GetFiles(currentDirectory, searchPattern, SearchOption.AllDirectories)
            .Where(file =>
            {
                // 1. מניעת כתיבת קובץ הפלט לתוך עצמו (לפי נתיב מלא)
                if (string.Equals(file, output.FullName, StringComparison.OrdinalIgnoreCase))
                    return false;

                // 2. סינון תיקיות מוחרגות בצורה בטוחה
                var pathParts = file.Split(Path.DirectorySeparatorChar);
                bool isInExcludedFolder = pathParts.Any(part => excludedFolders.Contains(part.ToLower()));

                return !isInExcludedFolder && !IsBinaryFile(file);
            })
            .ToArray();

        if (files.Length == 0)
        {
            PrintWarning("No files found matching the criteria.");
            return;
        }

        // מיון הקבצים
        if (sort) files = files.OrderBy(f => Path.GetFileName(f)).ToArray();

        using (StreamWriter writer = new StreamWriter(output.FullName, false))
        {
            if (!string.IsNullOrEmpty(author))
                writer.WriteLine($"// Author: {author}");

            foreach (string file in files)
            {
                if (note)
                {
                    writer.WriteLine($"// File Name: {Path.GetFileName(file)}");
                    writer.WriteLine($"// Relative Path: {Path.GetRelativePath(currentDirectory, file)}");
                }

                foreach (var line in File.ReadLines(file))
                {
                    if (removeEmptyLines && string.IsNullOrWhiteSpace(line)) continue;
                    writer.WriteLine(line);
                }
            }
        }

        PrintSuccess($"Success! {files.Length} files bundled into: {output.FullName}");
    }
    catch (Exception ex)
    {
        PrintError($"An unexpected error occurred: {ex.Message}");
    }
}, bundleOption, noteOption, languageOption, sortOption, authorOption, removeEmptyLineOption);

// יצירת פקודת ה-create-rsp
var createRspCommand = new Command("create-rsp", "Create a response file for the bundle command");

createRspCommand.SetHandler(() =>
{
    try
    {
        string rspFilePath = "MyResponse.rsp";
        using (StreamWriter sw = new StreamWriter(rspFilePath))
        {
            sw.WriteLine("bundle");

            Console.WriteLine("Enter output file name (e.g., all_code.txt):");
            string? output = Console.ReadLine();
            sw.WriteLine($"--output \"{output}\"");

            Console.WriteLine("Enter language (e.g., cs, js, or 'all'):");
            sw.WriteLine("--language " + Console.ReadLine());

            Console.WriteLine("Remove empty lines? (y/n):");
            if (Console.ReadLine()?.ToLower() == "y") sw.WriteLine("--remove-empty-lines");

            Console.WriteLine("Sort files alphabetically? (y/n):");
            if (Console.ReadLine()?.ToLower() == "y") sw.WriteLine("--sort");

            Console.WriteLine("Include source notes? (y/n):");
            if (Console.ReadLine()?.ToLower() == "y") sw.WriteLine("--note");

            Console.WriteLine("Enter author name (or leave empty):");
            string? a = Console.ReadLine();
            if (!string.IsNullOrEmpty(a)) sw.WriteLine($"--author \"{a}\"");
        }

        PrintSuccess("Response file 'MyResponse.rsp' created successfully.");
        Console.WriteLine("You can run it using: dotnet run -- @MyResponse.rsp");
    }
    catch (Exception ex)
    {
        PrintError($"Error creating RSP file: {ex.Message}");
    }
});

rootCommand.AddCommand(bundleCommand);
rootCommand.AddCommand(createRspCommand);

// פונקציות עזר להדפסה צבעונית
static void PrintError(string message)
{
    Console.ForegroundColor = ConsoleColor.Red;
    Console.WriteLine(message);
    Console.ResetColor();
}

static void PrintSuccess(string message)
{
    Console.ForegroundColor = ConsoleColor.Green;
    Console.WriteLine(message);
    Console.ResetColor();
}

static void PrintWarning(string message)
{
    Console.ForegroundColor = ConsoleColor.Yellow;
    Console.WriteLine(message);
    Console.ResetColor();
}

static bool IsBinaryFile(string path)
{
    string[] binaryExtensions = { ".exe", ".dll", ".pdb", ".dtbcache", ".bin", ".png", ".jpg", ".ico", ".zip" };
    return binaryExtensions.Contains(Path.GetExtension(path).ToLower());
}

rootCommand.Invoke(args);