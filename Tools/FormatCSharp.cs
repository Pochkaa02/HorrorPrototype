using System;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
class Program { static void Main(string[] args) { foreach(var file in args){var text=System.IO.File.ReadAllText(file);var root=CSharpSyntaxTree.ParseText(text).GetRoot();System.IO.File.WriteAllText(file,root.NormalizeWhitespace("    ","\n").ToFullString()+"\n");} } }
