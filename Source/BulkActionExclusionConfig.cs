using System;
using System.Collections.Generic;
using System.IO;
using Verse;

namespace Lilly.BulkPackHack
{
    /// <summary>
    /// Loads action-specific default exclusions from a small YAML configuration file.
    ///
    /// Supported YAML shape:
    /// ActionName:
    ///   ExcludedDefNames:
    ///     - ThingDefName
    ///
    /// Empty lists may use "ExcludedDefNames: []".
    /// </summary>
    internal sealed class BulkActionExclusionConfig
    {
        private const string RelativeFilePath = "Config/BulkActionExclusions.yml";

        private readonly Dictionary<string, HashSet<string>> excludedDefNamesByAction =
            new Dictionary<string, HashSet<string>>(StringComparer.OrdinalIgnoreCase);

        public static BulkActionExclusionConfig Load(ModContentPack content)
        {
            string path = Path.Combine(content.RootDir, RelativeFilePath);

            if (!File.Exists(path))
            {
                Log.Warning("[Lilly Bulk Actions] Exclusion YAML not found at " + path +
                            ". Using the built-in safety fallback for BulkPack.");
                return CreateFallback();
            }

            try
            {
                BulkActionExclusionConfig config = Parse(File.ReadAllLines(path));
                if (!config.excludedDefNamesByAction.ContainsKey("BulkPack"))
                {
                    Log.Warning("[Lilly Bulk Actions] BulkPack.ExcludedDefNames was not found in " +
                                RelativeFilePath + ". Using the built-in safety fallback.");
                    return CreateFallback();
                }

                return config;
            }
            catch (Exception ex)
            {
                Log.Error("[Lilly Bulk Actions] Failed to read " + RelativeFilePath +
                          ". Using the built-in safety fallback. " + ex);
                return CreateFallback();
            }
        }

        public HashSet<string> GetExcludedDefNames(string actionName)
        {
            if (actionName != null &&
                excludedDefNamesByAction.TryGetValue(actionName, out HashSet<string> names))
            {
                return new HashSet<string>(names, StringComparer.OrdinalIgnoreCase);
            }

            return new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        }

        private static BulkActionExclusionConfig Parse(string[] lines)
        {
            BulkActionExclusionConfig result = new BulkActionExclusionConfig();
            string currentAction = null;
            bool readingDefNames = false;

            foreach (string rawLine in lines)
            {
                string lineWithoutComment = StripComment(rawLine);
                if (string.IsNullOrWhiteSpace(lineWithoutComment))
                {
                    continue;
                }

                int indentation = lineWithoutComment.Length -
                                  lineWithoutComment.TrimStart().Length;
                string line = lineWithoutComment.Trim();

                if (line == "---" || line == "...")
                {
                    continue;
                }

                if (indentation == 0)
                {
                    currentAction = null;
                    readingDefNames = false;

                    if (line.EndsWith(":", StringComparison.Ordinal))
                    {
                        currentAction = line.Substring(0, line.Length - 1).Trim();
                    }

                    continue;
                }

                if (currentAction == null)
                {
                    continue;
                }

                const string listKey = "ExcludedDefNames:";
                if (line.StartsWith(listKey, StringComparison.Ordinal))
                {
                    readingDefNames = true;
                    if (!result.excludedDefNamesByAction.ContainsKey(currentAction))
                    {
                        result.excludedDefNamesByAction[currentAction] =
                            new HashSet<string>(StringComparer.OrdinalIgnoreCase);
                    }

                    string inlineValue = line.Substring(listKey.Length).Trim();
                    if (inlineValue.StartsWith("[", StringComparison.Ordinal) &&
                        inlineValue.EndsWith("]", StringComparison.Ordinal))
                    {
                        string inside = inlineValue.Substring(1, inlineValue.Length - 2);
                        foreach (string item in inside.Split(new[] { ',' }, StringSplitOptions.RemoveEmptyEntries))
                        {
                            AddName(result, currentAction, item);
                        }
                    }

                    continue;
                }

                if (readingDefNames && line.StartsWith("-", StringComparison.Ordinal))
                {
                    AddName(result, currentAction, line.Substring(1));
                    continue;
                }

                readingDefNames = false;
            }

            return result;
        }

        private static void AddName(
            BulkActionExclusionConfig config,
            string actionName,
            string rawName)
        {
            string name = rawName.Trim();
            if (name.Length >= 2)
            {
                char first = name[0];
                char last = name[name.Length - 1];
                bool wrappedInQuotes =
                    (first == '"' && last == '"') ||
                    (first == '\'' && last == '\'');

                if (wrappedInQuotes)
                {
                    name = name.Substring(1, name.Length - 2).Trim();
                }
            }

            if (string.IsNullOrWhiteSpace(name))
            {
                return;
            }

            if (!config.excludedDefNamesByAction.TryGetValue(actionName, out HashSet<string> names))
            {
                names = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
                config.excludedDefNamesByAction[actionName] = names;
            }

            names.Add(name);
        }

        private static string StripComment(string line)
        {
            bool inSingleQuote = false;
            bool inDoubleQuote = false;

            for (int i = 0; i < line.Length; i++)
            {
                char current = line[i];
                if (current == '\'' && !inDoubleQuote)
                {
                    inSingleQuote = !inSingleQuote;
                }
                else if (current == '"' && !inSingleQuote)
                {
                    inDoubleQuote = !inDoubleQuote;
                }
                else if (current == '#' && !inSingleQuote && !inDoubleQuote)
                {
                    return line.Substring(0, i);
                }
            }

            return line;
        }

        internal static BulkActionExclusionConfig CreateFallback()
        {
            return Parse(new[]
            {
                "BulkPack:",
                "  ExcludedDefNames:",
                "    - AncientHatch",
                "    - AncientHatchExit"
            });
        }
    }
}
