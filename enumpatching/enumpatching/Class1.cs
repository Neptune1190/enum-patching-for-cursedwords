using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using Mono.Cecil;

public static class Patcher
{
    private const int ModdedEnumStart = 10000;

    public static IEnumerable<string> TargetDLLs
    {
        get { return new[] { "Assembly-CSharp.dll" }; }
    }

    public static void Patch(AssemblyDefinition assembly)
    {
        Trace.WriteLine("[EnumPatcher] Patch called");

        string baseDir = AppDomain.CurrentDomain.BaseDirectory;
        string configDir = Path.Combine(baseDir, "BepInEx");
        configDir = Path.Combine(configDir, "config");
        configDir = Path.Combine(configDir, "EnumExpansion");
        string registryPath = Path.Combine(configDir, "registry.txt");

        Directory.CreateDirectory(configDir);

        var requests = LoadRequests(configDir);
        var registry = LoadRegistry(registryPath);

        foreach (var request in requests)
        {
            PatchEnumRequest(assembly, request, registry);
        }

        SaveRegistry(registryPath, registry);
    }

    private static void PatchEnumRequest(
        AssemblyDefinition assembly,
        EnumRequest request,
        Dictionary<string, int> registry)
    {
        var enumType = assembly.MainModule.Types
            .FirstOrDefault(t => t.Name == request.EnumType || t.FullName == request.EnumType);

        if (enumType == null)
        {
            Trace.WriteLine("[EnumPatcher] Enum not found: " + request.EnumType);
            return;
        }

        string fieldName = MakeFieldName(request.ModGuid, request.Name);
        string registryKey = request.EnumType + "|" + fieldName;

        if (enumType.Fields.Any(f => f.Name == fieldName))
        {
            Trace.WriteLine("[EnumPatcher] Already exists: " + request.EnumType + "." + fieldName);
            return;
        }

        int value;

        if (!registry.TryGetValue(registryKey, out value))
        {
            value = GetNextValue(enumType, registry, request.EnumType);
            registry[registryKey] = value;
        }

        var field = new FieldDefinition(
            fieldName,
            Mono.Cecil.FieldAttributes.Public |
            Mono.Cecil.FieldAttributes.Static |
            Mono.Cecil.FieldAttributes.Literal |
            Mono.Cecil.FieldAttributes.HasDefault,
            enumType);

        field.Constant = value;
        enumType.Fields.Add(field);

        Trace.WriteLine("[EnumPatcher] Added " + request.EnumType + "." + fieldName + " = " + value);
    }

    private static int GetNextValue(
        TypeDefinition enumType,
        Dictionary<string, int> registry,
        string enumTypeName)
    {
        var used = new HashSet<int>();

        foreach (var field in enumType.Fields)
        {
            if (field.IsLiteral && field.HasConstant)
                used.Add(Convert.ToInt32(field.Constant));
        }

        foreach (var pair in registry)
        {
            if (pair.Key.StartsWith(enumTypeName + "|"))
                used.Add(pair.Value);
        }

        int value = ModdedEnumStart;

        while (used.Contains(value))
            value++;

        return value;
    }

    private static List<EnumRequest> LoadRequests(string configDir)
    {
        var requests = new List<EnumRequest>();

        foreach (string file in Directory.GetFiles(configDir, "*.txt"))
        {
            if (Path.GetFileName(file).Equals("registry.txt", StringComparison.OrdinalIgnoreCase))
                continue;

            foreach (string rawLine in File.ReadAllLines(file))
            {
                string line = rawLine.Trim();

                if (line.Length == 0 || line.StartsWith("#"))
                    continue;

                string[] parts = line.Split('|');

                if (parts.Length != 3)
                {
                    Trace.WriteLine("[EnumPatcher] Invalid request line: " + line);
                    continue;
                }

                requests.Add(new EnumRequest
                {
                    EnumType = parts[0].Trim(),
                    ModGuid = parts[1].Trim(),
                    Name = parts[2].Trim()
                });
            }
        }

        Trace.WriteLine("[EnumPatcher] Loaded requests: " + requests.Count);
        return requests;
    }

    private static Dictionary<string, int> LoadRegistry(string registryPath)
    {
        var registry = new Dictionary<string, int>();

        if (!File.Exists(registryPath))
            return registry;

        foreach (string rawLine in File.ReadAllLines(registryPath))
        {
            string line = rawLine.Trim();

            if (line.Length == 0 || line.StartsWith("#"))
                continue;

            string[] parts = line.Split('=');

            if (parts.Length != 2)
                continue;

            int value;
            if (int.TryParse(parts[1].Trim(), out value))
                registry[parts[0].Trim()] = value;
        }

        return registry;
    }

    private static void SaveRegistry(string registryPath, Dictionary<string, int> registry)
    {
        var lines = registry
            .OrderBy(p => p.Key)
            .Select(p => p.Key + "=" + p.Value)
            .ToArray();

        File.WriteAllLines(registryPath, lines);
    }

    private static string MakeFieldName(string modGuid, string enumName)
    {
        string raw = modGuid + "_" + enumName;
        char[] chars = raw.Select(c => char.IsLetterOrDigit(c) ? c : '_').ToArray();
        string result = new string(chars);

        if (result.Length == 0)
            result = "Unnamed";

        if (char.IsDigit(result[0]))
            result = "_" + result;

        return result;
    }

    private class EnumRequest
    {
        public string EnumType;
        public string ModGuid;
        public string Name;
    }
}
