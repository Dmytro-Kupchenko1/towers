using System;
using System.IO;
using System.Linq;
using Mono.Cecil;

// M2-002 C3 support tool: renames a method in a compiled assembly to a name
// containing a space, which C# source cannot spell. Used by
// tests/Bloomfall.Sim.Tests' RenameSpacedTestMethods target so the plan's
// verbatim filter
//   --filter "FullyQualifiedName~ToolBeltTests.Attunement_AppliesToSickleAndShears Only"
// matches the compiled test (vstest builds FullyQualifiedName as
// "<class>.<method>" from the CLR metadata name).
//
// Usage: IlRename <assembly.dll> <typeFullName> <oldMethodName> <newMethodName>
string assemblyPath = args[0];
string typeFullName = args[1];
string oldName = args[2];
string newName = args[3];

// Deferred reading: Cecil's Immediate mode misreads .NET 8 method bodies
// (EndOfStreamException in PatchRawMethodBody on write).
AssemblyDefinition asm = AssemblyDefinition.ReadAssembly(assemblyPath,
    new ReaderParameters { ReadingMode = ReadingMode.Deferred });

TypeDefinition type = asm.MainModule.GetType(typeFullName)
    ?? throw new InvalidOperationException($"type '{typeFullName}' not found in {assemblyPath}");

MethodDefinition? method = type.Methods.FirstOrDefault(m => m.Name == oldName);
if (method is null)
{
    // Idempotent: incremental builds skip recompile but still run the target.
    if (type.Methods.Any(m => m.Name == newName))
        return;
    throw new InvalidOperationException($"method '{oldName}' not found in {typeFullName}");
}

method.Name = newName;

// Write to a temp file first (the deferred reader still holds the source),
// then atomically replace.
string tempPath = assemblyPath + ".rename.tmp";
asm.Write(tempPath);
File.Move(tempPath, assemblyPath, overwrite: true);