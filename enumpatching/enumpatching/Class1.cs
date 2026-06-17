using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
using Mono.Cecil;

public static class Patcher
{
    public static IEnumerable<string> TargetDLLs
    {
        get { return new[] { "Assembly-CSharp.dll" }; }
    }

    public static void Patch(AssemblyDefinition assembly)
    {
        Trace.WriteLine("[EnumPatcher] Patch called");

        var tileType = assembly.MainModule.Types.FirstOrDefault(t => t.Name == "TileType");
        if (tileType == null) return;

        if (tileType.Fields.Any(f => f.Name == "Yellow")) return;

        int max = tileType.Fields
            .Where(f => f.IsLiteral && f.HasConstant)
            .Max(f => Convert.ToInt32(f.Constant));

        var yellow = new FieldDefinition(
            "Yellow",
            Mono.Cecil.FieldAttributes.Public |
            Mono.Cecil.FieldAttributes.Static |
            Mono.Cecil.FieldAttributes.Literal |
            Mono.Cecil.FieldAttributes.HasDefault,
            tileType);

        yellow.Constant = max + 1;
        tileType.Fields.Add(yellow);

        Trace.WriteLine("[EnumPatcher] Added Yellow = " + yellow.Constant);
    }
}